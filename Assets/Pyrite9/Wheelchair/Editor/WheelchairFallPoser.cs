// Pyrite9 Wheelchair — 넘어지기 팔다리 풀기(9-97 Poser·Job·격자 Stage·바로잡기 Rescue) — WcFall partial
//   2026-11-28 검수 리팩터(docs/review-2026-11-28.md 3절): WheelchairFall.cs에서 그대로 옮겼다.
//   2026-11-28 A5(docs/review-2026-11-28.md 1절 A5): Poser 판정(HumanPoseHandler ↔ 클립 샘플)은 첫 Begin에서 한 번만 — 그 뒤로는 방식이 바뀌지 않아
//   부르는 순서·횟수가 결과를 바꾸지 않는다(전엔 Begin마다 비교해 어긋나면 그 뒤로 클립 샘플이라 호출 이력이 결과였다). E1~E3 캐시는 이걸 믿는다
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static partial class WcFall
    {
        // ================================================================ 팔다리 풀기(9-97)
        //   근육 → 관절 위치를 재는 곳. 바탕 골반 자리는 클립 샘플(굽는 클립과 같은 루트 처리)로 정하고, 근육을 바꿔 가며 재는 건 HumanPoseHandler로
        //   골반 기준 상대 위치만 쓴다(팔다리 근육은 골반 아래 사슬만 바꾼다). 첫 Begin에서 한 번 두 방식을 같은 근육으로 비교해 PoserTol보다 어긋나면
        //   처음부터 끝까지 클립 샘플로만 잰다(느리지만 굽는 클립과 같은 값, A5 2026-11-28 — 전엔 Begin마다 비교해 중간에 바뀔 수 있었다).
        //   뒤 Begin도 차를 재지만 로그(Note·Drifted WARN)에만 쓰고 방식은 안 바꾼다. 팔다리를 움직이면 질량 중심(RootT)이 옮겨 실제 클립에선 몸통이 몇 mm 밀리는데
        //   여기선 무시한다 — 바닥 지킴·검사가 실제 클립으로 다시 잰다
        sealed class Poser : System.IDisposable
        {
            const float PoserTol = 0.005f;   // hs
            readonly Rig r; readonly float[] mus = new float[HumanTrait.MuscleCount];
            HumanPoseHandler h; Matrix4x4 baseHips; Vector3 p; Quaternion q;
            bool fast, judged; float mismatch = -1f, later = -1f; int evals; readonly string fail;
            public Poser(Rig r)
            {
                this.r = r;
                try { h = new HumanPoseHandler(r.anim.avatar, r.root); fast = true; }
                catch (System.Exception e) { h = null; fast = false; fail = e.GetType().Name; }
            }
            public string Note =>
                (fast ? "HumanPoseHandler" : "클립 샘플") +
                (mismatch >= 0f ? $"(첫 자세에서 클립 샘플과 차 {mismatch * 1000f:F1} mm" +
                    (fast ? " — 판정은 이때 한 번" + (later >= 0f ? $", 그 뒤 최대 {later * 1000f:F1} mm" : "") + ")"
                          : $" > {PoserTol * r.hs * 1000f:F1} mm — 처음부터 클립 샘플)") : "") +
                (fail != null ? $"(HumanPoseHandler 못 씀: {fail})" : "") + $" · 잰 횟수 {evals}";
            // 판정 뒤 Begin에서 HumanPoseHandler가 PoserTol보다 어긋난 적이 있다(방식은 안 바꿨다 — 팔다리 바로잡기 값이 굽는 클립과 몇 mm 다를 수 있음)
            public bool Drifted => fast && later > PoserTol * r.hs;
            public float Later => later;
            public void Dispose() { h?.Dispose(); h = null; }

            // 바탕 자리(몸 중심 p·방향 q, 근육 m)를 정하고 그 자세의 관절(루트 local)
            public Dictionary<HumanBodyBones, Vector3> Begin(Dictionary<string, float> m, Vector3 p, Quaternion q)
            {
                this.p = p; this.q = q; evals++;
                SampleClip(m);
                baseHips = r.root.worldToLocalMatrix * r.anim.GetBoneTransform(HumanBodyBones.Hips).localToWorldMatrix;
                var a = Map(Rel());
                if (fast)
                {
                    SetPose(m);   // 판정 뒤에도 한다 — Begin이 끝난 관절 상태를 전과 같게(돌려주는 값은 위 클립 샘플 a)
                    var b = Map(Rel());
                    float d = 0f;
                    foreach (var kv in a) if (b.TryGetValue(kv.Key, out var x)) d = Mathf.Max(d, (x - kv.Value).magnitude);
                    if (!judged) { mismatch = d; if (d > PoserTol * r.hs) fast = false; }   // A5: 판정은 첫 Begin 한 번
                    else later = Mathf.Max(later, d);                                     //   뒤는 로그에만
                }
                judged = true;
                return a;
            }

            // 근육만 바꾼 자세의 관절(루트 local) — 골반은 Begin 자리
            public Dictionary<HumanBodyBones, Vector3> Eval(Dictionary<string, float> m)
            {
                evals++;
                if (fast) SetPose(m); else SampleClip(m);
                return Map(Rel());
            }

            void SampleClip(Dictionary<string, float> m) => PlacePose(r, m, p, q);   // E3: 정지 자세 클립 하나를 다시 씀(WheelchairFallRig PlacePose)

            void SetPose(Dictionary<string, float> m)
            {
                System.Array.Clear(mus, 0, mus.Length);
                foreach (var kv in m) if (MuscleIndex.TryGetValue(kv.Key, out int i)) mus[i] = kv.Value;
                var hp = new HumanPose { bodyPosition = p / r.hs, bodyRotation = q, muscles = mus };
                h.SetHumanPose(ref hp);
            }

            Dictionary<HumanBodyBones, Vector3> Rel()   // 골반 local
            {
                var hips = r.anim.GetBoneTransform(HumanBodyBones.Hips);
                var d = new Dictionary<HumanBodyBones, Vector3>();
                foreach (var hb in AllBones) { var t = r.anim.GetBoneTransform(hb); if (t != null) d[hb] = hips.InverseTransformPoint(t.position); }
                return d;
            }

            Dictionary<HumanBodyBones, Vector3> Map(Dictionary<HumanBodyBones, Vector3> rel)
            {
                var d = new Dictionary<HumanBodyBones, Vector3>(rel.Count);
                foreach (var kv in rel) d[kv.Key] = baseHips.MultiplyPoint3x4(kv.Value);
                return d;
            }
        }

        // 팔다리 하나 — 근육 3개(주 2 + 보조 1)를 고른다. 비용 = Pen × (바닥 아래·몸통 뚫음 깊이 / hs)² + (끝 ↔ 목표 / hs)² + reg × 근육 변화²(정규값)
        sealed class Job
        {
            public string name; public string[] mn; public (HumanBodyBones b, float m)[] bones; public HumanBodyBones tip;
            public float[] v0, best, cur; public float bestCost = float.MaxValue, reg;
            public Vector3? target; public bool torso;
        }
        const float Pen = 1e4f;        // 바닥·몸통 벌점 — 1 cm(hs) 깊이 = 1.0, 근육 변화 1.0(정규값 전 범위의 절반)과 같음 → 바닥 위가 먼저
        const float RescueReg = 1f;    // 바로잡기: 바닥 위로 올리는 가장 작은 근육 변화
        const float LieReg = 0.002f;   // 누운 팔: 목표가 먼저(10 cm 어긋남 = 0.01 ≈ 근육 변화 2.2)
        static readonly float[] AbsGrid = { -1f, -0.8f, -0.6f, -0.4f, -0.2f, 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f };
        static readonly float[] Coarse = { -0.6f, -0.45f, -0.3f, -0.15f, 0f, 0.15f, 0.3f, 0.45f, 0.6f };
        static readonly float[] Step10 = { -0.1f, 0f, 0.1f }, Step05 = { -0.05f, 0f, 0.05f }, Step025 = { -0.025f, 0f, 0.025f };

        //   foot(9-99 3차 — 일어서기만): 다리에 발목 굽힘(Foot Up-Down)을 넷째 근육으로 — 접은 다리·바닥 무릎에서 발끝이 바닥을 뚫지 않게 발을 폄
        static Job LimbJob(Dictionary<string, float> m, string side, bool arm, float reg, bool foot = false)
        {
            bool L = side == "Left";
            var j = new Job
            {
                name = (L ? "왼" : "오른") + (arm ? "팔" : "다리"),
                mn = arm ? new[] { side + " Arm Down-Up", side + " Arm Front-Back", side + " Forearm Stretch" }
                         : foot ? new[] { side + " Upper Leg Front-Back", side + " Upper Leg In-Out", side + " Lower Leg Stretch", side + " Foot Up-Down" }
                         : new[] { side + " Upper Leg Front-Back", side + " Upper Leg In-Out", side + " Lower Leg Stretch" },
                bones = arm
                    ? new[] { (L ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, ElbowMargin), (L ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, HandMargin),
                              (L ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal, KnuckleMargin) }
                    : new[] { (L ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, KneeMargin), (L ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot, FootMargin),
                              (L ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes, ToesMargin) },
                tip = arm ? (L ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand) : (L ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot),
                reg = reg,
            };
            j.v0 = j.mn.Select(n => m.TryGetValue(n, out var x) ? x : 0f).ToArray();
            j.best = (float[])j.v0.Clone(); j.cur = j.best;
            return j;
        }

        // 바닥 아래 깊이(최대, 루트 local 길이). s = 그 자세가 실제로 놓일 때 올라가는 높이
        static float Deficit(Rig r, Job j, Dictionary<HumanBodyBones, Vector3> bones, float s)
        {
            float d = 0f;
            foreach (var (b, m) in j.bones) if (bones.TryGetValue(b, out var x)) d = Mathf.Max(d, m * r.hs - (x.y + s));
            return d;
        }

        static float Cost(Rig r, Job j, float[] v, Dictionary<HumanBodyBones, Vector3> bones, float s)
        {
            float hs = r.hs, c = 0f;
            foreach (var (b, m) in j.bones)
                if (bones.TryGetValue(b, out var x)) { float d = (m * hs - (x.y + s)) / hs; if (d > 0f) c += Pen * d * d; }
            if (j.target.HasValue && bones.TryGetValue(j.tip, out var tp)) c += ((tp + Vector3.up * s - j.target.Value) / hs).sqrMagnitude;
            if (j.torso && bones.TryGetValue(HumanBodyBones.Hips, out var a) && bones.TryGetValue(HumanBodyBones.Head, out var hd))
                foreach (var (b, _) in j.bones)
                    if (bones.TryGetValue(b, out var x)) { float d = (TorsoR * hs - SegDist(x, a, hd)) / hs; if (d > 0f) c += Pen * d * d; }
            for (int i = 0; i < v.Length; i++) c += j.reg * (v[i] - j.v0[i]) * (v[i] - j.v0[i]);
            return c;
        }

        static float SegDist(Vector3 x, Vector3 a, Vector3 b)
        {
            var u = b - a; float s = Mathf.Clamp01(Vector3.Dot(x - a, u) / Mathf.Max(1e-12f, u.sqrMagnitude));
            return (a + s * u - x).magnitude;
        }

        // 격자 한 단 — 모든 job에 같은 오프셋을 동시에 넣고 한 번 재서 job마다 따로 고른다(팔다리끼리는 서로의 관절을 안 움직인다).
        //   ia·ib = 고를 근육 번호(0~2, ib < 0이면 1차원). abs면 오프셋이 곧 값. 끝나면 m에 job마다 가장 좋은 값
        static void Stage(Rig r, Dictionary<string, float> m, List<Job> jobs, System.Func<Dictionary<HumanBodyBones, Vector3>, float> shift, int ia, int ib, float[] offs, bool abs = false)
        {
            var center = jobs.Select(j => (float[])j.best.Clone()).ToList();
            var offB = ib < 0 ? new[] { 0f } : offs;
            foreach (var da in offs)
                foreach (var db in offB)
                {
                    for (int n = 0; n < jobs.Count; n++)
                    {
                        var c = (float[])center[n].Clone();
                        if (ia < c.Length) c[ia] = Mathf.Clamp(abs ? da : c[ia] + da, -1f, 1f);   // 근육 3개 job은 넷째(발목)를 건너뜀(9-99 3차)
                        if (ib >= 0 && ib < c.Length) c[ib] = Mathf.Clamp(abs ? db : c[ib] + db, -1f, 1f);
                        jobs[n].cur = c;
                        for (int i = 0; i < c.Length; i++) m[jobs[n].mn[i]] = c[i];
                    }
                    var bones = r.poser.Eval(m); float s = shift(bones);
                    foreach (var j in jobs)
                    {
                        float cost = Cost(r, j, j.cur, bones, s);
                        if (cost < j.bestCost - 1e-7f) { j.bestCost = cost; j.best = j.cur; }
                    }
                }
            foreach (var j in jobs) for (int i = 0; i < j.best.Length; i++) m[j.mn[i]] = j.best[i];
        }

        // 바로잡기(9-97): 근육 m·자리 (p, q)에서 바닥 아래(두께 기준)로 간 팔다리만 근육 변화가 가장 작게 바닥 위로 — m을 고친다.
        //   팔 = Arm Down-Up·Front-Back(+ Forearm Stretch), 다리 = Upper Leg Front-Back·In-Out(+ Lower Leg Stretch).
        //   shift = 그 자세가 실제로 놓일 때 올라가는 높이(골반 맞춤이면 목표 − 골반, 바닥에 놓는 자세면 바닥 두께 − 몸통 최저, 루트 그대로면 0).
        //   kinds = GArms·GLegs. 돌려주는 값: 고친 팔다리(남은 깊이) 또는 null(고칠 것 없음)
        static string Rescue(Rig r, Dictionary<string, float> m, Vector3 p, Quaternion q, System.Func<Dictionary<HumanBodyBones, Vector3>, float> shift, int kinds = GArms | GLegs, bool foot = false)
        {
            var bones = r.poser.Begin(m, p, q); float s = shift(bones);
            var jobs = new List<Job>();
            foreach (var side in new[] { "Left", "Right" })
                foreach (bool arm in new[] { true, false })
                {
                    if ((kinds & (arm ? GArms : GLegs)) == 0) continue;
                    var j = LimbJob(m, side, arm, RescueReg, foot);
                    if (Deficit(r, j, bones, s) <= FitTolerance) continue;
                    j.bestCost = Cost(r, j, j.best, bones, s);
                    jobs.Add(j);
                }
            if (jobs.Count == 0) return null;
            if (foot) { Stage(r, m, jobs, shift, 3, -1, Coarse); Stage(r, m, jobs, shift, 3, -1, Step05); }   // 일어서기 다리는 발목부터(무릎을 바닥에서 들지 않게, 9-99 3차 고침)
            Stage(r, m, jobs, shift, 0, 1, Coarse);
            Stage(r, m, jobs, shift, 0, 1, Step05);
            {   // 9-98: ±0.6 안에서 못 올린 팔다리는 주 근육 전 범위(−1 ~ 1)에서 다시 — 비용(변화²)이 그대로라 바닥 위 중 가장 작은 변화
                var b2 = r.poser.Eval(m); float s2 = shift(b2);
                var hard = jobs.Where(j => Deficit(r, j, b2, s2) > FitTolerance).ToList();
                if (hard.Count > 0) { Stage(r, m, hard, shift, 0, 1, AbsGrid, true); Stage(r, m, hard, shift, 0, 1, Step05); }
            }
            Stage(r, m, jobs, shift, 2, -1, Coarse);
            if (foot) Stage(r, m, jobs, shift, 3, -1, Coarse);
            Stage(r, m, jobs, shift, 0, 1, Step025);
            Stage(r, m, jobs, shift, 2, -1, Step025);
            if (foot) Stage(r, m, jobs, shift, 3, -1, Step025);
            bones = r.poser.Eval(m); s = shift(bones);
            return string.Join("·", jobs.Select(j => { float d = Deficit(r, j, bones, s); return j.name + (d > FitTolerance ? $"(남음 {d:F3})" : ""); }));
        }
    }
}
#endif
