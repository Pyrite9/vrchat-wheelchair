// Pyrite9 Wheelchair — 넘어지기 궤적(누운 자세·비행 고르기·열쇠 바로잡기·바닥 지킴·몸 궤적·통과 검사·닿는 시각) — WcFall partial
//   2026-11-28 검수 리팩터(docs/review-2026-11-28.md 3절): WheelchairFall.cs의 FitLie·SolveLie·FixFallKeys·PathRescue·ChooseFlight·FloorGuard·RootPath·Check·FloorContactAt을 그대로 옮겼다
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
        // 9-104 표정: 변형별 바닥 닿는 시각 [좌우 k, 앞뒤 b] — Bake의 out contact(굽지 못한 변형은 같은 앞뒤·앞 것). 닿음 = 골반 관절이 누운 높이 + ContactTol(hs) 아래
        public const float ContactTol = 0.10f;   // 0.03이면 누운 높이에 거의 다 가라앉은 뒤(Milfy 앞 0.93s)라 바닥에 떨어진 순간(0.78s 무렵)보다 늦었다(master 렌더)
        static float FloorContactAt(Rig r, Var v, AnimationClip body)
        {
            // 재는 동안 바꾼 관절 자세는 끝에 되돌린다 — 뒤 굽기(RiseClips)가 보는 상태를 바꾸지 않게
            var all = r.root.GetComponentsInChildren<Transform>(true);
            var saved = all.Select(x => (x.localPosition, x.localRotation, x.localScale)).ToArray();
            try
            {
                float fallback = v.b == 0 ? Land : BLand;
                float Hy(float t) => Sample(r, body, t).TryGetValue(HumanBodyBones.Hips, out var p) ? p.y : float.NaN;
                float yLie = Hy(FallSec);
                if (float.IsNaN(yLie)) return fallback;
                for (float t = v.b == 0 ? Detach : BSlip; t <= FallSec + 1e-4f; t += 1f / CheckRate)
                    if (Hy(t) <= yLie + ContactTol * r.hs) return t;
                return fallback;
            }
            finally
            {
                for (int i = 0; i < all.Length; i++) { all[i].localPosition = saved[i].Item1; all[i].localRotation = saved[i].Item2; all[i].localScale = saved[i].Item3; }
            }
        }

        // 누운 자세: 방향 → 바닥 맞춤(높이) → 넘어진 의자와 떨어지게 머리 쪽으로 밀어냄(수평)
        static int FitLie(Rig r, Var v, StringBuilder log)
        {
            float hs = r.hs;
            Vector3 near = r.Near(v.k);
            float yaw = (v.b == 0 ? LieYawF : LieYawB) * Mathf.Deg2Rad;
            v.dH = ((v.b == 0 ? r.fwd : -r.fwd) * Mathf.Cos(yaw) + near * Mathf.Sin(yaw)).normalized;
            v.qLie = LieRot(v.dH, v.k);

            // 바닥 맞춤 1차 — 몸통만(팔을 풀 바닥 높이를 정함)
            var f1 = FitY(r, v.lie, v.qLie, r.t0.y, GTorso);
            // 누운 팔 풀기(9-97) — 아래 손 = 머리 앞 바닥, 위 손 = 가슴 앞 바닥. 다리는 바닥 아래면 바로잡기
            string armNote = SolveLie(r, v, new Vector3(0f, f1.y, 0f));
            // 바닥 맞춤 2차 — 팔다리까지(부위마다 두께)
            var f2 = FitY(r, v.lie, v.qLie, f1.y, GAll);
            float y = f2.y, res = f2.res; int it = f2.it; HumanBodyBones low = f2.low;
            var bones = f2.bones;
            // 바닥 맞춘 자세의 관절(수평은 몸 중심 기준, 마지막 보정 반영) — 밀어내기 판정에 평행 이동으로 쓴다
            var rel = ClearBones.Where(hb => bones.ContainsKey(hb)).Select(hb => (hb, p: bones[hb] + new Vector3(0f, res, 0f))).ToArray();
            float dist0 = v.b == 0 ? LieDistF : LieDistB;
            (float d, string what) clr = (0f, "");
            int i;
            for (i = 0; ; i++)
            {
                var spot = Flat(r.seat) + v.dH * (dist0 + i * PushStep) * hs;
                clr = (float.MaxValue, "");
                foreach (var (hb, p) in rel)
                {
                    var n = Nearest(r, v.k, AngleDeg, p + spot);
                    if (n.d < clr.d) clr = (n.d, $"{BoneName(hb)} ↔ {n.prim}");
                }
                if (clr.d >= LieClear * hs || i >= PushMax) { v.pLie = spot + Vector3.up * y; break; }
            }
            v.push = i * PushStep;
            log.AppendLine($"fall: {v.tag} 누움 — 머리 방향 {v.dH.ToString("F2")}, 몸 중심 {v.pLie.ToString("F3")} (좌석 중앙에서 수평 {(Flat(v.pLie) - Flat(r.seat)).magnitude:F2}, 밀어냄 +{v.push:F1} hs) · " +
                $"바닥 맞춤 {it}회 최저 '{BoneName(low)}' 마지막 보정 {res * 1000f:F1} mm(몸통만 맞춘 높이에서 {(y - f1.y) * 1000f:+0.0;-0.0} mm) · {armNote} · 끝 자세 여유 {clr.d:F3}({clr.what}, 문턱 {LieClear * hs:F3})");
            int w = 0;
            if (clr.d < LieClear * hs) { log.AppendLine($"fall: WARN {v.tag}: the lying pose stays {clr.d:F3} from the fallen wheelchair ({clr.what}) even after pushing {v.push:F1} hs"); w++; }
            if (Mathf.Abs(res) >= FitTolerance * 4f) { log.AppendLine($"fall: WARN {v.tag}: lying pose floor fit did not converge ({res * 1000f:F1} mm)"); w++; }
            return w;
        }

        // 근육 m·방향 q로 몸 중심을 수평 0에 두고 groups 부위가 바닥 두께에 닿게 높이만 되풀이(평행 이동이라 보통 1~2회).
        //   res = 마지막 보정량(적용 뒤엔 0에 가깝다), bones = 마지막 보정 전 샘플
        static (float y, float res, int it, HumanBodyBones low, Dictionary<HumanBodyBones, Vector3> bones) FitY(Rig r, Dictionary<string, float> m, Quaternion q, float y, int groups)
        {
            float res = 0f; int it; var low = HumanBodyBones.Hips; Dictionary<HumanBodyBones, Vector3> bones = null;
            for (it = 0; it < 5; it++)
            {
                bones = SamplePose(r, m, new Vector3(0f, y, 0f), q);   // E3 — 정지 자세 클립 하나를 다시 씀
                var cl = Clear(r, bones, groups);
                low = cl.b; res = -cl.d; y += res;
                if (Mathf.Abs(res) < FitTolerance) break;
            }
            return (y, res, Mathf.Min(it + 1, 5), low, bones);
        }

        // 누운 팔(9-97): 몸통을 바닥에 맞춘 자세(p, qLie)에서 두 팔을 목표점으로 푼다 — 아래(N) 손 = 머리 앞 바닥, 위(F) 손 = 가슴 앞 바닥.
        //   9-95 Lie 상수의 아래쪽 팔(Arm Down-Up +79°)은 옆으로 누운 몸에선 바닥을 곧장 찌르는 방향이라 손이 바닥 아래(Milfy −0.146)로 갔다.
        //   근육 각도를 손으로 고르지 않고 아바타마다 근육 → 위치를 재며 고른다(팔 스윙 근육 합이 직관과 달라서). 몸통을 뚫지 않게(TorsoR), 바닥 위(두께).
        //   다리는 바닥 아래면 최소 변경으로 바로잡기. v.lie를 고친다(넘어지기 끝·누움·일어나기 시작이 같이 씀)
        static string SolveLie(Rig r, Var v, Vector3 p)
        {
            float hs = r.hs;
            var bs = r.poser.Begin(v.lie, p, v.qLie);
            Vector3 hips = bs[HumanBodyBones.Hips], head = bs[HumanBodyBones.Head], sl = bs[HumanBodyBones.LeftUpperArm], sr = bs[HumanBodyBones.RightUpperArm];
            Vector3 up = head - hips, fwd = Flat(Vector3.Cross(sr - sl, up)).normalized, upH = Flat(up).normalized;   // 몸 앞 = 오른 × 위(수평으로)
            Vector3 tN = Flat(head) + fwd * LieHandFwdN * hs, tF = Flat((sl + sr) * 0.5f) - upH * LieHandDownF * hs + fwd * LieHandFwdF * hs;
            tN.y = HandMargin * hs; tF.y = HandMargin * hs;
            string near = v.k == 0 ? "Left" : "Right", far = v.k == 0 ? "Right" : "Left";
            var jN = LimbJob(v.lie, near, true, LieReg); jN.target = tN; jN.torso = true;
            var jF = LimbJob(v.lie, far, true, LieReg); jF.target = tF; jF.torso = true;
            var jobs = new List<Job> { jN, jF };
            System.Func<Dictionary<HumanBodyBones, Vector3>, float> zero = _ => 0f;
            foreach (var j in jobs) j.bestCost = Cost(r, j, j.best, bs, 0f);
            Stage(r, v.lie, jobs, zero, 0, 1, AbsGrid, true);
            Stage(r, v.lie, jobs, zero, 0, 1, Step10);
            Stage(r, v.lie, jobs, zero, 0, 1, Step05);
            Stage(r, v.lie, jobs, zero, 2, -1, AbsGrid, true);
            Stage(r, v.lie, jobs, zero, 0, 1, Step05);
            Stage(r, v.lie, jobs, zero, 2, -1, Step05);
            Stage(r, v.lie, jobs, zero, 0, 1, Step025);
            var after = r.poser.Eval(v.lie);
            string Arm(Job j, string what) =>
                $"{what} {j.name} 목표까지 {(after.TryGetValue(j.tip, out var x) ? (x - j.target.Value).magnitude : float.NaN):F3}" +
                (Deficit(r, j, after, 0f) > FitTolerance ? $"(바닥 아래 {Deficit(r, j, after, 0f):F3})" : "") +
                $"(근육 {string.Join("/", j.best.Select(u => u.ToString("F2")))})";
            string legs = Rescue(r, v.lie, p, v.qLie, zero, GLegs);
            return $"누운 팔 — {Arm(jN, "아래")} · {Arm(jF, "위")}" + (legs != null ? $" · 다리 바로잡음 {legs}" : "");
        }

        // 넘어지기 열쇠(처음 = 앉기, 끝 = 누움 빼고)의 팔다리를 그 시각 루트 자리에서 바닥 위로(9-97)
        static string FixFallKeys(Rig r, (float t, Dictionary<string, float> m)[] keys, System.Func<float, (Vector3, Quaternion)> rootFn)
        {
            var notes = new List<string>();
            for (int i = 1; i < keys.Length - 1; i++)
            {
                var (p, q) = rootFn(keys[i].t);
                var n = Rescue(r, keys[i].m, p, q, _ => 0f);
                if (n != null) notes.Add($"{keys[i].t:F2}s {n}");
            }
            return notes.Count > 0 ? string.Join(" / ", notes) : "없음";
        }

        // 열쇠 사이 경로 바로잡기(9-98 2차) — 근육 열쇠는 ClampedAuto 곡선·루트는 rootFn이라, 열쇠 자세가 바닥 위여도 그 사이(보간)에서 팔다리가 바닥을 가를 수 있다
        //   (누움 → 버팀: 굽힌 다리 → 앞으로 편 다리로 가며 몸도 돌아 발끝이 바닥 아래로 호를 그림 — 9-98 1차 바닥 지킴 앞 0.241 @0.15·뒤 0.237 @0.12, 몸 전체가 0.2 m 뜸).
        //   클립을 굽고 SampleRate마다 바닥 여유(Clear)를 재, 근육 열쇠 사이 구간마다 가장 깊은 프레임(PathTol보다 깊고 양쪽 열쇠에서 PathGap 넘게 떨어진)에
        //   그 시각의 보간 근육을 새 근육 열쇠로 넣고 그 시각 루트 자리에서 Rescue(바닥 아래 팔다리만 근육 변화 최소로) — 다시 굽고 재기를 PathIters번까지.
        //   루트 열쇠(rk)는 그대로 — 넣는 건 근육 열쇠뿐이라 몸 궤적은 안 바뀐다. 몸통이 깊은 것·남은 깊이는 바닥 지킴이 맡는다
        const float PathTol = 0.01f;   // hs — 이보다 깊으면 열쇠를 넣는다(FloorTol과 같게)
        const float PathGap = 0.04f;   // 초 — 기존 열쇠와 이만큼 떨어진 프레임에만(곡선이 꺾이지 않게)
        const int PathIters = 4;
        static string PathRescue(Rig r, float len, System.Func<float, (Vector3, Quaternion)> rootFn, List<(float t, Dictionary<string, float> m)> mk, float footUntil = -1f,
            float gap = PathGap, float until = float.MaxValue, int iters = PathIters)
        {
            var notes = new List<string>();
            int n = Mathf.Max(1, Mathf.CeilToInt(len * SampleRate));
            for (int it = 0; it < iters; it++)
            {
                var tmp = MakeClip(r, "WC_FallPath", len, rootFn, mk, false, null);
                var worst = new (float d, float t, HumanBodyBones b)[mk.Count];   // [j] = 구간 (mk[j − 1].t, mk[j].t)
                for (int i = 0; i <= n; i++)
                {
                    float t = len * i / n;
                    if (t > until) break;
                    int j = mk.FindIndex(x => x.t > t);
                    if (j <= 0 || t - mk[j - 1].t < gap || mk[j].t - t < gap) continue;
                    var c = Clear(r, Sample(r, tmp, t));
                    if (-c.d > worst[j].d) worst[j] = (-c.d, t, c.b);
                }
                var curves = AnimationUtility.GetCurveBindings(tmp).Where(b => !b.propertyName.StartsWith("Root"))
                    .Select(b => (b.propertyName, AnimationUtility.GetEditorCurve(tmp, b))).ToList();
                Object.DestroyImmediate(tmp);
                var ins = new List<(float t, Dictionary<string, float> m)>();
                for (int j = 1; j < mk.Count; j++)
                {
                    if (worst[j].d <= PathTol * r.hs) continue;
                    float t = worst[j].t;
                    var m = curves.ToDictionary(c => c.propertyName, c => c.Item2.Evaluate(t));
                    var (p, q) = rootFn(t);
                    var fix = Rescue(r, m, p, q, _ => 0f, GArms | GLegs, t < footUntil);   // 일어서기(footUntil 전)는 발목도
                    if (fix == null) { notes.Add($"{t:F2}s {BoneName(worst[j].b)} {worst[j].d:F3}(몸통 — 바닥 지킴)"); continue; }
                    notes.Add($"{t:F2}s {BoneName(worst[j].b)} {worst[j].d:F3} → {fix}");
                    ins.Add((t, m));
                }
                if (ins.Count == 0) break;
                foreach (var x in ins) { int at = mk.FindIndex(y => y.t > x.t); mk.Insert(at < 0 ? mk.Count : at, x); }
            }
            return notes.Count > 0 ? string.Join(" / ", notes.Distinct()) : "없음";
        }

        // 앞 비행 궤적 고르기(9-98) — 무릎 ↔ 넘어지는 의자 발판 통과(9-95 −0.012, 9-97은 바닥 지킴이 비행 중 몸을 올리며 −0.030 @0.57 — 의자가 왼쪽으로 기울면
        //   오른 발판이 들려 올라와 뜬 무릎과 만난다)를 궤적으로 푼다. 후보 = 바깥 부풂(FlyOuts — 발판에서 옆으로 비킴) × 솟음 더함(FlyApexAdd) × 수평 앞당김(Ease.Out — 발판 위를 빨리 지남).
        //   변화가 작은 순으로 실제처럼 굽고(열쇠 바로잡기 → 바닥 지킴 → 클립) 통과 최소를 재 PassWarn을 넘는 첫 후보, 없으면 통과 최소가 가장 큰 후보
        //   9-98 2차: 1차 후보 12개(부풂 ≤ 0.30·솟음 +0.10·앞당김 1단)가 다 문턱 아래(가장 좋은 것 = 부풂 0·솟음 +0.10·앞당김, 0.052 / 문턱 0.054) —
        //   그 방향(솟음·앞당김)을 늘려 부풂 4 × 솟음 6 × 앞당김 3 = 72후보, 변화 작은 순으로 FlyTries개까지만 굽는다(빌드 시간)
        //   2026-11-28 E1·E2(docs/review-2026-11-28.md 2절): ① 열쇠 바로잡기(FixFallKeys)는 후보마다 하지 않고 고르기 전에 한 번 v.keys에 바로 —
        //   열쇠 시각엔 후보 값이 안 들어간다(앞: 이탈 0.40까진 Attached, 착지 Land는 s = 1이라 bump 0·앞당김 sh 1, 그 뒤 구간은 후보 무관 / 뒤: 빠짐 BSlip까진 Lean,
        //   BLand는 s = 1 — 같은 이유). 그래서 전처럼 후보마다 사본에 해도 같은 값. ② 고른 후보의 열쇠(뒤는 열쇠 사이 바로잡기를 넣은 것)·바닥 지킴을
        //   v.keys·v.pathNote·v.guard로 넘겨 Bake가 다시 굽지 않는다. 바닥 지킴 fn의 루트(RootPath)는 v.fly*를 부를 때마다 읽으므로 끝에 고른 값으로 되돌린 뒤에 쓴다.
        //   열쇠 사전은 이 뒤로 고치지 않는다(PathRescue는 새 열쇠 사전만 끼우고 그것만 고친다) → 후보끼리 v.keys의 사전을 나눠 써도 된다
        static readonly float[] FlyOuts = { 0f, 0.15f, 0.30f, 0.45f }, FlyApexAdd = { 0f, 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        const int FlyLeads = 3, FlyTries = 30;
        static void ChooseFlight(Rig r, Var v)
        {
            var cands = (from o in FlyOuts from a in FlyApexAdd from lead in Enumerable.Range(0, FlyLeads)
                         select (o, a, lead, cost: o + a + 0.05f * lead)).OrderBy(c => c.cost).ThenBy(c => c.lead).Take(FlyTries).ToList();
            (float d, string what, float t) best = (float.MinValue, "", 0f);
            int bestI = 0, tried = 0;
            float apex0 = v.b == 0 ? FlyApex : BFlyApex;   // 9-99 뒤 변형은 떨어짐(바퀴 너머) — 같은 후보 틀로 바깥 부풂·솟음·앞당김을 고른다
            var air = Air(v.b);
            v.fixNote = FixFallKeys(r, v.keys, RootPath(r, v));   // E1 — 9-97 열쇠 자세의 팔다리를 바닥 위로(후보와 무관, 한 번)
            (float t, Dictionary<string, float> m)[] bestKeys = null; Guard bestGuard = null; string bestPath = "";
            for (int i = 0; i < cands.Count; i++)
            {
                var c = cands[i];
                v.flyOut = c.o; v.flyApex = apex0 + c.a; v.flyLead = c.lead;
                var keys = v.keys;
                var rootFn = RootPath(r, v);
                string path = "";
                if (v.b == 1) { var kl = keys.ToList(); path = PathRescue(r, FallSec, rootFn, kl); keys = kl.ToArray(); }   // 9-99 2차 — 뒤는 열쇠 사이 바로잡기
                var g = FloorGuard(r, FallSec, rootFn, keys, air.a0, air.a1);   // 9-97 프레임마다 루트 올림
                var clip = MakeClip(r, "WC_FallFly", FallSec, g.fn, keys, false, null);
                var pass = PassMin(r, v, clip, null);
                Object.DestroyImmediate(clip);
                tried++;
                bool better = pass.d > best.d;
                if (better) { best = pass; bestI = i; }
                if (better || i == 0) { bestKeys = keys; bestGuard = g; bestPath = path; }   // E2 — bestI 후보의 결과(i == 0: 통과 값이 NaN이어도 bestI 기본 0과 맞게)
                if (pass.d >= PassWarn * r.hs) break;
            }
            var b = cands[bestI];
            v.flyOut = b.o; v.flyApex = apex0 + b.a; v.flyLead = b.lead;
            v.keys = bestKeys; v.guard = bestGuard;
            if (v.b == 1) v.pathNote = bestPath;
            v.flyNote = (v.b == 0 ? "비행" : "떨어짐") + $" 궤적 바깥 부풂 {b.o:F2}·솟음 {v.flyApex:F2} hs·{(b.lead == 0 ? "고르게" : $"앞당김 {b.lead}단")}(후보 {tried}/{cands.Count} 구움 — 전체 {FlyOuts.Length * FlyApexAdd.Length * FlyLeads} 중 변화 작은 순, 고른 것 통과 {best.d:F3} {best.what} @{best.t:F2}s)";
        }

        // 바닥 지킴(9-97) — 열쇠 사이 보간·궤적에서 바닥 아래로 간 부위만큼 루트를 올린다. 클립을 한 번 굽고 SampleRate마다 '가장 깊은 부위'를 재
        //   (평행 이동이라 올린 만큼 정확히 올라감) 삼각 창 GuardWin으로 앞뒤에 펴서 잇는다(이웃 프레임 필요량 × (1 − 거리/창) 중 최대 — 필요량보다 덜 올리지 않음).
        //   처음·끝 프레임은 0으로 둔다 — 이웃 클립(앉기·누움)과 이어지게. 거기서 필요한 양은 ends로 알린다(누움은 바닥 맞춤으로 0이어야 정상)
        sealed class Guard
        {
            public System.Func<float, (Vector3, Quaternion)> fn;
            public float max, at, maxG, atG, ends; public string what = "", whatG = "";
            public float[] lift; public float len;   // 실제 올림(프레임마다, 9-99 3차 — 구간 최대용)
            public (float d, float t) MaxIn(float a, float b)
            {
                (float d, float t) best = (0f, a);
                if (lift == null) return best;
                int n = lift.Length - 1;
                for (int i = 0; i <= n; i++) { float t = len * i / n; if (t >= a && t <= b && lift[i] > best.d) best = (lift[i], t); }
                return best;
            }
            public string Note => $"바닥 지킴(루트 올림) 최대 {max:F3}" + (max > 0f ? $"(@{at:F2}s {what})" : "") +
                (maxG < max - 1e-6f ? $", 공중 구간 밖 {maxG:F3}" + (maxG > 0f ? $"(@{atG:F2}s {whatG})" : "") : "") +
                (ends > FitTolerance ? $", 처음·끝 프레임 바닥 아래 {ends:F3}(안 올림)" : "");
            public int Warn(Rig r, string tag, string when, StringBuilder log)
            {
                if (maxG <= LiftWarn * r.hs) return 0;
                log.AppendLine($"fall: WARN {tag}: while {when} the floor guard lifts the body {maxG:F3} ({whatG} at {atG:F2}s) — a key pose goes through the floor and the body floats");
                return 1;
            }
        }

        static Guard FloorGuard(Rig r, float len, System.Func<float, (Vector3, Quaternion)> rootFn, IList<(float t, Dictionary<string, float> m)> keys, float air0, float air1)
        {
            var g = new Guard();
            var tmp = MakeClip(r, "WC_FallGuard", len, rootFn, keys, false, null);
            int n = Mathf.Max(1, Mathf.CeilToInt(len * SampleRate));
            var need = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = len * i / n;
                var c = Clear(r, Sample(r, tmp, t));
                need[i] = Mathf.Max(0f, -c.d);
                if (need[i] > g.max) { g.max = need[i]; g.at = t; g.what = BoneName(c.b); }
                bool air = t > air0 && t < air1;   // 공중(비행·굴러 나옴) — 여기서 올리는 건 궤적이 바뀔 뿐
                if (!air && need[i] > g.maxG) { g.maxG = need[i]; g.atG = t; g.whatG = BoneName(c.b); }
            }
            Object.DestroyImmediate(tmp);
            int w = Mathf.Max(1, Mathf.RoundToInt(GuardWin * SampleRate));
            var L = new float[n + 1];
            for (int i = 0; i <= n; i++)
                for (int j = Mathf.Max(0, i - w); j <= Mathf.Min(n, i + w); j++)
                    L[i] = Mathf.Max(L[i], need[j] * (1f - Mathf.Abs(i - j) / (w + 1f)));
            g.ends = Mathf.Max(need[0], need[n]);
            L[0] = 0f; L[n] = 0f;
            g.lift = L; g.len = len;
            g.fn = t =>
            {
                var (p, q) = rootFn(t);
                float x = Mathf.Clamp(t / len * n, 0f, n); int i0 = Mathf.Min(n - 1, Mathf.FloorToInt(x));
                return (p + Vector3.up * Mathf.Lerp(L[i0], L[i0 + 1], x - i0), q);
            };
            return g;
        }

        // 옆으로 누운 몸 방향: 몸 위 = 머리 방향, 넘어진 쪽 옆구리가 바닥(왼쪽이면 몸 오른쪽이 위), 가슴을 바닥 쪽으로 LieRollDeg
        public static Quaternion LieRot(Vector3 dH, int k)
        {
            Vector3 right = k == 0 ? Vector3.up : Vector3.down;
            Vector3 a = Quaternion.AngleAxis(LieRollDeg, dH) * right, b = Quaternion.AngleAxis(-LieRollDeg, dH) * right;
            right = Vector3.Cross(a, dH).y < Vector3.Cross(b, dH).y ? a : b;   // 몸 앞(= 오른 × 위)이 아래를 조금 보게
            return Quaternion.LookRotation(Vector3.Cross(right, dH), dH);
        }

        // 의자에 붙은 몸(앉은 자세 + 의자 기준 변위 extra)을 의자와 같이 t초 각도로
        static (Vector3, Quaternion) Attached(Rig r, int k, float t, Vector3 extra)
        {
            var R = r.Tilt(k, ChairDeg(t));
            return (r.pivot[k] + R * (r.t0 + extra - r.pivot[k]), R * r.q0);
        }

        static float SegS(float t, (float t, float y)[] keys)
        {
            for (int i = 1; i < keys.Length; i++)
                if (t <= keys[i].t) return Mathf.Lerp(keys[i - 1].y, keys[i].y, WcAnim.EaseS((t - keys[i - 1].t) / Mathf.Max(1e-4f, keys[i].t - keys[i - 1].t)));
            return keys[keys.Length - 1].y;
        }

        // 몸 중심·방향 궤적(루트 local) — 9-94 1절 표
        static System.Func<float, (Vector3, Quaternion)> RootPath(Rig r, Var v)
        {
            float hs = r.hs; int k = v.k;
            Vector3 up = Vector3.up;
            if (v.b == 0)
            {
                Vector3 lift = (up * LiftUp + r.fwd * LiftFwd) * hs;
                var (p40, q40) = Attached(r, k, Detach, lift);
                Vector3 lieH = Flat(v.pLie), land = lieH - v.dH * (Slide1 + Slide2) * hs, land2 = land + v.dH * Slide1 * hs;
                float yLie = v.pLie.y, yLand = yLie + LandAbove * hs;
                var yImpact = new[] { (Land, yLand), (0.85f, yLie - Squash * hs), (0.90f, yLie + Rebound * hs), (Settle, yLie) };
                // 9-97 머리부터: 착지(Land)에 몸이 다 눕고 머리가 LandPitch만큼 낮게 → 충돌 동안 다리가 늦게 떨어지며 누움.
                //   9-95는 Detach → Settle 한 번의 Slerp라 Land에 70%만 누워 발이 아래(Milfy 발끝 −0.126 @0.75). 이탈 직후는 9-95와 거의 같게 u²(0.53초 14% — 9-95 13%)
                var qLand = Quaternion.AngleAxis(LandPitch, Vector3.Cross(Vector3.up, v.dH).normalized) * v.qLie;   // 몸 위(= dH)가 아래로
                return t =>
                {
                    if (t <= Detach) return Attached(r, k, t, t <= LiftStart ? Vector3.zero : lift * WcAnim.EaseS((t - LiftStart) / (Detach - LiftStart)));
                    var q = t >= Settle ? v.qLie
                        : t <= Land ? Quaternion.Slerp(q40, qLand, Shape(Ease.In, (t - Detach) / (Land - Detach)))
                        : Quaternion.Slerp(qLand, v.qLie, WcAnim.EaseS((t - Land) / (Settle - Land)));
                    if (t <= Land)
                    {
                        float s = (t - Detach) / (Land - Detach), bump = 4f * s * (1f - s);
                        float sh = s; for (int i = 0; i < v.flyLead; i++) sh = Shape(Ease.Out, sh);   // 9-98 앞당김(1 = 1 − (1 − s)², 2 = 1 − (1 − s)⁴)
                        var h = Vector3.Lerp(Flat(p40), land, sh) + r.Near(k) * v.flyOut * hs * bump;   // 9-98 바깥 부풂
                        return (h + up * (Mathf.Lerp(p40.y, yLand, s) + v.flyApex * hs * bump), q);
                    }
                    if (t <= Settle) return (Vector3.Lerp(land, land2, (t - Land) / (Settle - Land)) + up * SegS(t, yImpact), q);
                    return (Vector3.Lerp(land2, lieH, Shape(Ease.Out, (t - Settle) / (FallSec - Settle))) + up * yLie, q);   // 감속하며 미끄러짐
                };
            }
            else
            {
                // 9-99 옆 뒤로 떨어짐 — ① 빠짐(LiftStart → BSlip): 의자와 같이 기울며 의자 기준으로 골반이 위 먼저(Ease.Out) → 바깥(Ease.In)으로
                //   넘어지는 쪽 바퀴 위끝·팔걸이 윗면 중 높은 것 + BRimClear 위, 바퀴 가운데 면 + BRimOut 바깥까지. 뒤로 BRimBack, 몸은 BRecline 젖힘(가속하며)
                //   ② 떨어짐(BSlip → BLand): 바퀴 너머 착지점(누운 자리에서 발 쪽으로 Slide1 + Slide2)으로 포물선(바깥 부풂·솟음·앞당김 = ChooseFlight).
                //   몸은 등이 바닥 쪽으로 BLandRoll·머리 쪽 LandPitch 기운 자세로 — 넘어지는 쪽 어깨·등부터 닿음 ③ 반동(앞과 같은 높이 곡선) ④ 머리 쪽(뒤 바깥)으로 미끄러지며 옆 누움
                Vector3 near = r.Near(k);
                var wh = r.wheel[k];
                float sx = k == 0 ? -1f : 1f;
                float armTop = r.m2r.MultiplyPoint3x4(new Vector3(r.sideX[k] + sx * ArmOff, ArmTubeY + ArmTubeR, ArmZ1)).y;
                float topY = Mathf.Max(wh.a.y + wh.r, armTop) + BRimClear * hs;
                Vector3 slipOut = near * Mathf.Max(0f, Vector3.Dot(wh.a - r.hipSeat, near) + BRimOut * hs);
                Vector3 slipUp = up * Mathf.Max(0f, topY - r.hipSeat.y);
                Vector3 slipBack = -r.fwd * BRimBack * hs;
                (Vector3, Quaternion) Lean(float t, float u)
                {
                    var R = r.Tilt(k, ChairDeg(t));
                    var x = slipOut * (u * u * u) + slipUp * Shape(Ease.Out, u) + slipBack * u;   // 바깥은 u³ — 위로 다 오른 뒤에 옆으로(9-99 1차 u²는 u 0.6에 무릎이 팔걸이 바로 위)
                    return (r.pivot[k] + R * (r.t0 + x - r.pivot[k]), R * Quaternion.AngleAxis(-BRecline * Shape(Ease.In, u), r.right) * r.q0);   // − = 뒤로 젖힘
                }
                var (p55, q55) = Lean(BSlip, 1f);
                Vector3 lieH = Flat(v.pLie), land = lieH - v.dH * (Slide1 + Slide2) * hs, land2 = land + v.dH * Slide1 * hs;
                float yLie = v.pLie.y, yLand = yLie + BLandAbove * hs;
                var yImpact = new[] { (BLand, yLand), (0.85f, yLie - Squash * hs), (0.90f, yLie + Rebound * hs), (BSettle, yLie) };
                var pitch = Quaternion.AngleAxis(LandPitch, Vector3.Cross(Vector3.up, v.dH).normalized);
                Quaternion qa = pitch * Quaternion.AngleAxis(BLandRoll, v.dH) * v.qLie, qb = pitch * Quaternion.AngleAxis(-BLandRoll, v.dH) * v.qLie;
                var qLand = (qa * Vector3.forward).y >= (qb * Vector3.forward).y ? qa : qb;   // 몸 앞이 위로 = 등이 바닥 쪽
                return t =>
                {
                    if (t <= LiftStart) return Lean(t, 0f);
                    if (t <= BSlip) return Lean(t, WcAnim.EaseS((t - LiftStart) / (BSlip - LiftStart)));
                    var q = t >= BSettle ? v.qLie
                        : t <= BLand ? Quaternion.Slerp(q55, qLand, WcAnim.EaseS((t - BSlip) / (BLand - BSlip)))
                        : Quaternion.Slerp(qLand, v.qLie, WcAnim.EaseS((t - BLand) / (BSettle - BLand)));
                    if (t <= BLand)
                    {
                        float s = (t - BSlip) / (BLand - BSlip), bump = 4f * s * (1f - s);
                        float sh = s; for (int i = 0; i < v.flyLead; i++) sh = Shape(Ease.Out, sh);
                        var h = Vector3.Lerp(Flat(p55), land, sh) + near * v.flyOut * hs * bump;
                        return (h + up * (Mathf.Lerp(p55.y, yLand, Shape(Ease.In, s)) + v.flyApex * hs * bump), q);   // 떨어지며 가속
                    }
                    if (t <= BSettle) return (Vector3.Lerp(land, land2, (t - BLand) / (BSettle - BLand)) + up * SegS(t, yImpact), q);
                    return (Vector3.Lerp(land2, lieH, Shape(Ease.Out, (t - BSettle) / (FallSec - BSettle))) + up * yLie, q);
                };
            }
        }

        // 넘어지기 클립의 몸(골반·머리·무릎) ↔ 휠체어(바퀴·등받이·발판) 최소 거리 — 앞은 이탈부터, 뒤는 BCheckFrom부터. floor가 있으면 바닥 여유도(0초부터)
        static (float d, string what, float t) PassMin(Rig r, Var v, AnimationClip clip, FloorStat floor)
        {
            float from = v.b == 0 ? Detach : BCheckFrom;
            (float d, string what, float t) pass = (float.MaxValue, "", 0f);
            int n = Mathf.CeilToInt(FallSec * CheckRate);
            for (int i = 0; i <= n; i++)
            {
                float t = FallSec * i / n;
                if (floor == null && t < from - 1e-4f) continue;
                var bones = Sample(r, clip, t);
                floor?.Add(r, bones, t);
                if (t < from - 1e-4f) continue;
                float deg = ChairDeg(t);
                foreach (var hb in PassBones)
                {
                    if (!bones.TryGetValue(hb, out var p)) continue;
                    var nr = v.b == 0 ? Nearest(r, v.k, deg, p) : NearestRise(r, v.k, deg, p, true);   // 9-99 뒤는 팔걸이 위로 빠지므로 팔걸이도(좌석은 뺌 — 처음엔 앉아 있다)
                    if (nr.d < pass.d) pass = (nr.d, $"{BoneName(hb)} ↔ {nr.prim}", t);
                }
            }
            return pass;
        }

        // 몸 궤적(골반·머리·무릎)과 휠체어(바퀴·등받이·발판) 최소 거리, 바닥 여유(9-97 — 몸통·다리·팔, 몸 클립 + 팔 레이어 클립)
        static int Check(Rig r, Var v, AnimationClip body, AnimationClip arms, StringBuilder log)
        {
            float hs = r.hs, from = v.b == 0 ? Detach : BCheckFrom;
            var floor = new FloorStat();
            var clip = Merged(body, arms);   // 팔 레이어가 팔을 덮어쓴 결과(인게임과 같음)
            var pass = PassMin(r, v, clip, floor);
            Object.DestroyImmediate(clip);
            int w = 0;
            log.AppendLine($"fall: {v.tag} 궤적 — 통과 최소 {pass.d:F3}({pass.what} @{pass.t:F2}s, {from:F2}s부터, 문턱 {PassWarn * hs:F3}" + (v.b == 0 ? "" : ", 부품에 팔걸이 더함") + $") · {v.flyNote}");
            log.AppendLine($"fall: {v.tag} 궤적 바닥 — {floor.Note} · {v.guard.Note} · 팔다리 바로잡음 {v.fixNote}" + (v.b == 1 ? $" · 열쇠 사이 바로잡기 {v.pathNote}" : ""));
            if (pass.d < PassWarn * hs) { log.AppendLine($"fall: WARN {v.tag}: the body passes {pass.d:F3} from the wheelchair ({pass.what} at {pass.t:F2}s)"); w++; }
            w += floor.Warn(r, v.tag, "", log);
            w += v.guard.Warn(r, v.tag, "falling", log);
            return w;
        }
    }
}
#endif
