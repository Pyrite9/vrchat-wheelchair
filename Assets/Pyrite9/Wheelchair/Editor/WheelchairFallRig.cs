// Pyrite9 Wheelchair — 넘어지기 굽기 공용(리그·검사 부품·근육·샘플·클립) — WcFall partial
//   2026-11-28 검수 리팩터(docs/review-2026-11-28.md 3절): WheelchairFall.cs의 Rig·Var·Prim·근육 사전·바닥 부위·Sample·MakeClip·ChairClip·좌석 부품을 그대로 옮겼다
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
        // ---------------------------------------------------------------- 굽기 내부
        sealed class Rig
        {
            public Transform root; public Animator anim; public float hs; public AnimationClipSettings settings;
            public Vector3 axis, fwd, right, seat;                    // 루트 기준(단위 = 루트 local). fwd·right는 수평 단위
            public Vector3 hipSeat;                                   // 앉은 골반 관절(루트 local, 9-99)
            public readonly Vector3[] pivot = new Vector3[2]; public readonly float[] sign = new float[2];
            public Vector3 t0; public Quaternion q0;                  // 앉기 몸 중심(루트 local)·방향
            public Dictionary<string, float> sit;                     // 앉기 근육(정규값) — 루트·IK 목표 커브 뺌
            public readonly List<Prim> prims = new List<Prim>();      // 통과 검사(휠체어 원래 자세, 루트 기준)
            public readonly Prim[] wheel = new Prim[2];               // 뒷바퀴 [0] 왼 · [1] 오른(prims에 있는 것, 9-99 뒤 빠짐)
            // 일어나기(9-96)
            public Matrix4x4 m2r;                                     // 휠체어 모델 좌표 → 루트 local
            public readonly float[] sideX = new float[2];             // WC_Side_L/R x(모델, 부호 그대로)
            public float footTipZ;                                    // 발판 앞끝 z(모델, 9-99 돌아서기 자리)
            public readonly List<Prim> risePrims = new List<Prim>();  // prims + 좌석·팔걸이
            public Poser poser;                                       // 팔다리 풀기(9-97)
            public AnimationClip poseClip;                            // 정지 자세 재기용 클립 하나(E3 PlacePose — Bake가 끝에 지운다)
            public AnimationClipSettings poseClipFresh;               //   그 클립을 처음 만들었을 때 설정
            public Quaternion Tilt(int k, float deg) => Quaternion.AngleAxis(sign[k] * deg, axis);
            public Vector3 Near(int k) => k == 0 ? -right : right;   // 넘어지는 쪽 수평 방향
        }

        sealed class Var
        {
            public int k, b; public string tag;
            public (float t, Dictionary<string, float> m)[] keys;
            public Dictionary<string, float> lie;
            public Vector3 dH;                // 누운 머리 방향(수평 단위)
            public Quaternion qLie; public Vector3 pLie;   // 누운 몸 방향·중심(루트 local)
            public float push;                // 밀어낸 거리(hs)
            public string fixNote;            // 넘어지기 열쇠 팔다리 바로잡기(9-97)
            public Guard guard;               // 넘어지기 바닥 지킴(9-97)
            public float flyOut, flyApex = FlyApex; public int flyLead;   // 앞 비행 궤적(9-98 ChooseFlight가 고름) — 바깥 부풂(hs)·솟음(hs)·수평 앞당김(0 고르게 · 1 Ease.Out · 2 더 세게)
            public string flyNote = "";
            public string pathNote = "";      // 뒤 넘어지기 열쇠 사이 바로잡기(9-99 2차)
            public float contact;             // 골반이 바닥 높이에 닿는 시각(9-104 표정 — 놀람 → 아픔)
        }

        struct Prim { public string name; public int kind; public Vector3 a, u, v; public float r, h; }   // kind 0 원판(a 중심·u 법선·r·h 반두께), 1 판(a + s·u + t·v), 2 막대(a → a+u, 반지름 r)

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static readonly Regex RootOrGoal = new Regex(@"^(Root|Motion|LeftFoot|RightFoot|LeftHand|RightHand)[TQ]\.");
        static readonly Dictionary<string, int> MuscleIndex = HumanTrait.MuscleName.Select((n, i) => (n, i)).GroupBy(x => x.n).ToDictionary(g => g.Key, g => g.First().i);
        static float ToDeg(int mi, float v) => v >= 0 ? v * HumanTrait.GetMuscleDefaultMax(mi) : v * -HumanTrait.GetMuscleDefaultMin(mi);
        static float FromDeg(int mi, float a) => a >= 0 ? a / HumanTrait.GetMuscleDefaultMax(mi) : a / -HumanTrait.GetMuscleDefaultMin(mi);

        static bool IsArm(string n) =>
            n.StartsWith("Left Shoulder ") || n.StartsWith("Right Shoulder ") || n.StartsWith("Left Arm ") || n.StartsWith("Right Arm ") ||
            n.StartsWith("Left Forearm ") || n.StartsWith("Right Forearm ") || n.StartsWith("Left Hand ") || n.StartsWith("Right Hand ");

        static void ReadSit(Rig r, AnimationClip sit)
        {
            r.sit = new Dictionary<string, float>();
            float V(string prop, float def)
            {
                var cv = AnimationUtility.GetEditorCurve(sit, EditorCurveBinding.FloatCurve("", typeof(Animator), prop));
                return cv != null && cv.length > 0 ? cv.Evaluate(0f) : def;
            }
            r.t0 = new Vector3(V("RootT.x", 0f), V("RootT.y", 0f), V("RootT.z", 0f)) * r.hs;
            r.q0 = new Quaternion(V("RootQ.x", 0f), V("RootQ.y", 0f), V("RootQ.z", 0f), V("RootQ.w", 1f)).normalized;
            foreach (var b in AnimationUtility.GetCurveBindings(sit))
            {
                if (b.path != "" || b.type != typeof(Animator) || RootOrGoal.IsMatch(b.propertyName)) continue;
                var cv = AnimationUtility.GetEditorCurve(sit, b);
                if (cv != null) r.sit[b.propertyName] = cv.Evaluate(0f);
            }
        }

        // 앉기 근육 + 열쇠 자세 각도(N/F → 왼·오른, 오른쪽으로 넘어지면 몸통·머리 Left-Right 부호 뒤집음)
        static Dictionary<string, float> Pose(Dictionary<string, float> sit, D[] ds, int k, List<string> bad)
        {
            var m = new Dictionary<string, float>(sit);
            string nearS = k == 0 ? "Left " : "Right ", farS = k == 0 ? "Right " : "Left ";
            foreach (var d in ds)
            {
                string name; float deg = d.deg;
                if (d.m.StartsWith("N ")) name = nearS + d.m.Substring(2);
                else if (d.m.StartsWith("F ")) name = farS + d.m.Substring(2);
                else { name = d.m; if (k == 1 && name.Contains("Left-Right")) deg = -deg; }
                if (!MuscleIndex.TryGetValue(name, out int mi)) { bad.Add(name); continue; }
                m.TryGetValue(name, out float v);
                m[name] = FromDeg(mi, ToDeg(mi, v) + deg);
            }
            return m;
        }

        static void AddPrims(Rig r, Transform model, Transform wcRoot, Transform wl, Transform wr,
            System.Func<Vector3, Vector3> RP, System.Func<Vector3, Vector3> RV)
        {
            float rad = RV(new Vector3(0f, WheelchairFit.WheelR, 0f)).magnitude, half = RV(new Vector3(TireHalf, 0f, 0f)).magnitude;
            Vector3 nrm = RV(Vector3.right).normalized;
            r.prims.Add(new Prim { name = "바퀴 왼", kind = 0, a = r.root.InverseTransformPoint(wl.position), u = nrm, r = rad, h = half });
            r.prims.Add(new Prim { name = "바퀴 오른", kind = 0, a = r.root.InverseTransformPoint(wr.position), u = nrm, r = rad, h = half });
            float X(string bone, float def) { var t = wcRoot.Find(bone); return t != null ? model.InverseTransformPoint(t.position).x : def; }
            float xl = X("WC_Side_L", -RailX), xr = X("WC_Side_R", RailX);
            var a = RP(new Vector3(xl, BackY0, BackZ0));
            r.prims.Add(new Prim { name = "등받이", kind = 1, a = a, u = RP(new Vector3(xr, BackY0, BackZ0)) - a, v = RP(new Vector3(xl, BackY1, BackZ1)) - a });
            float pr = RV(new Vector3(PlateR, 0f, 0f)).magnitude;
            foreach (var s in new[] { "L", "R" })
            {
                var f = wcRoot.Find("WC_Foot_" + s); var ft = wcRoot.Find("WC_FootTip_" + s);
                if (f == null || ft == null) continue;
                var fa = r.root.InverseTransformPoint(f.position);
                r.prims.Add(new Prim { name = "발판 " + (s == "L" ? "왼" : "오른"), kind = 2, a = fa, u = r.root.InverseTransformPoint(ft.position) - fa, r = pr });
            }
            var wp = r.prims.Where(p => p.kind == 0).OrderBy(p => Vector3.Dot(p.a, r.right)).ToArray();   // 왼 = right 쪽으로 작은 것
            r.wheel[0] = wp[0]; r.wheel[1] = wp[wp.Length - 1];
        }

        static float Dist(Prim p, Vector3 x)
        {
            switch (p.kind)
            {
                case 0:
                {
                    var d = x - p.a; float hh = Vector3.Dot(d, p.u); float rl = (d - hh * p.u).magnitude;
                    return (rl <= p.r ? Mathf.Abs(hh) : Mathf.Sqrt((rl - p.r) * (rl - p.r) + hh * hh)) - p.h;
                }
                case 1:
                {
                    var d = x - p.a;
                    float uu = Vector3.Dot(p.u, p.u), uv = Vector3.Dot(p.u, p.v), vv = Vector3.Dot(p.v, p.v), du = Vector3.Dot(d, p.u), dv = Vector3.Dot(d, p.v);
                    float det = uu * vv - uv * uv;
                    float s = det > 1e-12f ? Mathf.Clamp01((du * vv - dv * uv) / det) : 0f, t = det > 1e-12f ? Mathf.Clamp01((dv * uu - du * uv) / det) : 0f;
                    return (p.a + s * p.u + t * p.v - x).magnitude;
                }
                default:
                {
                    float s = Mathf.Clamp01(Vector3.Dot(x - p.a, p.u) / Mathf.Max(1e-12f, Vector3.Dot(p.u, p.u)));
                    return (p.a + s * p.u - x).magnitude - p.r;
                }
            }
        }

        // 의자가 deg만큼 넘어졌을 때 점 x와 가장 가까운 부품(x를 의자 원래 자세 기준으로 되돌려 잰다)
        static (float d, string prim) Nearest(Rig r, int k, float deg, Vector3 x)
        {
            var back = Quaternion.Inverse(r.Tilt(k, deg));
            var xr = r.pivot[k] + back * (x - r.pivot[k]);
            float best = float.MaxValue; string name = "";
            foreach (var p in r.prims) { float d = Dist(p, xr); if (d < best) { best = d; name = p.name; } }
            return (best, name);
        }

        // 바닥 부위(9-97) — (본, 두께 hs, 무리 0 몸통 · 1 다리 · 2 팔). 9-95·9-96은 몸통 + 무릎만 봐서 발·손이 바닥 아래로 가도 몰랐다.
        //   발가락·손가락은 선택 본이라 없으면 건너뜀
        static readonly (HumanBodyBones b, float m, int g)[] FloorBones =
        {
            (HumanBodyBones.LeftShoulder, FloorMargin, 0), (HumanBodyBones.RightShoulder, FloorMargin, 0),
            (HumanBodyBones.LeftUpperArm, FloorMargin, 0), (HumanBodyBones.RightUpperArm, FloorMargin, 0),
            (HumanBodyBones.Hips, FloorMargin, 0), (HumanBodyBones.Head, FloorMargin, 0),
            (HumanBodyBones.LeftLowerLeg, KneeMargin, 1), (HumanBodyBones.RightLowerLeg, KneeMargin, 1),
            (HumanBodyBones.LeftFoot, FootMargin, 1), (HumanBodyBones.RightFoot, FootMargin, 1),
            (HumanBodyBones.LeftToes, ToesMargin, 1), (HumanBodyBones.RightToes, ToesMargin, 1),
            (HumanBodyBones.LeftLowerArm, ElbowMargin, 2), (HumanBodyBones.RightLowerArm, ElbowMargin, 2),
            (HumanBodyBones.LeftHand, HandMargin, 2), (HumanBodyBones.RightHand, HandMargin, 2),
            (HumanBodyBones.LeftMiddleProximal, KnuckleMargin, 2), (HumanBodyBones.RightMiddleProximal, KnuckleMargin, 2),
        };
        static readonly string[] FloorGroup = { "몸통", "다리", "팔" }, FloorGroupEn = { "torso", "leg", "arm" };
        const int GTorso = 1, GLegs = 2, GArms = 4, GAll = 7;   // Clear의 무리 비트
        static readonly HumanBodyBones[] PassBones = { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };
        static readonly HumanBodyBones[] ClearBones = PassBones.Concat(new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }).ToArray();
        static readonly HumanBodyBones[] AllBones = FloorBones.Select(f => f.b).Concat(ClearBones).Distinct().ToArray();

        static string BoneName(HumanBodyBones b)
        {
            switch (b)
            {
                case HumanBodyBones.Hips: return "골반";
                case HumanBodyBones.Head: return "머리";
                case HumanBodyBones.LeftLowerLeg: return "무릎 왼";
                case HumanBodyBones.RightLowerLeg: return "무릎 오른";
                case HumanBodyBones.LeftFoot: return "발 왼";
                case HumanBodyBones.RightFoot: return "발 오른";
                case HumanBodyBones.LeftToes: return "발끝 왼";
                case HumanBodyBones.RightToes: return "발끝 오른";
                case HumanBodyBones.LeftShoulder: return "어깨 왼";
                case HumanBodyBones.RightShoulder: return "어깨 오른";
                case HumanBodyBones.LeftUpperArm: return "위팔 왼";
                case HumanBodyBones.RightUpperArm: return "위팔 오른";
                case HumanBodyBones.LeftLowerArm: return "팔꿈치 왼";
                case HumanBodyBones.RightLowerArm: return "팔꿈치 오른";
                case HumanBodyBones.LeftHand: return "손 왼";
                case HumanBodyBones.RightHand: return "손 오른";
                case HumanBodyBones.LeftMiddleProximal: return "손가락 왼";
                case HumanBodyBones.RightMiddleProximal: return "손가락 오른";
                default: return b.ToString();
            }
        }

        // 바닥 여유 = 관절 높이 + dy − 두께(부위마다). groups 무리(비트) 중 가장 작은 값과 그 부위
        static (float d, HumanBodyBones b) Clear(Rig r, Dictionary<HumanBodyBones, Vector3> bones, int groups = GAll, float dy = 0f)
        {
            float best = float.MaxValue; var hb = HumanBodyBones.Hips;
            foreach (var f in FloorBones)
            {
                if (((groups >> f.g) & 1) == 0 || !bones.TryGetValue(f.b, out var p)) continue;
                float d = p.y + dy - f.m * r.hs;
                if (d < best) { best = d; hb = f.b; }
            }
            return (best, hb);
        }

        // 검사용 바닥 여유 무리별 최소 — (여유, 관절 높이, 부위, 시각)
        sealed class FloorStat
        {
            readonly (float d, float y, string what, float t)[] g = new (float, float, string, float)[3];
            public FloorStat() { for (int i = 0; i < 3; i++) g[i] = (float.MaxValue, 0f, "", 0f); }
            public void Add(Rig r, Dictionary<HumanBodyBones, Vector3> bones, float t)
            {
                foreach (var f in FloorBones)
                    if (bones.TryGetValue(f.b, out var p) && p.y - f.m * r.hs < g[f.g].d) g[f.g] = (p.y - f.m * r.hs, p.y, BoneName(f.b), t);
            }
            public string Note => "바닥 여유(관절 높이 − 두께, 몸 + 팔 레이어) " + string.Join(" · ", Enumerable.Range(0, 3).Select(i =>
                g[i].what == "" ? $"{FloorGroup[i]} —" : $"{FloorGroup[i]} {g[i].d:F3}({g[i].what} @{g[i].t:F2}s, 높이 {g[i].y:F3})"));
            public int Warn(Rig r, string tag, string when, StringBuilder log)
            {
                int w = 0;
                for (int i = 0; i < 3; i++)
                {
                    if (g[i].what == "" || g[i].d >= -FloorTol * r.hs) continue;
                    log.AppendLine($"fall: WARN {tag}: {when}the {FloorGroupEn[i]} goes {-g[i].d:F3} into the floor ({g[i].what} at {g[i].t:F2}s, joint height {g[i].y:F3})"); w++;
                }
                return w;
            }
        }

        static Dictionary<HumanBodyBones, Vector3> Sample(Rig r, AnimationClip c, float t)
        {
            c.SampleAnimation(r.root.gameObject, t);
            return Bones(r);
        }

        // 지금 관절 자리(루트 local)
        static Dictionary<HumanBodyBones, Vector3> Bones(Rig r)
        {
            var d = new Dictionary<HumanBodyBones, Vector3>();
            foreach (var hb in AllBones)
            {
                var tr = r.anim.GetBoneTransform(hb);
                if (tr != null) d[hb] = r.root.InverseTransformPoint(tr.position);
            }
            return d;
        }

        // 정지 자세 한 장(근육 m·몸 중심 p·방향 q, 루트 local)을 아바타에 놓는다 — FitY·HipsAt·PlaceHips·Poser가 같이 쓴다.
        //   E3(docs/review-2026-11-28.md 2절, 2026-11-28): 전엔 부를 때마다 'WC_FallFit' 클립(근육 커브 약 95개)을 새로 만들고 지웠다 →
        //   r.poseClip 하나를 두고 커브를 비운 뒤(ClearCurves) MakeClip과 같은 내용(FillClip)으로 다시 채워 샘플. 클립 이름·frameRate·설정·커브는 새로 만든 것과 같다.
        //   ReusePoseClip을 false로 두면 전처럼 매번 새로 만들고 지운다(빌드 덤프가 리팩터 전과 다르면 이것부터 끄고 비교)
        static readonly bool ReusePoseClip = true;   // readonly — const면 분기 한쪽이 '닿지 않는 코드' 경고
        static void PlacePose(Rig r, Dictionary<string, float> m, Vector3 p, Quaternion q)
        {
            var keys = new[] { (0f, m), (1f / 30f, m) };
            if (!ReusePoseClip)
            {
                var c = MakeClip(r, "WC_FallFit", 1f / 30f, t => (p, q), keys, false, null);
                c.SampleAnimation(r.root.gameObject, 0f);
                Object.DestroyImmediate(c);
                return;
            }
            if (r.poseClip == null)
            {
                r.poseClip = new AnimationClip { name = "WC_FallFit", frameRate = 60f };
                r.poseClipFresh = AnimationUtility.GetAnimationClipSettings(r.poseClip);   // 새 클립의 기본 설정 — 다시 쓸 때 채우기 전에 되돌린다
            }
            else
            {   // 새로 만든 클립과 같은 상태에서 채우게: 커브 비움 + 설정을 새 클립 기본으로(FillClip이 끝에 앉기 클립 설정으로 다시 씀)
                r.poseClip.ClearCurves();
                AnimationUtility.SetAnimationClipSettings(r.poseClip, r.poseClipFresh);
            }
            FillClip(r, r.poseClip, 1f / 30f, t => (p, q), keys, false);
            r.poseClip.SampleAnimation(r.root.gameObject, 0f);
        }

        static Dictionary<HumanBodyBones, Vector3> SamplePose(Rig r, Dictionary<string, float> m, Vector3 p, Quaternion q)
        {
            PlacePose(r, m, p, q);
            return Bones(r);
        }

        // 검사용 — 몸 클립에 팔 레이어 클립의 커브를 덮어쓴 클립(인게임에서 팔 레이어 weight 1일 때와 같은 근육). 쓰고 나서 지운다
        static AnimationClip Merged(AnimationClip body, AnimationClip arms)
        {
            var map = new Dictionary<string, (EditorCurveBinding b, AnimationCurve c)>();
            foreach (var src in new[] { body, arms })
            {
                if (src == null) continue;
                foreach (var b in AnimationUtility.GetCurveBindings(src)) map[b.path + "|" + b.type.Name + "|" + b.propertyName] = (b, AnimationUtility.GetEditorCurve(src, b));
            }
            var list = map.Values.ToList();
            var c = new AnimationClip { name = body.name + "+Arms", frameRate = body.frameRate };
            AnimationUtility.SetEditorCurves(c, list.Select(x => x.b).ToArray(), list.Select(x => x.c).ToArray());
            AnimationUtility.SetAnimationClipSettings(c, AnimationUtility.GetAnimationClipSettings(body));
            return c;
        }

        // 근육 m·방향 q로 서 있는 몸의 골반 관절(루트 local)
        static Vector3 HipsAt(Rig r, Dictionary<string, float> m, Vector3 p, Quaternion q)
        {
            var bones = SamplePose(r, m, p, q);   // E3
            return bones.TryGetValue(HumanBodyBones.Hips, out var h) ? h : p;
        }

        // 근육 m·방향 q인 몸의 골반 관절이 target에 오는 몸 중심(루트 local). floorLow면 높이는 target 대신 가장 낮은 부위를 바닥 두께에(9-97 — 팔다리 포함, Clear)
        //   (평행 이동이라 보통 1~2회 — FitLie와 같은 방식)
        static Vector3 PlaceHips(Rig r, Dictionary<string, float> m, Quaternion q, Vector3 target, bool floorLow)
        {
            Vector3 p = new Vector3(target.x, r.t0.y, target.z);
            for (int it = 0; it < 4; it++)
            {
                var bones = SamplePose(r, m, p, q);   // E3
                if (!bones.TryGetValue(HumanBodyBones.Hips, out var h)) break;
                var d = target - h;
                if (floorLow) d.y = -Clear(r, bones).d;
                p += d;
                if (d.magnitude < FitTolerance) break;
            }
            return p;
        }

        // 일어나기 동안의 의자 — deg ≥ 0이면 넘어진 쪽(k) 피벗, 음수면 반대쪽(1-k) 피벗으로 반대쪽에 넘어감
        static (Quaternion R, Vector3 pv) ChairPose(Rig r, int k, float deg) => deg >= 0f ? (r.Tilt(k, deg), r.pivot[k]) : (r.Tilt(1 - k, -deg), r.pivot[1 - k]);

        static Vector3 ChairAt(Rig r, int k, float deg, Vector3 x) { var (R, pv) = ChairPose(r, k, deg); return pv + R * (x - pv); }

        static (float d, string prim) NearestRise(Rig r, int k, float deg, Vector3 x, bool noSeat)
        {
            var (R, pv) = ChairPose(r, k, deg);
            var xr = pv + Quaternion.Inverse(R) * (x - pv);
            float best = float.MaxValue; string name = "";
            foreach (var p in r.risePrims)
            {
                if (noSeat && p.kind == 1 && p.name == "좌석") continue;
                float d = Dist(p, xr); if (d < best) { best = d; name = p.name; }
            }
            return (best, name);
        }

        // 좌석·팔걸이(일어나기 검사에만 — 넘어지기 Check의 부품은 그대로)
        static void AddRisePrims(Rig r, Transform model, Transform wcRoot, System.Func<Vector3, Vector3> RP, System.Func<Vector3, Vector3> RV)
        {
            float X(string bone, float def) { var t = wcRoot.Find(bone); return t != null ? model.InverseTransformPoint(t.position).x : def; }
            r.sideX[0] = X("WC_Side_L", -RailX); r.sideX[1] = X("WC_Side_R", RailX);
            r.footTipZ = 0f;
            foreach (var s in new[] { "L", "R" }) { var ft = wcRoot.Find("WC_FootTip_" + s); if (ft != null) r.footTipZ = Mathf.Max(r.footTipZ, model.InverseTransformPoint(ft.position).z); }
            if (r.footTipZ <= 0f) r.footTipZ = FootTipZDef;
            r.risePrims.AddRange(r.prims);
            float sy = WheelchairFit.SeatCenterY, z0 = WheelchairFit.SeatZ0, z1 = WheelchairFit.SeatZ1;
            var a = RP(new Vector3(r.sideX[0], sy, z0));
            r.risePrims.Add(new Prim { name = "좌석", kind = 1, a = a, u = RP(new Vector3(r.sideX[1], sy, z0)) - a, v = RP(new Vector3(r.sideX[0], sy, z1)) - a });
            float ar = RV(new Vector3(ArmTubeR, 0f, 0f)).magnitude;
            for (int k = 0; k < 2; k++)
            {
                float x = r.sideX[k] + (k == 0 ? -ArmOff : ArmOff);
                var p0 = RP(new Vector3(x, ArmTubeY, ArmZ0));
                r.risePrims.Add(new Prim { name = "팔걸이 " + (k == 0 ? "왼" : "오른"), kind = 2, a = p0, u = RP(new Vector3(x, ArmTubeY, ArmZ1)) - p0, r = ar });
            }
        }

        // 클립: 루트(rootFn — null이면 없음, SampleRate 키 선형) + 근육 열쇠(ClampedAuto — 넘치지 않는 부드러운 곡선). armsOnly = 팔 근육만(팔 레이어)
        //   IK 목표 커브는 넣지 않는다(상태의 발 IK를 끈다). 루트 처리는 앉기 클립과 같게(Bake Into Pose·Original)
        static AnimationClip MakeClip(Rig r, string name, float len, System.Func<float, (Vector3, Quaternion)> rootFn,
            IList<(float t, Dictionary<string, float> m)> keys, bool armsOnly, System.Action<Object> save)
        {
            var clip = new AnimationClip { name = name, frameRate = 60f };
            FillClip(r, clip, len, rootFn, keys, armsOnly);
            save?.Invoke(clip);
            return clip;
        }

        // MakeClip의 커브·설정 채우기(E3 — PlacePose가 비운 클립에 다시 채울 때도 같은 코드)
        static void FillClip(Rig r, AnimationClip clip, float len, System.Func<float, (Vector3, Quaternion)> rootFn,
            IList<(float t, Dictionary<string, float> m)> keys, bool armsOnly)
        {
            var bs = new List<EditorCurveBinding>(); var cs = new List<AnimationCurve>();
            if (rootFn != null)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(len * SampleRate));
                var kt = new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() };
                var kq = new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() };
                Quaternion prev = Quaternion.identity; bool first = true;
                for (int i = 0; i <= n; i++)
                {
                    float t = len * i / n;
                    var (p, q) = rootFn(t);
                    q = q.normalized;
                    if (!first && Quaternion.Dot(q, prev) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);   // 부호가 뒤집혀 보간이 크게 도는 것 방지
                    prev = q; first = false;
                    p /= r.hs;
                    for (int c = 0; c < 3; c++) kt[c].Add(new Keyframe(t, p[c]));
                    for (int c = 0; c < 4; c++) kq[c].Add(new Keyframe(t, q[c]));
                }
                string[] tn = { "RootT.x", "RootT.y", "RootT.z" }, qn = { "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
                for (int c = 0; c < 3; c++) { bs.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), tn[c])); cs.Add(WcAnim.Linear(kt[c])); }
                for (int c = 0; c < 4; c++) { bs.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), qn[c])); cs.Add(WcAnim.Linear(kq[c])); }
            }
            foreach (var mn in keys.SelectMany(x => x.m.Keys).Distinct().ToList())
            {
                if (armsOnly && !IsArm(mn)) continue;
                var ks = keys.Select(x => new Keyframe(Mathf.Min(x.t, len), x.m.TryGetValue(mn, out var val) ? val : 0f)).ToArray();
                AnimationCurve cv;
                if (ks.All(x => Mathf.Abs(x.value - ks[0].value) < 1e-6f)) cv = new AnimationCurve(new Keyframe(0f, ks[0].value), new Keyframe(len, ks[0].value));
                else
                {
                    cv = new AnimationCurve(ks);
                    for (int i = 0; i < cv.length; i++)
                    {
                        AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.ClampedAuto);
                        AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.ClampedAuto);
                    }
                }
                bs.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), mn)); cs.Add(cv);
            }
            AnimationUtility.SetEditorCurves(clip, bs.ToArray(), cs.ToArray());
            var st = r.settings;   // 앉기 클립과 같은 루트 처리
            st.loopTime = false; st.startTime = 0f; st.stopTime = len;
            AnimationUtility.SetAnimationClipSettings(clip, st);
        }

        // WC_Root(부모 기준 local) — 피벗 pL·축 axisL로 a(u)° 돌린 위치·회전
        static AnimationClip ChairClip(string name, string path, float len, System.Func<float, float> angleAt, Vector3 pL, Vector3 axisL, Vector3 p0, Quaternion r0, System.Action<Object> save) =>
            ChairClipP(name, path, len, u => (angleAt(u), pL), axisL, p0, r0, save);

        // 피벗이 시각마다 바뀔 수 있는 판(9-96 되세우기 반동 — 반대쪽으로 넘어가면 반대쪽 바퀴 접지점)
        static AnimationClip ChairClipP(string name, string path, float len, System.Func<float, (float a, Vector3 pL)> at, Vector3 axisL, Vector3 p0, Quaternion r0, System.Action<Object> save)
        {
            var clip = new AnimationClip { name = name, frameRate = 60f };
            int n = len < 0.05f ? 1 : Mathf.Max(1, Mathf.CeilToInt(len * SampleRate));
            var kp = new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() };
            var kr = new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() };
            Quaternion prev = r0;
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n, t = u * len;
                var (a, pL) = at(u);
                var r = Quaternion.AngleAxis(a, axisL);
                Vector3 p = pL + r * (p0 - pL);
                Quaternion q = r * r0;
                if (Quaternion.Dot(q, prev) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                prev = q;
                for (int k = 0; k < 3; k++) kp[k].Add(new Keyframe(t, p[k]));
                for (int k = 0; k < 4; k++) kr[k].Add(new Keyframe(t, q[k]));
            }
            string[] pn = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" }, rn = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int k = 0; k < 3; k++) AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), pn[k]), WcAnim.Linear(kp[k]));
            for (int k = 0; k < 4; k++) AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), rn[k]), WcAnim.Linear(kr[k]));
            save(clip);
            return clip;
        }
    }
}
#endif
