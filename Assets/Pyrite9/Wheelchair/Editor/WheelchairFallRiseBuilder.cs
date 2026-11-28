// Pyrite9 Wheelchair — 넘어지기 뒤 일어나기 클립 굽기(9-100 RiseClips) — WcFall partial
//   2026-11-28 검수 리팩터(docs/review-2026-11-28.md 3절): WheelchairFall.cs의 RiseClips(558줄, 지역 함수 약 25개가 같은 지역 변수를 고침)를
//   RiseBuilder로 옮겼다 — 지역 함수가 고치던 지역 변수 = 필드, 지역 함수 = 메서드, 본문 = Run(옛 본문 차례 그대로). 부르는 순서·변수 갱신 순서는 바꾸지 않았다(A5 — Poser 공유. 2026-11-28 A5 고침 뒤로 Poser 판정은 첫 Begin 한 번이라 순서가 결과를 바꾸진 않는다)
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static partial class WcFall
    {
        static (AnimationClip body, AnimationClip arms, int warns) RiseClips(Rig r, Var v, string sfx, System.Action<Object> save, List<string> bad, StringBuilder log) =>
            new RiseBuilder(r, v, bad).Run(sfx, save, log);

        sealed class RiseBuilder
        {
            readonly Rig r; readonly Var v; readonly List<string> bad;
            int k, b; float hs;                                   // 넘어진 쪽·앞뒤·humanScale
            Vector3 up, near;
            readonly string[] Side = { "Left", "Right" };
            List<(float t, Vector3 p, Quaternion q, Ease e)> rk;  // 루트 열쇠
            List<(float t, Dictionary<string, float> m)> mk;      // 근육 열쇠
            RiseInfo ri;
            Stand st;
            Vector3[] foot; float[] plantT;                       // 디딘 발목 자리·디딘 시각
            Vector3 face, hipC;                                   // 지금 얼굴·골반 수평(걷기가 이어 씀)
            Vector3 gripA, gripB;                                 // 위쪽 팔걸이 관(의자 원래 자세)
            Vector3 fG, fL;                                       // 잡는 얼굴·놓는 얼굴
            Vector3 dH, latH;                                     // 누운 머리 쪽(엎드린 머리 쪽)·그 오른쪽
            HumanBodyBones[] footB, handB, kneeB, toesB, thighB;
            bool hasToes;
            float bodyLen, ankYP;                                 // 어깨 ↔ 발목 곧은 몸 길이·발끝 세운 발목 높이
            Vector3 ankleP;                                       // 엎드린 발목(수평) — 팝업 자리 옮김(4판)이 고친다
            float toeDy0;                                         // 선 자세 발가락 뿌리 높이 − 발목 높이
            List<string> crouchWarn;
            Crouch cr0;                                           // 가장 낮은 웅크림(충격)
            Vector3 footMid;
            float yStand;
            List<Contact> cts;                                    // = ri.contacts
            List<(string name, float t, Dictionary<string, float> m, Quaternion q, Vector3 h, Vector3 p)> ph;
            List<string> keyNotes;
            float dyLim;                                          // 열쇠 골반 높이 찾기 최대(hs)
            List<string> crNotes;
            float liftBack; int liftRetry;

            public RiseBuilder(Rig r, Var v, List<string> bad) { this.r = r; this.v = v; this.bad = bad; }

            Vector3 M(float x, float y, float z) => r.m2r.MultiplyPoint3x4(new Vector3(x, y, z));

            float Sgn(int i) => i == 1 ? 1f : -1f;

            Vector3 RightOf(Vector3 dir) => Vector3.Cross(Vector3.up, Flat(dir).normalized);

            Dictionary<string, float> S(D[] d) => Pose(st.m, d, k, bad);   // 선 자세 기준

            void Key(float t, Dictionary<string, float> m, Vector3 p, Quaternion q, Ease e) { rk.Add((t, p, q, e)); mk.Add((t, m)); }

            void Hold(float t) { var a = rk[rk.Count - 1]; Key(t, new Dictionary<string, float>(mk[mk.Count - 1].m), a.p, a.q, Ease.Lin); }

            // 선 자세 열쇠: 근육 = 선 자세 + ds, 골반 수평 hc·높이 hy(음수면 걷는 높이), 얼굴·숙임, 발 = 디딘 자리(sw ≥ 0이면 그 발은 swAt), 손 목표
            void StandKey(float t, D[] ds, Vector3 hc, float hy, Vector3 fdir, float pitch, int sw, Vector3 swAt, IList<Goal> hands, float armSwing, string what, Ease e = Ease.S)
            {
                var m = S(ds);
                if (armSwing != 0f) { AddDeg(m, "Left Arm Front-Back", armSwing); AddDeg(m, "Right Arm Front-Back", -armSwing); }
                var goals = new List<Goal>();
                for (int i = 0; i < 2; i++) goals.Add(new Goal(Side[i], false, i == sw ? swAt : foot[i]));
                if (hands != null) goals.AddRange(hands);
                float y = hy >= 0f ? hy : WalkHipY(st, hc, sw == 0 ? swAt : foot[0], sw == 1 ? swAt : foot[1], hs);
                var q = Upright(fdir, pitch);
                Key(t, m, Reach(r, m, q, Flat(hc) + up * y, goals, ri, what, false, true, true), q, e);   // 발목(Foot Up-Down)도 — 9-100 3판, 아래 PathRescue 주석
                if (ri.lastMax > 0.5f * ReachWarn * hs) ri.standMiss.Add($"{what} {t:F2} {ri.lastWhat} {ri.lastMax:F3}");   // 4판 — 열쇠별 어긋남(로그)
            }

            // 걷기 — 길 pts(골반 수평)를 n걸음(1 ~ maxSteps) + 두 발 모음 1번. 걸음마다 열쇠 2개(띄운 발 가운데 · 내디딤). 끝 얼굴 faceEnd
            //   gather ≥ 0(9-100 2판): 모음은 gather초, 걸음 = 나머지 / n — stepMax를 넘는 만큼은 걷기 전에 그대로 서 있음(숨 고름). gather < 0이면 모두 같은 시간(돌아서기)
            string Walk(float t0, float t1, List<Vector3> pts, Vector3 faceEnd, int maxSteps, string what, float gather = -1f, float stepMax = 99f)
            {
                float L = PathLen(pts);
                int n = Mathf.Clamp(Mathf.CeilToInt(L / (StepLen * hs) - 1e-3f), 1, maxSteps);
                int moves = n + 1; float T = (t1 - t0) / moves, Tg = T, wait = 0f;
                if (gather >= 0f)
                {
                    Tg = Mathf.Min(gather, T); T = (t1 - t0 - Tg) / n;
                    if (T > stepMax) { wait = (T - stepMax) * n; T = stepMax; }
                }
                if (wait > 1e-3f) Hold(t0 + wait);
                float tNext = t0 + wait;
                Vector3 first = n == 1 ? faceEnd : PathAt(pts, 0f).dir;
                float turn = Vector3.SignedAngle(Flat(face), Flat(first), Vector3.up);   // + = 오른쪽으로 돎
                int sw = Mathf.Abs(turn) > 10f ? (turn > 0f ? 1 : 0) : (Vector3.Dot(Flat(pts[pts.Count - 1] - pts[0]), RightOf(face)) >= 0f ? 1 : 0);   // 도는 쪽 발 먼저
                int sw0 = sw;
                float longest = 0f;
                for (int i = 1; i <= moves; i++)
                {
                    var (c, dir) = PathAt(pts, L * Mathf.Min(i, n) / n);
                    Vector3 fEnd = i >= n ? faceEnd : dir;
                    Vector3 to = Flat(c) + RightOf(fEnd) * Sgn(sw) * st.footHalf + up * st.ankleY;
                    float ta = tNext, tb = ta + (i <= n ? T : Tg); tNext = tb;
                    ri.AddFoot(sw, plantT[sw], ta, foot[sw]);
                    Vector3 from = foot[sw];
                    longest = Mathf.Max(longest, Flat(to - from).magnitude);
                    Vector3 hEnd = Flat((foot[1 - sw] + to) * 0.5f);
                    float swing = i <= n ? (sw == 1 ? -ArmSwing : ArmSwing) : 0f;   // 오른발이 나가면 왼팔이 앞(− = 앞)
                    StandKey((ta + tb) * 0.5f, PNone, Vector3.Lerp(hipC, hEnd, 0.5f), -1f, FaceLerp(face, fEnd, 0.5f), 0f, sw, (from + to) * 0.5f + up * StepLift * hs, null, swing * 0.7f, $"{what} {i}", Ease.Lin);   // 걷는 동안 골반은 멈추지 않게(선형)
                    foot[sw] = to; plantT[sw] = tb;
                    StandKey(tb, PNone, hEnd, -1f, fEnd, 0f, -1, Vector3.zero, null, swing, $"{what} {i}", i == moves ? Ease.Out : Ease.Lin);   // 모음에서 멈춤
                    hipC = hEnd; face = fEnd; sw = 1 - sw;
                }
                return $"{what} {n}걸음 + 모음(첫 발 {(sw0 == 0 ? "왼" : "오른")}, 가장 긴 보폭 {longest:F2} hs, 길 {L:F2} hs, {t1 - t0:F2}초 = " +
                    (wait > 1e-3f ? $"서 있음 {wait:F2} + " : "") + $"걸음 {T:F2}초 × {n} + 모음 {Tg:F2}초)";
            }

            Vector3 GripMid(float deg) => (ChairAt(r, k, deg, gripA) + ChairAt(r, k, deg, gripB)) * 0.5f;

            // 잡는 골반 자리·숙임(9-99 2차) — 그 시각 두 손 가운데에서 얼굴 반대로 (몸통 × sin 숙임 + 어깨 ↔ 손잡이 수평)
            (Vector3 hc, float pitch) GripHips(float t, Vector3 fdir, float crouch)
            {
                var mid = GripMid(RiseDeg(b, t));
                float hy = st.hipY - crouch;
                float c = Mathf.Clamp((mid.y + GripDrop * st.arm - hy) / Mathf.Max(1e-4f, st.torso), Mathf.Cos(GripPitchMax * Mathf.Deg2Rad), Mathf.Cos(GripPitchMin * Mathf.Deg2Rad));
                float gap = hy + st.torso * c - mid.y, a = GripArm * st.arm;
                float hd = Mathf.Sqrt(Mathf.Max(0f, a * a - gap * gap));
                return (Flat(mid) - Flat(fdir).normalized * (st.torso * Mathf.Sqrt(1f - c * c) + hd), Mathf.Acos(c) * Mathf.Rad2Deg);
            }

            Vector3 ArmPt(int i) => M(r.sideX[i] + Sgn(i) * ArmOff, ArmTubeY + ArmTubeR, ArmZ1 - 0.04f) + up * HandMargin * hs;   // 팔걸이 윗면 앞끝(손목)

            float FeetClear(Vector3 a)
            {
                float d = float.MaxValue;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 x = Flat(a) + latH * Sgn(i) * st.footHalf;
                    d = Mathf.Min(d, NearestRise(r, k, AngleDeg, x + up * ankYP, false).d);
                    d = Mathf.Min(d, NearestRise(r, k, AngleDeg, x - dH * (0.5f * st.toe) + up * Mathf.Max(ToesMargin * hs, 0.02f * hs), false).d);
                }
                return d;
            }

            Vector3 BodyHip(float dx, float dy) => Flat(ankleP) + dH * (dx * st.leff / bodyLen) + up * (ankYP + dy * st.leff / bodyLen);

            void LeanM(Dictionary<string, float> m, float deg)   // 등뼈 숙임 deg°(Spine·Chest·UpperChest에 나눔, 고개는 들어 앞을 봄)
            {
                foreach (var (part, wgt) in new[] { ("Spine Front-Back", -0.45f), ("Chest Front-Back", -0.35f), ("UpperChest Front-Back", -0.20f), ("Neck Nod Down-Up", 0.30f) })
                    if (MuscleIndex.TryGetValue(part, out int mi)) { m.TryGetValue(part, out float v0); m[part] = Mathf.Clamp(FromDeg(mi, ToDeg(mi, v0) + wgt * deg), -1f, 1f); }
            }

            float AngFwd(Vector3 d, bool fromDown) => Mathf.Atan2(Vector3.Dot(d, dH), fromDown ? -d.y : d.y) * Mathf.Rad2Deg;   // 세로(아래 또는 위)에서 dH 쪽으로(°)

            //   각은 본 Transform에서 잰다(TryBone — Poser가 돌려주는 bs엔 UpperLeg가 없다, 4판). 부르기 바로 앞에 Poser가 자세를 놓는다
            float? ThighA(int i, Dictionary<HumanBodyBones, Vector3> bs) => TryBone(r, thighB[i], out var h) && TryBone(r, kneeB[i], out var kx) ? AngFwd(kx - h, true) : (float?)null;
            float? ShinA(int i, Dictionary<HumanBodyBones, Vector3> bs) => TryBone(r, footB[i], out var a) && TryBone(r, kneeB[i], out var kx) ? AngFwd(kx - a, false) : (float?)null;
            float? SoleY(int i, Dictionary<HumanBodyBones, Vector3> bs) => TryBone(r, toesB[i], out var tx) && TryBone(r, footB[i], out var fx) ? tx.y - fx.y - toeDy0 : (float?)null;

            float Both(Dictionary<HumanBodyBones, Vector3> bs, System.Func<int, Dictionary<HumanBodyBones, Vector3>, float?> f)
            {
                float a = 0f; int c = 0;
                for (int i = 0; i < 2; i++) { var x = f(i, bs); if (x.HasValue) { a += x.Value; c++; } }
                return c > 0 ? a / c : 0f;
            }

            Crouch CrouchAt(float s, float lf, D[] ds)
            {
                var cr = new Crouch { s = s, lf = lf, q = Upright(dH, CrouchPelvis * lf), m = S(ds) };
                LeanM(cr.m, CrouchSpine * lf);
                r.poser.Begin(cr.m, up * st.hipY, cr.q);   // 골반은 여기 고정 — 아래 Eval은 골반 기준 자리만 씀
                void Fit(string part, System.Func<int, Dictionary<HumanBodyBones, Vector3>, float?> f, float target, float scale)   // 두 다리 같은 값으로, 잰 값이 target에 가장 가까운 근육(전 범위 0.05 → 0.01)
                {
                    string nl = "Left " + part, nr = "Right " + part;
                    if (!MuscleIndex.ContainsKey(nl) || !MuscleIndex.ContainsKey(nr)) return;
                    float E(float v) { cr.m[nl] = v; cr.m[nr] = v; return Mathf.Abs(Both(r.poser.Eval(cr.m), f) - target) / scale; }
                    cr.m.TryGetValue(nl, out float best);
                    float bestE = E(best);
                    for (float v = -1f; v <= 1f + 1e-4f; v += 0.05f) { float e = E(v); if (e < bestE) { bestE = e; best = v; } }
                    float c0 = best;
                    for (float v = c0 - 0.04f; v <= c0 + 0.04f + 1e-4f; v += 0.01f) { float vv = Mathf.Clamp(v, -1f, 1f), e = E(vv); if (e < bestE) { bestE = e; best = vv; } }
                    cr.m[nl] = best; cr.m[nr] = best;
                }
                Fit("Upper Leg Front-Back", ThighA, (CrouchHipFlex - CrouchPelvis) * (1f - s), 1f);
                Fit("Lower Leg Stretch", ShinA, CrouchShin * (1f - s), 1f);
                if (hasToes) Fit("Foot Up-Down", SoleY, 0f, hs);
                var bs = r.poser.Eval(cr.m);
                Vector3 hp = bs[HumanBodyBones.Hips], am = Vector3.zero;
                cr.ank = new Vector3[2]; cr.knee = new Vector3[2];
                for (int i = 0; i < 2; i++)
                {
                    cr.ank[i] = bs.TryGetValue(footB[i], out var a) ? a - hp : Vector3.zero;
                    cr.knee[i] = bs.TryGetValue(kneeB[i], out var kx) ? kx - hp : cr.ank[i];
                    am += cr.ank[i] * 0.5f;
                }
                cr.off = -Flat(am); cr.hy = st.ankleY - am.y;
                cr.toeF = 0f;
                for (int i = 0; i < 2; i++)
                    cr.toeF = Mathf.Max(cr.toeF, hasToes && bs.TryGetValue(toesB[i], out var tx) ? Vector3.Dot(tx - hp - am, dH) : Vector3.Dot(cr.ank[i] - am, dH) + 0.08f * hs);
                cr.thigh = Both(bs, ThighA); cr.shin = Both(bs, ShinA); cr.kneeDeg = KneeIn(r);   // 마지막 Eval이 놓은 자세
                cr.lean = TryBone(r, HumanBodyBones.Hips, out var hx) && (TryBone(r, HumanBodyBones.Neck, out var nk) || TryBone(r, HumanBodyBones.Head, out nk)) ? AngFwd(nk - hx, false) : float.NaN;
                float thT = (CrouchHipFlex - CrouchPelvis) * (1f - s), shT = CrouchShin * (1f - s);
                if (Mathf.Abs(cr.thigh - thT) > CrouchTol || Mathf.Abs(cr.shin - shT) > CrouchTol)
                    crouchWarn.Add($"crouch leg angles missed at s {s:F2}: thigh {cr.thigh:F0}° (target {thT:F0}°), shin {cr.shin:F0}° (target {shT:F0}°), muscles " +
                        string.Join("/", new[] { "Upper Leg Front-Back", "Lower Leg Stretch", "Foot Up-Down" }.Select(x => cr.m.TryGetValue("Left " + x, out var mv) ? mv.ToString("F2") : "-")));
                return cr;
            }

            List<Goal> Touch(float t)
            {
                var g = new List<Goal>();
                foreach (var c in cts)
                    if (t >= c.t0 - 1e-4f && t <= c.t1 + 1e-4f && !g.Any(x => x.side == Side[c.side] && x.arm == c.arm)) g.Add(new Goal(Side[c.side], c.arm, c.at, c.tip));
                return g;
            }

            float TorsoPen()
            {
                if (ri.last == null) return 0f;
                float d = Clear(r, ri.last, GTorso).d;
                return d < 0f ? Pen * (d / hs) * (d / hs) : 0f;
            }

            void Phase(string name, float t, Dictionary<string, float> m0, Quaternion q0, Vector3 h0, params Goal[] extra)
            {
                var g = Touch(t); g.AddRange(extra);
                float Try(float dy, bool quick, bool track, out Dictionary<string, float> mm, out Vector3 pp, out Vector3 hh)
                {
                    mm = new Dictionary<string, float>(m0);
                    hh = h0 + up * dy;
                    pp = Reach(r, mm, q0, hh, g, ri, name, false, track, true, quick, track);
                    float u = dy / (0.1f * hs);
                    return ri.lastSum + TorsoPen() + BodyReg * u * u;
                }
                float best = 0f;
                int quiet0 = ri.rescuedQuiet;   // 찾는 동안의 바로잡음은 세지 않음
                Try(0f, false, false, out _, out _, out _);
                if (g.Count > 0 && (ri.lastMax > BodyTry * ReachWarn * hs || TorsoPen() > 0f))
                {   // 골반 높이만(몸 방향은 열쇠마다 정한 값 그대로)
                    float bc = Try(0f, true, false, out _, out _, out _), step = BodyDyStep * hs;
                    for (int pass = 0; pass < 3; pass++)
                    {
                        if (pass == 2) step *= 0.5f;
                        foreach (float sg in new[] { 1f, -1f })
                        {
                            float x = best + sg * step;
                            if (Mathf.Abs(x) > dyLim * hs + 1e-5f) continue;
                            float c = Try(x, true, false, out _, out _, out _);
                            if (c < bc) { bc = c; best = x; }
                        }
                    }
                }
                ri.rescuedQuiet = quiet0;
                Try(best, false, true, out var m1, out var p1, out var h1);
                string body = best != 0f ? $" 골반 {best:+0.000;-0.000}" : "";
                keyNotes.Add($"{name} {t:F2}" + (g.Count > 0 ? $"({ri.lastMax:F3} {ri.lastWhat}{body})" : ""));
                ph.Add((name, t, new Dictionary<string, float>(m1), q0, h1, p1));
            }

            Crouch CrouchLean(float s, D[] ds)
            {
                var c = CrouchAt(s, 1f, ds);
                float lf = Mathf.Clamp01((yStand - c.hy) / Mathf.Max(1e-4f, yStand - cr0.hy));
                return lf > 0.999f ? c : CrouchAt(s, lf, ds);
            }

            void CrouchPhase(string name, float t, Crouch c, int hand)   // hand 0 = 정강이 앞 · 1 = 무릎 위 · 2 = 늘어뜨림(목표 없음)
            {
                Vector3 hk = footMid + c.off + up * c.hy;
                float hm = 0f;
                if (hand < 2)
                {
                    var hg = new List<Goal>();
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 kx = hk + c.knee[i], ax = hk + c.ank[i];
                        hg.Add(new Goal(Side[i], true, hand == 0 ? (kx + ax) * 0.5f + dH * ShinFront * hs : kx + up * (KneeMargin + HandMargin) * hs));
                    }
                    int quiet = ri.rescuedQuiet;
                    Reach(r, c.m, c.q, hk, hg, ri, name + " 손", false, false, false, false, false);
                    ri.rescuedQuiet = quiet;
                    hm = ri.lastMax;
                }
                Phase(name, t, c.m, c.q, hk);
                crNotes.Add($"{name} {t:F2} 골반 {hk.y:F3}({hk.y / Mathf.Max(1e-4f, st.hipY):P0})·몸통 숙임 {c.lean:F0}°(몫 {c.lf:F2})·허벅지 {c.thigh:F0}°/{(CrouchHipFlex - CrouchPelvis) * (1f - c.s):F0}°·정강이 {c.shin:F0}°/{CrouchShin * (1f - c.s):F0}°·무릎 사이각 {c.kneeDeg:F0}°" + (hand < 2 ? $"·손 {(hand == 0 ? "정강이 앞" : "무릎 위")} {hm:F3}" : "·팔 늘어뜨림"));
            }

            List<Goal> Grips(float t, Vector3 fdir)
            {
                float d = RiseDeg(b, t);
                Vector3 ga = ChairAt(r, k, d, gripA), gb = ChairAt(r, k, d, gripB);
                bool aRight = Vector3.Dot(ga - gb, RightOf(fdir)) > 0f;
                return new List<Goal> { new Goal("Right", true, aRight ? ga : gb), new Goal("Left", true, aRight ? gb : ga) };
            }

            void LiftKey(float t, float u, int sw, Vector3 swAt, string what, bool rec)
            {
                Vector3 fdir = FaceLerp(fG, fL, u);
                float crouch = Mathf.Lerp(GrabCrouch, LiftCrouch, Mathf.Sqrt(u)) * hs;   // 의자가 일어나는 동안 무릎을 빨리 폄(3차 고침)
                var g = GripHips(t, fdir, crouch);   // 골반이 그 시각 손잡이를 따라감(9-99 2차)
                var hands = Grips(t, fdir);
                float deg = RiseDeg(b, t), need = (PassWarn + LiftKneeClear) * hs, back = 0f;
                for (int tries = 0; ; tries++)
                {   // 9-99 3차 고침: 무릎·발 ↔ 일어서는 의자(발판)가 가까우면 한 번만 띄운 발(걸음 중) 또는 골반을 얼굴 반대로 물려 다시 풂(디딘 발·손잡이 그대로)
                    Vector3 bk = -Flat(fdir).normalized * back;
                    StandKey(t, Mix(PGrab, PLift, u), g.hc + (sw >= 0 ? bk * 0.5f : bk), st.hipY - crouch, fdir, g.pitch, sw, swAt + bk, hands, 0f, what);
                    float d = float.MaxValue;
                    foreach (var hb in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                        if (ri.last != null && ri.last.TryGetValue(hb, out var x)) d = Mathf.Min(d, NearestRise(r, k, deg, x, false).d);
                    if (d >= need || tries >= 1) break;
                    rk.RemoveAt(rk.Count - 1); mk.RemoveAt(mk.Count - 1);
                    back = Mathf.Min(LiftBackMax * hs, need - d + 0.01f * hs); liftRetry++;
                }
                liftBack = Mathf.Max(liftBack, back);
                if (rec) ri.hands.Add((what, t, hands));
            }

            public (AnimationClip body, AnimationClip arms, int warns) Run(string sfx, System.Action<Object> save, StringBuilder log)
            {
                k = v.k; b = v.b; hs = r.hs;
                float cs = r.m2r.MultiplyVector(Vector3.forward).magnitude;   // 모델 m → 루트 길이
                up = Vector3.up; near = r.Near(k);
                int farI = 1 - k;            // 팔다리 번호 0 = 왼 · 1 = 오른(넘어진 쪽 = k)
                rk = new List<(float t, Vector3 p, Quaternion q, Ease e)>();
                mk = new List<(float t, Dictionary<string, float> m)>();
                ri = new RiseInfo();
                var rescued = new List<string>();
                st = MeasureStand(r, ri);
                foot = new Vector3[2]; plantT = new float[2];   // 디딘 발목 자리·디딘 시각
                face = r.fwd; hipC = Vector3.zero;              // 지금 얼굴·골반 수평(걷기가 이어 씀)

                // ---- 자리(루트 local)
                Vector3 hLie = HipsAt(r, v.lie, v.pLie, v.qLie), pLieH = Flat(hLie);
                float gx = r.sideX[farI] + Sgn(farI) * ArmOff;
                gripA = M(gx, ArmTubeY, ArmZ1 - GripA); gripB = M(gx, ArmTubeY, ArmZ1 - GripB);   // 위쪽 팔걸이 관(의자 원래 자세)
                fG = Flat(-(near * GrabOut + r.fwd * GrabFwd)).normalized;                 // 잡는 얼굴
                Vector3 cG = GripHips(RGrabT, fG, GrabCrouch * hs).hc + fG * GrabBack * hs;        // 잡는 자리(두 발 가운데)
                fL = fG;
                for (int it = 0; it < 3; it++) fL = Flat(GripMid(ReleaseDeg) - GripHips(RLetGoT, fL, LiftCrouch * hs).hc).normalized;
                Vector3 cL = GripHips(RLetGoT, fL, LiftCrouch * hs).hc + fL * LiftBack * hs;       // 놓는 자리(두 발 가운데 — 들며 한 걸음 따라감)
                Vector3 cT = Flat(M(0f, 0f, r.footTipZ + TurnToeGap)) + r.fwd * HeelAnkle * hs;  // 돌아선 자리(좌석 앞에 등지고)
                Vector3 hipPre = r.hipSeat + r.fwd * PreSitFwd * cs + up * PreSitUp * hs;         // 앉기 직전 골반

                // ---- 일어서기(9-100 팝업 점프 — 관리자 '넘어진 상태에서 차라리 점프로 한번에 일어나서'): 옆 누움 → 엎드림(팔굽혀펴기 아래 — 두 손 어깨 아래, 팔꿈치 굽힘, 발끝 세움)
                //   → 엎드려뻗침(팔꿈치 거의 폄, 몸 곧게) → 뜀(발끝으로 밀며 골반이 오름) → 공중(두 손은 바닥 그대로, 두 발이 떠 무릎을 당김) → 두 손 뗌(착지 HandLift초 전)
                //   → 착지(앞으로 숙인 웅크림, 두 발이 손 뒤, 손은 정강이 앞) → 충격(골반 가장 낮음, 손 무릎 위) → 일어남(숙임은 골반 높이 비율만큼 같이 펴짐) → 섬
                //   → 숨 고름(어깨 오르내림, 걸어갈 쪽으로 조금 돌아봄) → 걷기.
                //   닿은 점 = 두 손(엎드림 ~ 손 뗌) + 발끝(엎드림 ~ 뜀) → 두 발(착지 ~ 걷기). 몸무게 받는 점(루트 고정) = 두 손 가운데(엎드림 ~ 손 뗌) → 두 발 가운데(착지 ~ 걷기).
                //   자리는 손에서 정한다(9-100 2판): 손 = 뻗침 어깨 바로 아래, 발끝 = 같은 곧은 몸의 끝(뜀까지 고정), 엎드림 = 발끝 둘레로 낮게 돈 곧은 몸, 착지 발 = 발끝이 손 뒤.
                //   열쇠마다 닿은 점을 목표점 풀이, 사이는 GetUpStep초마다 local 풀이(9-99 3차와 같은 틀). 웅크림 ~ 일어남 다리는 FK 각 찾기(3판 — CrouchAt)
                dH = Flat(v.qLie * Vector3.up);
                dH = dH.sqrMagnitude > 1e-8f ? dH.normalized : Flat(r.fwd).normalized;   // 누운 머리 쪽 = 엎드린 머리 쪽 = 웅크려 보는 쪽(옆 누움 → 엎드림은 가슴 쪽으로 도는 게 덜 돎 — Slerp가 그쪽)
                latH = RightOf(dH); Vector3 chestH = Flat(v.qLie * Vector3.forward);
                footB = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                handB = new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
                kneeB = new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };
                toesB = new[] { HumanBodyBones.LeftToes, HumanBodyBones.RightToes };
                hasToes = st.toe > 1e-3f;
                bodyLen = st.torso + st.leff; float handY = HandMargin * hs, handOut = st.shoulderHalf + HandWide * hs;
                // 엎드림·뻗침(9-100 2판) — 발끝(고정)을 축으로 곧은 몸(어깨 ↔ 발목 = 몸통 + 다리)이 돌아 올라감. 뻗침 어깨 = 손 바로 위(어깨 ↔ 손 = 편 팔 × PlankArm),
                //   엎드림(팔굽혀펴기 아래) 어깨 = 같은 발끝에서 낮게(어깨 ↔ 손 = 편 팔 × ProneArm, 팔꿈치 굽힘 — 어깨가 손보다 조금 머리 쪽). 엎드림 골반 = 누운 골반에서 가슴 쪽 RollShift
                float wide = HandWide * hs;
                ankYP = hasToes ? ToesMargin * hs + st.toe : Mathf.Max(st.ankleY, 0.08f * hs);   // 발끝 세운 발목 높이
                float shYP = Mathf.Sqrt(Mathf.Max(0f, PlankArm * PlankArm * st.armFull * st.armFull - wide * wide)) + handY;
                float dyP = Mathf.Max(0.02f * hs, shYP - ankYP), dxP = Mathf.Sqrt(Mathf.Max(0f, bodyLen * bodyLen - dyP * dyP));
                float shYB = handY + ProneArm * st.armFull, dyB = dyP, dxB = dxP, proneBack = 0f;
                for (int it = 0; it < 6; it++)
                {
                    dyB = Mathf.Max(0.02f * hs, shYB - ankYP); dxB = Mathf.Sqrt(Mathf.Max(0f, bodyLen * bodyLen - dyB * dyB));
                    proneBack = dxB - dxP;   // 엎드림 어깨가 손보다 머리 쪽으로
                    shYB = handY + Mathf.Sqrt(Mathf.Max(1e-4f * hs * hs, ProneArm * ProneArm * st.armFull * st.armFull - wide * wide - proneBack * proneBack));
                }
                Vector3 chestN = chestH.sqrMagnitude > 1e-8f ? chestH.normalized : Vector3.zero;
                ankleP = pLieH + chestN * RollShift * hs - dH * (dxB * st.leff / bodyLen);   // 엎드린 발목(수평) — 발끝은 그 밑
                // 4판 — 엎드림 ~ 뻗침 두 발(발목 높이·발끝 높이) ↔ 넘어진 의자가 PassWarn + PopClear보다 가까우면 팝업 자리 전체(발목 → 손·골반·착지)를 의자에서 먼 쪽으로 옮김
                float popClear0 = FeetClear(ankleP), popShift = 0f;
                if (popClear0 < (PassWarn + PopClear) * hs)
                {
                    float e = 0.01f * hs;
                    Vector3 gC = new Vector3(FeetClear(ankleP + Vector3.right * e) - FeetClear(ankleP - Vector3.right * e), 0f, FeetClear(ankleP + Vector3.forward * e) - FeetClear(ankleP - Vector3.forward * e));
                    if (gC.sqrMagnitude > 1e-12f)
                    {
                        gC.Normalize();
                        for (int it = 0; it < 20 && FeetClear(ankleP) < (PassWarn + PopClear) * hs && popShift < PopShiftMax * hs - 1e-5f; it++)
                        {
                            float stp = Mathf.Min(0.01f * hs, PopShiftMax * hs - popShift);
                            ankleP += gC * stp; popShift += stp;
                        }
                    }
                }
                float popClear1 = FeetClear(ankleP);
                Vector3 handMid = Flat(ankleP) + dH * dxP;   // 두 손 가운데 = 뻗침 어깨 바로 아래
                var handAt = new Vector3[2];
                for (int i = 0; i < 2; i++) handAt[i] = handMid + latH * Sgn(i) * handOut + up * handY;
                float plankDeg = Mathf.Atan2(dyP, dxP) * Mathf.Rad2Deg, pPlank = 90f - plankDeg;
                float proneDeg = Mathf.Atan2(dyB, dxB) * Mathf.Rad2Deg, pProne = 90f - proneDeg;
                Vector3 hipP = BodyHip(dxP, dyP), hipB = BodyHip(dxB, dyB);
                var qProne = Upright(dH, pProne);
                var mProne = S(PProne);
                var toeAt = new Vector3[2];
                for (int i = 0; i < 2; i++)   // 발가락 뿌리(바닥) — 발가락 뼈가 없으면 발목을 발 세운 높이에
                    toeAt[i] = ankleP - dH * (0.5f * st.toe * dyP / bodyLen) + latH * Sgn(i) * st.footHalf + up * (hasToes ? ToesMargin * hs : ankYP);
                // 웅크림(9-100 3판, 까닭은 상수 CrouchShin 위) — 다리 각을 FK로 재며 근육을 찾아 골반 ↔ 두 발목을 기하에서 바로 얻는다(목표점 풀이가 아니라 어긋남 없음).
                //   s = 0 웅크림 … 1 섬: 허벅지(골반 → 무릎)는 세로 아래에서 앞으로 (CrouchHipFlex − CrouchPelvis)·(1 − s)°, 정강이(발목 → 무릎)는 세로에서 앞으로 CrouchShin·(1 − s)°,
                //   발바닥은 선 자세처럼 수평(발가락 뿌리 − 발목 높이). 몸통 숙임(골반 CrouchPelvis + 등뼈 CrouchSpine)은 lf배 — lf = 섬 높이까지 남은 골반 높이 몫(CrouchLean)
                toeDy0 = 0f;   // 선 자세 발가락 뿌리 높이 − 발목 높이
                if (hasToes)
                {
                    var b0 = r.poser.Begin(S(PNone), up * st.hipY, Upright(dH, 0f));
                    float a = 0f; int c = 0;
                    for (int i = 0; i < 2; i++) if (b0.TryGetValue(toesB[i], out var tx) && b0.TryGetValue(footB[i], out var fx)) { a += tx.y - fx.y; c++; }
                    if (c > 0) toeDy0 = a / c;
                }
                thighB = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg };
                crouchWarn = new List<string>();
                cr0 = CrouchAt(ImpactS, 1f, PCrouch);   // 가장 낮은 웅크림(충격) — 두 발 자리를 여기서 정함
                footMid = Flat(handMid) - dH * (LandToeGap * hs + cr0.toeF);   // 발끝 = 손보다 LandToeGap 뒤(팝업으로 두 발이 손 쪽으로 옴)
                var landAt = new Vector3[2];
                for (int i = 0; i < 2; i++) landAt[i] = footMid + Flat(cr0.ank[i]) + cr0.off + up * st.ankleY;
                // 공중 꼭대기 — 어깨는 손 위 조금 머리 쪽(팔 거의 폄), 골반이 어깨보다 AirHipUp 위, 두 발목은 발끝 자리 → 착지 자리 AirFootU에서 JumpFoot 듦
                float shYA = Mathf.Sqrt(Mathf.Max(0f, AirArm * AirArm * st.armFull * st.armFull - wide * wide)) + handY;
                float upA = Mathf.Min(AirHipUp * hs, 0.8f * st.torso);
                float pAir = 90f + Mathf.Asin(upA / Mathf.Max(1e-4f, st.torso)) * Mathf.Rad2Deg;
                Vector3 hipA = handMid + dH * (AirFwd * hs - Mathf.Sqrt(Mathf.Max(0f, st.torso * st.torso - upA * upA))) + up * (shYA + upA);
                var airFoot = new Vector3[2];
                for (int i = 0; i < 2; i++) airFoot[i] = Vector3.Lerp(Flat(ankleP) + latH * Sgn(i) * st.footHalf, Flat(landAt[i]), AirFootU) + up * (st.ankleY + JumpFoot * hs);
                // 섬·숨 고름 — 두 발은 착지 자리 그대로, 숨 고르며 걸어갈 쪽으로 BreathTurn까지 돌아봄
                Vector3 cS = footMid;
                yStand = WalkHipY(st, cS, landAt[0], landAt[1], hs);
                var plan0 = PlanWalk(r, k, cS, cG);
                Vector3 seg0 = Flat(plan0.pts[1] - plan0.pts[0]);
                float breathTurn = seg0.sqrMagnitude > 1e-8f ? Mathf.Clamp(Vector3.SignedAngle(dH, seg0, Vector3.up), -BreathTurn, BreathTurn) : 0f;
                Vector3 fB = Quaternion.AngleAxis(breathTurn, Vector3.up) * dH;
                float spotClear = float.MaxValue;
                foreach (var x in handAt.Concat(toeAt).Concat(landAt).Concat(airFoot).Concat(new[] { hipA, footMid + cr0.off + up * cr0.hy, cS + up * yStand }))
                    spotClear = Mathf.Min(spotClear, NearestRise(r, k, AngleDeg, x, false).d);

                cts = ri.contacts;
                float handEnd = RLand - HandLift;   // 두 손이 바닥에서 떨어지는 시각(9-100 3판 — 착지에선 이미 뗌)
                for (int i = 0; i < 2; i++)
                {
                    cts.Add(new Contact(i, true, handB[i], RProne, handEnd, handAt[i]));
                    cts.Add(new Contact(i, false, hasToes ? toesB[i] : footB[i], RProne, RTakeoff, toeAt[i]));
                    cts.Add(new Contact(i, false, footB[i], RLand, RWalkT, landAt[i]));
                }
                // 몸무게 받는 닿은 점 — 루트 수평 고정(AnchorRoot): 엎드림 ~ 손 뗌 = 두 손 가운데, 착지 ~ 걷기 = 두 발 가운데(그 사이 0.04초는 옮김 그대로)
                ri.anchors.Add((RProne, handEnd, handB[0], handB[1]));
                ri.anchors.Add((RLand, RWalkT, footB[0], footB[1]));
                // 열쇠(시각 순) — 풀어서 쌓고, 다 푼 뒤 사이 열쇠와 같이 시각 순으로 넣는다
                ph = new List<(string name, float t, Dictionary<string, float> m, Quaternion q, Vector3 h, Vector3 p)>();
                keyNotes = new List<string>();
                dyLim = PlankDyMax;   // 엎드림·뻗침은 몸 곧게 — 골반 높이를 거의 안 바꿈
                Phase("엎드림", RProne, mProne, qProne, hipB);
                Phase("뻗침", RPlank, S(PPlank), Upright(dH, pPlank), hipP);
                dyLim = BodyDyMax;
                Phase("뜀", RTakeoff, MixM(S(PPlank), S(PTuck), TakeoffU), Upright(dH, Mathf.Lerp(pPlank, pAir, TakeoffU)), Vector3.Lerp(hipP, hipA, TakeoffU));
                Phase("공중", RApex, S(PTuck), Upright(dH, pAir), hipA, new Goal(Side[0], false, airFoot[0]), new Goal(Side[1], false, airFoot[1]));
                // 착지 ~ 일어남(9-100 3판) — 웅크림은 FK 자세(CrouchAt), 숙임 몫 = 섬 높이까지 남은 골반 높이 몫(골반이 오르는 만큼만 몸통이 섬 — 무릎만 굽힌 채 상체가 먼저 서지 않게).
                //   두 손은 바닥에서 떨어져 착지에 정강이 앞, 충격부터 무릎 위 — 손은 자세만(목표점 어긋남을 WARN에 넣지 않음), 다리는 두 발 닿은 점(FK 자리라 이미 맞음)
                crNotes = new List<string>();
                CrouchPhase("착지", RLand, CrouchLean(LandS, PCrouch), 0);
                CrouchPhase("충격", RSquat, cr0, 1);
                for (int j = 0; j < RRiseT.Length; j++)
                {
                    float s = Mathf.Lerp(RiseS0, 1f, Shape(Ease.S, (RRiseT[j] - RRiseT[0]) / (RStand - RRiseT[0])));
                    CrouchPhase($"일어남 {j + 1}", RRiseT[j], CrouchLean(s, s < RiseHandS ? PCrouch : PNone), s < RiseHandS ? 1 : 2);
                }
                float crRatio = cr0.hy / Mathf.Max(1e-4f, st.hipY);   // 충격 골반 / 선 골반(master 목표 55 ~ 65%)
                if (crRatio < CrouchRatioMin || crRatio > CrouchRatioMax)
                    crouchWarn.Add($"crouch hips at impact are {crRatio:P0} of the standing hips ({cr0.hy:F3} / {st.hipY:F3}, range {CrouchRatioMin:P0} ~ {CrouchRatioMax:P0})");
                Phase("섬", RStand, S(PNone), Upright(dH, 0f), cS + up * yStand);
                Phase("숨", RBreath, S(PBreath), Upright(fB, 0f), cS + up * yStand);
                Phase("숨 내쉼", RWalkT, S(PNone), Upright(fB, 0f), cS + up * yStand);
                // 열쇠 넣기 — 누움 → 열쇠, 그 사이 GetUpStep초마다(근육 = 앞뒤 섞음, 방향이 먼저·골반이 나중, 닿은 점만 local 풀이)
                Key(0f, v.lie, v.pLie, v.qLie, Ease.Lin);
                (string name, float t, Dictionary<string, float> m, Quaternion q, Vector3 h, Vector3 p) prev = ("누움", 0f, v.lie, v.qLie, hLie, v.pLie);
                foreach (var cur in ph)
                {
                    //   9-100 3판: 짧은 구간(뻗침 0.80 → 뜀 0.86 등)도 가운데 열쇠 하나는 넣음(1판·2판은 0.06초 구간에 사이 열쇠가 없어 보간 발끝이 바닥 아래 → 바닥 지킴 0.018 @0.85),
                    //   닿은 점이 어긋나면 그 자리에서 local 풀이를 두 번까지 더 함(한 번은 근육을 약 0.275까지만 옮겨 — 엎드림 → 뻗침 0.63초 손 0.175)
                    int n = Mathf.Max(2, Mathf.CeilToInt((cur.t - prev.t) / GetUpStep - 1e-3f));
                    for (int i = 1; i < n; i++)
                    {
                        float u = (float)i / n, t = Mathf.Lerp(prev.t, cur.t, u);
                        float uq = Shape(Ease.S, Mathf.Clamp01(u / LeadQ)), uh = Shape(Ease.S, Mathf.Clamp01((u - LeadH) / (1f - LeadH)));
                        var m = MixM(prev.m, cur.m, Shape(Ease.S, u));
                        var q = Quaternion.Slerp(prev.q, cur.q, uq);
                        var g = Touch(t);
                        var hD = Vector3.Lerp(prev.h, cur.h, uh);
                        string dn = $"{prev.name} → {cur.name} {t:F2}s";
                        var p = Reach(r, m, q, hD, g, ri, dn, true, false, true, false, false);
                        for (int it = 0; it < 2 && g.Count > 0 && ri.lastMax > BodyTry * ReachWarn * hs; it++)
                            p = Reach(r, m, q, hD, g, ri, dn, true, false, true, false, false);
                        if (ri.lastMax > ri.miss) { ri.miss = ri.lastMax; ri.missAt = $"{dn} {ri.lastWhat}"; }   // 마지막 풀이만 셈(다시 푼 앞 판은 빼고)
                        if (g.Count > 0 && ri.lastMax > ri.denseMiss) { ri.denseMiss = ri.lastMax; ri.denseAt = $"{t:F2}s {ri.lastWhat}"; }
                        Key(t, m, p, q, Ease.Lin);
                    }
                    Key(cur.t, cur.m, cur.p, cur.q, Ease.Lin);
                    prev = cur;
                }
                ri.getUpKeys = string.Join(" · ", keyNotes);
                ri.ankleY = st.ankleY; ri.squatY = footMid.y + cr0.hy; ri.standHipY = st.hipY; ri.leff = st.leff;
                ri.getUpPlan = $"엎드림(팔굽혀펴기 아래) = 누운 머리 쪽 그대로 가슴 쪽으로 {Quaternion.Angle(v.qLie, qProne):F0}° 돌아 몸 {proneDeg:F0}°(어깨 높이 {shYB:F3}, 어깨가 손보다 머리 쪽 {proneBack:F3}, 어깨 ↔ 손 편 팔 × {ProneArm:F2}) · " +
                    $"손 = 뻗침 어깨 바로 아래·어깨보다 바깥 {HandWide:F2} hs · 뻗침 몸 {plankDeg:F0}°(어깨 높이 {shYP:F3}, 편 팔 {st.armFull:F3} × {PlankArm:F2}, 골반 높이 찾기 ±{PlankDyMax * hs:F3}) · 발끝 {(hasToes ? "발가락 뿌리" : "발목")} · " +
                    $"공중 골반 {hipA.y:F3}·숙임 {pAir:F0}°·발목 {st.ankleY + JumpFoot * hs:F3}(발끝 → 착지 {AirFootU:F2}) · " +
                    $"웅크림(FK — 목표 허벅지 {CrouchHipFlex - CrouchPelvis:F0}°·정강이 {CrouchShin:F0}°·숙임 골반 {CrouchPelvis:F0}° + 등뼈 {CrouchSpine:F0}°, 발바닥 수평) 근육 {string.Join("/", new[] { "Upper Leg Front-Back", "Lower Leg Stretch", "Foot Up-Down" }.Select(x => cr0.m.TryGetValue("Left " + x, out var mv) ? mv.ToString("F2") : "-"))}·" +
                    $"두 발 = 발끝이 손보다 {LandToeGap:F2} hs 뒤(손 ↔ 두 발목 가운데 {Vector3.Dot(handMid - footMid, dH):F3})·두 손 {handEnd:F2}초에 뗌 · 열쇠(골반 높이(선 골반 몫)·허벅지·정강이 = 잰 값/목표) {string.Join(" · ", crNotes)} · 섬 골반 {yStand:F3} · " +
                    $"팝업 자리 두 발 ↔ 넘어진 의자 {popClear0:F3}" + (popShift > 0f ? $" → 의자에서 {popShift:F3} 옮겨 {popClear1:F3}" : "") + $"(문턱 PassWarn + {PopClear:F2} = {(PassWarn + PopClear) * hs:F3}) · 숨 고름 돌아봄 {breathTurn:+0;-0;0}°(최대 {BreathTurn:F0}°) · " +
                    $"자리 ↔ 넘어진 의자 최소 {spotClear:F3} · 닿은 점 {cts.Count}개 · '골반 ±h' = 열쇠 골반 높이 찾기(±{BodyDyMax * hs:F3}, 몸 방향은 정한 값)";
                for (int i = 0; i < 2; i++) { foot[i] = landAt[i]; plantT[i] = RWalkT; }   // 걷기 전 두 발은 위 닿은 점이 맡음(겹치지 않게)
                face = fB; hipC = cS;
                {   // 몸무게 받는 닿은 점 루트 고정 첫 판(9-99 3판 틀) — 일어서기(0 ~ 걷기 시작)만 굽고 재 옮김을 루트 열쇠(프레임마다)로 넣는다.
                    //   남은 옮김은 되돌리지 않고, 걷기·잡기 계획을 옮긴 뒤 선 자리에서 시작
                    var rf0 = RootOf(rk);
                    var a0 = AnchorRoot(r, RWalkT, rf0, mk, ri.anchors, 0f, out var off0, out var refs0);
                    int nA = off0.Length - 1;
                    var dense = new List<(float t, Vector3 p, Quaternion q, Ease e)>();
                    for (int i = 0; i <= nA; i++) { float t = RWalkT * i / nA; var (p0, q0) = rf0(t); dense.Add((t, p0 + off0[i], q0, Ease.Lin)); }
                    rk.RemoveAll(x => x.t <= RWalkT + 1e-4f);
                    rk.InsertRange(0, dense);
                    for (int s = 0; s < ri.anchors.Count; s++)   // 고정 점의 자리 = 실제 디딘 자리(두 관절 가운데를 옮긴 만큼 — PlantFix가 그리로 풂)
                    {
                        if (refs0[s] == null) continue;
                        var an = ri.anchors[s];
                        var on = cts.Where(c => (c.tip == an.a || c.tip == an.b) && Mathf.Abs(c.t0 - an.t0) < 1e-3f).ToList();
                        if (on.Count == 0) continue;
                        Vector3 mid = Vector3.zero;
                        foreach (var c in on) mid += c.at;
                        Vector3 d = Flat(refs0[s].Value - mid / on.Count);
                        foreach (var c in on) c.at += d;
                    }
                    foreach (var c in cts) if (!c.arm && Mathf.Abs(c.t0 - RLand) < 1e-3f) foot[c.side] = c.at;
                    cS = Flat(foot[0] + foot[1]) * 0.5f; hipC = cS;
                    ri.anchorNote = $"첫 판(루트 열쇠에 넣음) {a0.note.Replace("(뒤 0.00초에 풂)", "")} → 걷기는 옮긴 자리에서";
                }
                var plan = PlanWalk(r, k, cS, cG);
                var walk = plan.pts;

                // ---- 걷기 → 잡는 자리(얼굴 = 두 손 가운데 쪽)
                string walkNote = Walk(RWalkT, RWalkEnd, walk, fG, 3, "걷기", WalkGather, WalkStepMax);

                // ---- 세우기: 숙여 잡음 → 버팀 → 들며 한 걸음(안쪽 발 먼저) → 놓음 → 팔 내림
                liftBack = 0f; liftRetry = 0;
                LiftKey(RGrabT, 0f, -1, Vector3.zero, "잡기", true);
                LiftKey(RBrace, 0f, -1, Vector3.zero, "버팀", false);
                {
                    Vector3 sh = Flat(cL - cG);
                    int sw = Vector3.Dot(foot[1] - foot[0], sh) > 0f ? 1 : 0;   // 따라가는 쪽(의자 쪽) 발 먼저
                    for (int j = 0; j < 2; j++, sw = 1 - sw)
                    {
                        float ta = j == 0 ? RBrace : LiftStepMid, tb = j == 0 ? LiftStepMid : RLetGoT;
                        ri.AddFoot(sw, plantT[sw], ta, foot[sw]);
                        Vector3 to = foot[sw] + sh;
                        foreach (float s in new[] { 0.25f, 0.5f, 0.75f })   // 9-100 2판: 1/4·3/4 열쇠도(열쇠 사이에서 발 ↔ 바퀴·무릎 ↔ 좌석이 가까웠다 — 그 시각 의자로 검사·물림)
                            LiftKey(Mathf.Lerp(ta, tb, s), (j + s) * 0.5f, sw, Vector3.Lerp(foot[sw], to, s) + up * LiftStepLift * hs * Mathf.Sin(Mathf.PI * s), "들기 걸음", false);
                        foot[sw] = to; plantT[sw] = tb;
                        LiftKey(tb, (j + 1f) * 0.5f, -1, Vector3.zero, j == 0 ? "들기" : "놓기", j == 1);
                    }
                }
                hipC = cL; face = fL;
                StandKey(RArmsDown, PNone, cL, -1f, fL, 0f, -1, Vector3.zero, null, 0f, "팔 내림");
                Hold(RLiftEnd);

                // ---- 돌아서기 → 좌석 앞에 등지고 섬(2걸음)
                string turnNote = Walk(RLiftEnd, RTurnEnd, new List<Vector3> { cL, cT }, r.fwd, 1, "돌아서기");

                // ---- 앉기: 뒤로 손 → 골반을 좌석 위로(두 손 팔걸이) → 털썩 → 앉기
                Vector3 rtF = RightOf(r.fwd);
                int li = Vector3.Dot(ArmPt(0), rtF) <= Vector3.Dot(ArmPt(1), rtF) ? 0 : 1;   // 왼손이 짚을 팔걸이
                Vector3 aL = ArmPt(li), aR = ArmPt(1 - li);
                StandKey(RReachBack, PReachBack, cT, st.hipY - ReachCrouch * hs, r.fwd, ReachPitch, -1, Vector3.zero,
                    new[] { new Goal("Left", true, aL + up * ReachAbove * hs), new Goal("Right", true, aR + up * ReachAbove * hs) }, 0f, "뒤로 손");
                // 9-100 2판 — 앉기 직전 골반이 디딘 발목에서 선 다리 × PreSitReach보다 멀면(작은 아바타: 발판 앞에 선 발 ↔ 좌석 위 골반) 발 쪽으로 수평으로 당김.
                //   1판은 다리가 못 닿아 돌아섬 ~ 앉기 직전 디딘 발이 0.175 ~ 0.258 끌려옴. 털썩(RThud)에서 좌석으로 내려앉음
                float preSitPull = 0f;
                {
                    float LA = st.leff * PreSitReach, dy = Mathf.Max(0f, hipPre.y - st.ankleY);
                    float hMax = Mathf.Sqrt(Mathf.Max(0f, LA * LA - dy * dy));
                    Vector3 fm = Flat(foot[0] + foot[1]) * 0.5f, toF = Flat(fm - hipPre);
                    if (toF.sqrMagnitude > 1e-8f)
                    {
                        Vector3 dir = toF.normalized;
                        for (int it = 0; it < 4; it++)
                        {
                            float far = Mathf.Max(Flat(foot[0] - hipPre).magnitude, Flat(foot[1] - hipPre).magnitude);
                            if (far <= hMax + 1e-4f) break;
                            float mv = Mathf.Min(far - hMax, Flat(fm - hipPre).magnitude);
                            hipPre += dir * mv; preSitPull += mv;
                        }
                    }
                }
                // 9-100 4판 — 뒤로 손(5.94) → 앉기 직전(6.27) 가운데 열쇠: 골반이 발판 앞 → 좌석 위로 크게 옮겨(약 0.4) 섞은 근육으로는 디딘 발을 못 붙잡았다
                //   (3판 로그: 6.10 ~ 6.20초 발목이 바닥 아래 0.056 → 바닥 바로잡기가 다리를 돌림, 디딘 발 0.309). 가운데도 두 발·두 손 목표로 풂
                StandKey(0.5f * (RReachBack + RPreSit), Mix(PReachBack, PPreSit, 0.5f), Vector3.Lerp(cT, Flat(hipPre), 0.5f), Mathf.Lerp(st.hipY - ReachCrouch * hs, hipPre.y, 0.5f),
                    r.fwd, 0.5f * (ReachPitch + PreSitPitch), -1, Vector3.zero,
                    new[] { new Goal("Left", true, aL + up * 0.5f * ReachAbove * hs), new Goal("Right", true, aR + up * 0.5f * ReachAbove * hs) }, 0f, "앉기 가운데");
                {
                    var m = S(PPreSit); var q = Upright(r.fwd, PreSitPitch);
                    var hands = new List<Goal> { new Goal("Left", true, aL), new Goal("Right", true, aR) };
                    var goals = new List<Goal> { new Goal(Side[0], false, foot[0]), new Goal(Side[1], false, foot[1]) };
                    goals.AddRange(hands);
                    Key(RPreSit, m, Reach(r, m, q, hipPre, goals, ri, "앉기 직전", false, true, true), q, Ease.S);
                    if (ri.lastMax > 0.5f * ReachWarn * hs) ri.standMiss.Add($"앉기 직전 {RPreSit:F2} {ri.lastWhat} {ri.lastMax:F3}");
                    ri.hands.Add(("앉기 직전 팔걸이", RPreSit, hands));
                }
                for (int i = 0; i < 2; i++) ri.AddFoot(i, plantT[i], RPreSit, foot[i]);
                Key(RThud, Pose(r.sit, PThud, k, bad), r.t0 - up * Thud * hs, r.q0, Ease.In);
                Key(RiseSec, r.sit, r.t0, r.q0, Ease.Out);

                var rootFn = RootOf(rk);
                // 9-100 3판 — 발목(Foot Up-Down)을 일어서기 뒤(걷기 ~ 앉기 직전)에도 씀. 2판은 걷기 시작(RWalkT)까지만이라 잡기(3.45 ~ 3.98초)·앉기 직전(5.77 ~ 6.10초)
                //   무릎을 굽히면 발끝이 바닥 아래로 들어가 PathRescue가 다리 전체(허벅지·무릎)를 돌려 올렸고, 디딘 발목이 0.233·0.258 밀렸다(로그 '열쇠 사이 바로잡기 … 발끝 → 왼다리')
                var pathNote = PathRescue(r, RiseSec, rootFn, mk, RiseSec);   // 9-98 2차 — 열쇠 사이 보간도 바닥 위로(근육 열쇠를 넣음)
                var plantNote = PlantFix(r, RiseSec, rootFn, mk, ri, RiseSec);      // 9-99 2차 — 디딘 발은 열쇠 사이도 발자국에(PathRescue가 넣은 열쇠도 다시 풂)
                var anc = AnchorRoot(r, RiseSec, rootFn, mk, ri.anchors, AnchorFade, out _, out _);   // 9-99 3차 고침 — 마지막 판(PathRescue·PlantFix 뒤 남은 것만)
                ri.anchorNote += $" · 마지막 판 {anc.note}";
                var path2 = PathRescue(r, RiseSec, anc.fn, mk, RiseSec, PathFineGap, RiseSec, PathIters + 2);   // 클립 전체, PlantFix 열쇠 사이(0.05초)도 바닥 위로
                if (path2 != "없음") pathNote += " / 마지막 " + path2;
                var guard = FloorGuard(r, RiseSec, anc.fn, mk, RTakeoff, RLand);   // 9-100 — 팝업 공중(뜀 ~ 착지)은 올려도 궤적이 바뀔 뿐(WARN 안 냄)
                var body = MakeClip(r, "WC_FallRise" + sfx, RiseSec, guard.fn, mk, false, save);
                var arms = MakeClip(r, "WC_FallRiseArms" + sfx, RiseSec, null, mk, true, save);
                string P3(Vector3 x) => x.ToString("F2");
                string place = $"자리(골반 수평, 루트) 누움 {P3(pLieH)} → 섬 {P3(cS)} → 잡기 {P3(cG)} → 놓기 {P3(cL)} → 돌아섬 {P3(cT)} · " +
                    $"걷는 길 {plan.note}(넘어진 의자와 최소 {plan.clear:F3}, 문턱 {WalkClear * hs:F3}) · {walkNote} · {turnNote} · 들기 무릎 물림 최대 {liftBack:F3}({liftRetry}번) · 앉기 직전 골반을 발 쪽으로 {preSitPull:F3}(골반 ↔ 발목 ≤ 선 다리 × {PreSitReach:F2}) · {st.note}";
                rescued.AddRange(ri.rescued);
                string fix = "바로잡음 " + (rescued.Count > 0 ? string.Join(" / ", rescued) : "없음") + (ri.rescuedQuiet > 0 ? $"(일어서기 사이 열쇠 {ri.rescuedQuiet}개 더)" : "") + $" · 목표점 풀이 최대 어긋남 {ri.miss:F3}({ri.missAt}, 문턱 {ReachWarn * hs:F3}) · 열쇠 사이 바로잡기 {pathNote} · {plantNote}";
                int w = CheckRise(r, v, body, arms, guard, ri, place, fix, log);
                if (plan.clear < WalkClear * hs) { log.AppendLine($"fall: WARN {v.tag}: the walking path passes {plan.clear:F3} from the fallen wheelchair ({plan.note})"); w++; }
                if (ri.miss > ReachWarn * hs) { log.AppendLine($"fall: WARN {v.tag}: getting-up limb targets are missed by {ri.miss:F3} ({ri.missAt})"); w++; }
                foreach (var x in crouchWarn.Distinct()) { log.AppendLine($"fall: WARN {v.tag}: {x}"); w++; }   // 9-100 4판 — 웅크림 각·높이를 조용히 넘기지 않음
                return (body, arms, w);
            }
        }
    }
}
#endif
