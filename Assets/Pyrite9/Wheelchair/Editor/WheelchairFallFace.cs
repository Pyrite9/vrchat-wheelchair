// Pyrite9 Wheelchair — 넘어질 때·일어날 때 표정(own-model 9-104)
//   FX 'Wheelchair Fall Face'(fall 패스가 WcFall.Bake 뒤에 빌드 사본 FX 맨 끝에 붙임, 기본 weight 0)
//     Off ─G→ Fall(놀람 → 바닥 닿는 시각에 아픔 — 변형별 닿는 시각, FallBack·FallDir 트리) ─FallSec→ Lie A ↔ Lie B(아픔 80 %, LieLoopSec마다 눈·입 Animation 다시)
//       ─!Fall→ Rise(아픔 → 힘줌 → 숨 → 평소(걸음) → 들기 힘줌 70 % → 평소 → 털썩 뒤 안도 → 빌드 기본값, RiseSec + ReliefHold + ReliefFade)
//       ─끝→ Reset(표정 키를 빌드 기본값으로 ResetSec, 눈·입 Tracking) ─끝→ Off
//     Fall·Lie·Rise에서 !On → Reset(넘어진 채 휠체어 끔 = Action Fall Out), Rise에서 AFK → Reset(AFK 표정 레이어가 이어받음)
//     G = On ∧ Fall ∧ !AFK — Action 'Wheelchair Sit' Fall 게이트와 같다(Fall·FallDir·FallBack은 동기화라 원격도 같은 시각·같은 변형)
//   🔴 AFK 표정 레이어(9-56)의 함정 그대로 — WD off, 빈 상태는 커브 없는 빈 클립, 기본 weight 0 + VRCAnimatorLayerControl(Fall에서 1, Off에서 0).
//      FX 맨 끝이라 아바타 제스처 레이어보다 뒤(덮어야 보인다). AFK 레이어(afkmotion 패스)는 그 뒤에 붙는다
//   셰이프키: WcAfkFaceMap의 얼굴 메시(립싱크 메시, 없으면 눈꺼풀 메시)에서 이름으로 — 같은 이름 먼저(대소문자 무시) → 포함(3글자 이상 후보만, vrc. 빼고),
//     좌우 따로인 키(_L/_R/left/right/左/右)는 안 씀. 못 찾은 칸은 눈 감기·립싱크 키로, 그것도 없으면 비움
//   값 = 빌드 아바타 기본값 + 묶음 값 × 무게(0 ~ 100으로 자름). 모든 클립이 쓰는 키 전부를 쓴다(WD off라 안 쓴 키가 남지 않게)
//   9-115: 아바타 손 제스처 레이어가 얼굴 메시에 쓰는 키(WcAnim.GestureFaceKeys)도 모든 클립에 빌드 기본값으로 쓴다 — 넘어짐~Reset 동안 제스처 표정을 끈다.
//     안 끄면 감긴 눈 제스처(Milfy Fist 'blink') 위에 우리 눈 키(笑い·はぅ·vrc.blink)가 겹쳐 눈꺼풀이 두 번 감겨 깨졌다. Off(weight 0)에 돌아오면 제스처 표정이 다시 보인다
//   2판(master 렌더 뒤 관리자 "표정 더 손봐"):
//     그린 눈(はぅ·eye_><·><)은 0 또는 100만 — 그 키를 쓰는 묶음 무게(가장 큰 것)가 DrawnOn을 넘는 동안 100, 바뀔 땐 DrawnRamp 직선.
//       중간값이면 '><'와 보통 눈이 반쯤 겹쳐 깨졌다. 눈 감기로 대신하는 아바타는 값 그대로
//     안도 웃는 눈 100·웃는 입 70, 숨 눈 감기 70·う 80(가장 큰 값에서 잠깐 유지)
//     깜빡임 — 눈 트래킹이 Animation이라 자동 깜빡임이 멈춘다 → 정한 시각에 눈 감기 키 100(감기 0.05 → 유지 0.03 → 뜨기 0.07초).
//       그 앞뒤로 다른 눈 키(놀람·그린 눈·웃는 눈)나 눈 감기 키를 묶음이 쓰고 있으면 뺀다(WARN 없음)
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;

namespace Pyrite9.Wheelchair
{
    public static class WcFallFace
    {
        public const string Layer = "Wheelchair Fall Face";
        const float SurpriseIn = 0.10f;    // 놀람이 오르는 시간(넘어짐 0초부터)
        const float SwitchSec = 0.08f;     // 놀람 → 아픔 바꿈(닿는 시각이 가운데) — 섞지 않고 바꿈(두 눈 키가 같이 100이면 깨짐)
        const float PainHold = 0.25f;      // 닿은 뒤 아픔 100 % 유지 → 넘어짐 끝에 LiePain
        const float LiePain = 0.8f;        // 누움 아픔
        const float EffortLift = 0.7f;     // 휠체어 들기 힘줌
        const float BreathHold = 0.10f, BreathOut = 0.30f;   // 숨: 섬 → 숨 열쇠에 가장 큼 → 걷기 시작 + BreathHold까지 유지 → + BreathOut에 0(2판 — 1판은 S자로 오르다 못 닿았다)
        const float DrawnOn = 0.35f, DrawnRamp = 0.06f;      // 그린 눈(2판): 무게가 문턱을 넘는 동안 100, 바뀔 땐 0.06초 직선
        const float BlinkClose = 0.05f, BlinkHold = 0.03f, BlinkOpen = 0.07f;   // 깜빡임 한 번(눈 감기 키 100)
        const float BlinkGap = 0.05f;      // 깜빡임 앞뒤로 다른 눈 키가 꺼져 있어야 하는 여유
        const float BlinkTurn = 0.35f;     // 돌아서기 깜빡임 = 의자 반동 끝(돌아서기 시작) + 이만큼
        const float ReliefIn = 0.10f, ReliefUp = 0.20f;      // 안도: 털썩 ReliefIn 전부터 ReliefUp 뒤까지 오름
        const float ReliefHold = 0.4f, ReliefFade = 0.3f;    // 안도 유지(일어나기 끝 뒤)·빌드 기본값으로 내림
        const float ResetSec = 0.1f;
        const int Inner = 6;               // 무게 곡선 구간 사이 점(S자)
        const float ReduceTol = 0.05f;     // 키 줄이기 허용(셰이프키 값)

        sealed class Group
        {
            public string Name;
            public readonly Dictionary<string, float> V = new Dictionary<string, float>();
            public void Add(string key, float v) { if (key != null && !V.ContainsKey(key)) V[key] = v; }
            public string Note => V.Count == 0 ? "-(못 찾음)" : "{" + string.Join(", ", V.Select(kv => $"{kv.Key}={kv.Value:0}")) + "}";
        }

        // 찾은 묶음과 눈 키 — Drawn = 그린 눈(0/100만), Blink = 눈 감기, Eyes = 깜빡임을 막는 다른 눈 키(놀람·그린 눈·웃는 눈)
        sealed class FaceSet
        {
            public Group[] G; public string Blink, Drawn;
            public readonly HashSet<string> Eyes = new HashSet<string>();
        }

        // 무게 곡선 — (시각, 무게) 점을 S자로 잇는다. 첫 점 앞·끝 점 뒤는 그 값
        sealed class Track { public Group G; public (float t, float w)[] P; }

        static float W(Track tr, float t)
        {
            var p = tr.P;
            if (t <= p[0].t) return p[0].w;
            for (int i = 1; i < p.Length; i++)
                if (t <= p[i].t)
                {
                    float d = p[i].t - p[i - 1].t;
                    return d < 1e-6f ? p[i].w : Mathf.Lerp(p[i - 1].w, p[i].w, WcAnim.EaseS((t - p[i - 1].t) / d));
                }
            return p[p.Length - 1].w;
        }

        // ---------------------------------------------------------------- 셰이프키 찾기
        static bool Sided(string n)
        {
            var l = n.ToLowerInvariant();
            return l.EndsWith("_l") || l.EndsWith("_r") || l.EndsWith(".l") || l.EndsWith(".r") || l.EndsWith("left") || l.EndsWith("right")
                || l.Contains("_left") || l.Contains("_right") || l.Contains("left_") || l.Contains("right_") || n.Contains("左") || n.Contains("右");
        }

        static string Find(List<string> names, params string[] cands)
        {
            foreach (var c in cands)
            {
                var e = names.FirstOrDefault(n => string.Equals(n, c, StringComparison.OrdinalIgnoreCase) && !Sided(n));
                if (e != null) return e;
            }
            foreach (var c in cands.Where(c => c.Length >= 3))   // 한두 글자(上·お·い·う·ん·><)는 같은 이름만 — 포함으로 찾으면 엉뚱한 키에 걸린다
            {
                var e = names.FirstOrDefault(n => n.IndexOf(c, StringComparison.OrdinalIgnoreCase) >= 0 && !n.StartsWith("vrc.") && !Sided(n));
                if (e != null) return e;
            }
            return null;
        }

        // 묶음 — [0] 놀람 [1] 아픔 [2] 힘줌 [3] 숨 [4] 안도
        static FaceSet Groups(WcAfkFaceMap f)
        {
            var n = f.Names;
            string blink = f.Blink.Count > 0 ? f.Blink[0] : null;
            var g = new[] { new Group { Name = "놀람" }, new Group { Name = "아픔" }, new Group { Name = "힘줌" }, new Group { Name = "숨" }, new Group { Name = "안도" } };

            string sEye = Find(n, "びっくり", "eye_surprise", "eye_surprised", "eyeWide");
            g[0].Add(sEye, 100f);
            g[0].Add(Find(n, "上", "eyebrow_surprised", "eyebrow_surprise", "brow_surprise", "brow_surprised"), 60f);
            g[0].Add(Find(n, "お") ?? f.Oh, 70f);

            string pEye = Find(n, "はぅ", "はう", "eye_><", "><");
            string pBrow = Find(n, "困る", "eyebrow_trouble", "eyebrow_confuse", "brow_sad", "brow_trouble");
            string pMouth = Find(n, "い") ?? f.Ih;
            g[1].Add(pEye ?? blink, pEye != null ? 100f : 90f);
            g[1].Add(pBrow, 100f);
            g[1].Add(pMouth, 50f);

            g[2].Add(pEye ?? blink, pEye != null ? 100f : 75f);   // 그린 눈은 0/100만(2판) — 힘줌·누움의 세기는 눈썹·입 값으로
            g[2].Add(pBrow, 70f);
            g[2].Add(Find(n, "怒り", "eyebrow_angry", "brow_angry"), 30f);
            // 'mouth_n'은 같은 이름만 — 포함으로 찾으면 LilLeo 'mouth_ni'(웃는 입)에 걸렸다(master 굽기 확인)
            string nMouth = Find(n, "ん") ?? n.FirstOrDefault(x => string.Equals(x, "mouth_n", StringComparison.OrdinalIgnoreCase));
            if (nMouth != null) g[2].Add(nMouth, 100f); else g[2].Add(pMouth, 40f);

            g[3].Add(blink, 70f);                     // 2판 50 → 70
            g[3].Add(Find(n, "う") ?? f.Ou, 80f);     // 2판 60 → 80

            // MMD 'にこり'는 눈썹 모프(웃는 눈 = '笑い') — 'にこり'를 눈으로 쓰면 눈이 그대로였다(master 2판 렌더, 시험 7종 모두 '笑い' 있음)
            string rEye = Find(n, "笑い", "なごみ") ?? (f.SmileEye != "にこり" ? f.SmileEye : null);
            g[4].Add(rEye, 100f);                                          // 2판 60 → 100
            g[4].Add(Find(n, "にこり"), 60f);                              // 웃는 눈썹
            g[4].Add(Find(n, "にっこり", "にやり") ?? f.SmileMouth, 70f);   // 2판 40 → 70

            var fs = new FaceSet { G = g, Blink = blink, Drawn = pEye };
            foreach (var e in new[] { sEye, pEye, rEye }) if (e != null) fs.Eyes.Add(e);
            return fs;
        }

        // ---------------------------------------------------------------- 클립
        static AnimationClip MakeClip(string name, string path, float len, IList<Track> tracks, FaceSet fs, IList<float> blinks, List<string> keys,
            Dictionary<string, float> baseW, List<string> overlap, Action<UnityEngine.Object> save)
        {
            var raw = new List<float> { 0f, len };
            foreach (var tr in tracks)
                for (int i = 0; i < tr.P.Length; i++)
                {
                    raw.Add(tr.P[i].t);
                    if (i > 0 && tr.P[i].t - tr.P[i - 1].t > 1e-4f && Mathf.Abs(tr.P[i].w - tr.P[i - 1].w) > 1e-4f)
                        for (int j = 1; j < Inner; j++) raw.Add(Mathf.Lerp(tr.P[i - 1].t, tr.P[i].t, j / (float)Inner));
                }
            foreach (var b in blinks) foreach (var d in BlinkPts) raw.Add(b + d.t);
            var ts = new List<float>();
            foreach (var t in raw.Select(t => Mathf.Clamp(t, 0f, len)).OrderBy(t => t))
                if (ts.Count == 0 || t - ts[ts.Count - 1] > 1e-4f) ts.Add(t);

            var clip = new AnimationClip { name = name, frameRate = 60f };
            foreach (var k in keys)
            {
                List<(float t, float v)> pts;
                if (k == fs.Drawn) pts = DrawnPts(tracks, k, len, baseW[k]);
                else
                {
                    pts = new List<(float t, float v)>();
                    bool warned = false;
                    foreach (var t in ts)
                    {
                        float sum = 0f; int cnt = 0; var who = new List<string>();
                        foreach (var tr in tracks)
                        {
                            if (!tr.G.V.TryGetValue(k, out var gv)) continue;
                            float w = W(tr, t);
                            if (w <= 1e-3f || gv <= 0f) continue;
                            sum += w * gv; cnt++; who.Add(tr.G.Name);
                        }
                        if (cnt >= 2 && sum > 100.5f && !warned) { warned = true; overlap.Add($"'{k}' {sum:F0} ({string.Join("+", who)}) at {t:F2}s in {name}"); }
                        float v = Mathf.Clamp(baseW[k] + sum, 0f, 100f);
                        if (k == fs.Blink) v += (100f - v) * Blink(blinks, t);   // 깜빡임(2판) — 눈 감기 키를 100까지
                        pts.Add((t, v));
                    }
                }
                var red = Reduce(pts, ReduceTol);
                var cv = new AnimationCurve(red.Select(p => new Keyframe(p.t, p.v)).ToArray());
                for (int i = 0; i < cv.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + k), cv);
            }
            var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = false; AnimationUtility.SetAnimationClipSettings(clip, st);
            save(clip);
            return clip;
        }

        // 그린 눈(2판): 그 키를 쓰는 묶음 무게 중 가장 큰 것이 DrawnOn을 넘으면 100(+ 기본값), 아니면 기본값 — 넘는 시각(이분)을 가운데로 DrawnRamp 직선
        static List<(float t, float v)> DrawnPts(IList<Track> tracks, string k, float len, float b0)
        {
            bool On(float t)
            {
                float w = 0f;
                foreach (var tr in tracks) if (tr.G.V.ContainsKey(k)) w = Mathf.Max(w, W(tr, t));
                return w > DrawnOn;
            }
            float Val(bool on) => Mathf.Clamp(b0 + (on ? 100f : 0f), 0f, 100f);
            const float step = 1f / 240f;
            bool cur = On(0f);
            var pts = new List<(float t, float v)> { (0f, Val(cur)) };
            for (int i = 1; i * step < len + step; i++)
            {
                float t = Mathf.Min(i * step, len);
                bool on = On(t);
                if (on == cur) continue;
                float lo = t - step, hi = t;
                for (int j = 0; j < 20; j++) { float mid = 0.5f * (lo + hi); if (On(mid) == cur) lo = mid; else hi = mid; }
                float a = Mathf.Max(pts[pts.Count - 1].t, hi - DrawnRamp * 0.5f), z = Mathf.Min(len, a + DrawnRamp);
                if (a > pts[pts.Count - 1].t + 1e-4f) pts.Add((a, Val(cur)));
                if (z > pts[pts.Count - 1].t + 1e-4f) pts.Add((z, Val(on)));
                else pts[pts.Count - 1] = (pts[pts.Count - 1].t, Val(on));
                cur = on;
            }
            if (pts[pts.Count - 1].t < len - 1e-4f) pts.Add((len, Val(cur)));
            return pts;
        }

        // 깜빡임 한 번의 모양(시작 기준 초, 0 ~ 1) — 감기 → 유지 → 뜨기
        static readonly (float t, float w)[] BlinkPts =
            { (0f, 0f), (BlinkClose, 1f), (BlinkClose + BlinkHold, 1f), (BlinkClose + BlinkHold + BlinkOpen, 0f) };
        const float BlinkLen = BlinkClose + BlinkHold + BlinkOpen;

        static float Blink(IList<float> blinks, float t)
        {
            float w = 0f;
            foreach (var b in blinks)
            {
                float u = t - b;
                if (u <= 0f || u >= BlinkLen) continue;
                for (int i = 1; i < BlinkPts.Length; i++)
                    if (u <= BlinkPts[i].t) { w = Mathf.Max(w, Mathf.Lerp(BlinkPts[i - 1].w, BlinkPts[i].w, (u - BlinkPts[i - 1].t) / (BlinkPts[i].t - BlinkPts[i - 1].t))); break; }
            }
            return w;
        }

        // 깜빡임 넣을 시각 고르기 — 앞뒤 BlinkGap 안에 다른 눈 키나 눈 감기 키를 묶음이 쓰고 있으면 뺀다(겹침 WARN 대신, 2판)
        static List<float> PickBlinks(FaceSet fs, IList<Track> tracks, float len, string clip, List<string> note, params float[] at)
        {
            var o = new List<float>();
            if (fs.Blink == null) return o;
            foreach (var t0 in at)
            {
                float t1 = t0 + BlinkLen;
                string busy = null;
                if (t0 < 0f || t1 > len) busy = "클립 밖";
                for (float t = t0 - BlinkGap; t <= t1 + BlinkGap && busy == null; t += 0.01f)
                    foreach (var tr in tracks)
                    {
                        var k = tr.G.V.Keys.FirstOrDefault(x => (x == fs.Blink || fs.Eyes.Contains(x)) && tr.G.V[x] > 0f);
                        if (k != null && W(tr, t) > 1e-3f) { busy = $"{tr.G.Name} '{k}'"; break; }
                    }
                if (busy == null) { o.Add(t0); note.Add($"{clip} {t0:F2}s"); }
                else note.Add($"{clip} {t0:F2}s 뺌({busy})");
            }
            return o;
        }

        // 곧은 구간의 가운데 키를 뺀다(앞 키 → 다음 키 직선에서 tol 안이면)
        static List<(float t, float v)> Reduce(List<(float t, float v)> p, float tol)
        {
            if (p.Count <= 2) return p;
            var o = new List<(float t, float v)> { p[0] };
            int a = 0;
            for (int i = 1; i < p.Count - 1; i++)
            {
                bool ok = true;
                for (int j = a + 1; j <= i && ok; j++)
                {
                    float u = (p[j].t - p[a].t) / Mathf.Max(1e-6f, p[i + 1].t - p[a].t);
                    if (Mathf.Abs(Mathf.Lerp(p[a].v, p[i + 1].v, u) - p[j].v) > tol) ok = false;
                }
                if (!ok) { o.Add(p[i]); a = i; }
            }
            o.Add(p[p.Count - 1]);
            return o;
        }

        // Tree1D·HasFloat·Param·Cond(조건 더하기) 사본은 공용 WcAnim(WheelchairAnimUtil.cs)으로 옮겼다(2026-11-28 검수 리팩터 — 몸은 같다)

        // ---------------------------------------------------------------- 빌드 패스 'fall'(Bake 뒤)
        //   contact[k, b] = 변형별 바닥 닿는 시각(WcFall.Bake의 out contact). 얼굴이 없으면 WARN 한 줄만 쓰고 레이어를 안 붙인다
        public static bool Add(AnimatorController fx, VRCAvatarDescriptor desc, Transform root, float[,] contact, Action<UnityEngine.Object> save, StringBuilder log)
        {
            if (fx.layers.Any(l => l.name == Layer)) { log.AppendLine($"fall: 표정 — FX에 '{Layer}'가 이미 있음 — 건너뜀"); return false; }
            var f = WcAfkFaceMap.From(desc, root, new StringBuilder());   // AFK 표정과 같은 얼굴 규칙(그쪽 로그는 afkmotion 패스가 쓴다)
            if (f.Renderer == null || f.Renderer.sharedMesh == null)
            {
                log.AppendLine("fall: WARN no face mesh in the avatar descriptor (lip sync / eyelid blendshapes) — no fall-over expressions");
                return false;
            }
            var fs = Groups(f);
            var g = fs.G;
            var keys = g.SelectMany(x => x.V.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
            if (keys.Count == 0)
            {
                log.AppendLine($"fall: WARN no expression shape keys found on the face mesh '{f.Path}' — no fall-over expressions");
                return false;
            }
            // 아바타 손 제스처 표정 키도 빌드 기본값으로 덮는다(9-115 — 제스처가 감긴 눈 위에 우리 눈 키가 겹쳐 깨졌다). 묶음이 안 쓰는 키라 MakeClip이 기본값 그대로 쓴다
            var gLayers = new List<string>();
            var gKeys = WcAnim.GestureFaceKeys(fx, f.Path, gLayers).Where(k => !keys.Contains(k)).ToList();
            keys.AddRange(gKeys);
            var mesh = f.Renderer.sharedMesh;
            var baseW = keys.ToDictionary(k => k, k => { int i = mesh.GetBlendShapeIndex(k); return i >= 0 ? f.Renderer.GetBlendShapeWeight(i) : 0f; });
            Group surprise = g[0], pain = g[1], effort = g[2], breath = g[3], relief = g[4];
            var overlap = new List<string>();
            var blinkNote = new List<string>();
            var none = new float[0];

            // ---- 넘어짐: 변형별 닿는 시각(같은 시각이면 클립 하나). 깜빡임 후보 = 놀람이 끝난 직후(놀람 → 아픔 바꿈 끝)
            var fallClips = new Dictionary<int, AnimationClip>();
            AnimationClip FallClip(float c)
            {
                int id = Mathf.RoundToInt(c * 1000f);
                if (fallClips.TryGetValue(id, out var have)) return have;
                float a = Mathf.Max(SurpriseIn + 0.02f, c - SwitchSec * 0.5f), z = a + SwitchSec;
                float hold = Mathf.Clamp(z + PainHold, z, WcFall.FallSec - 0.05f);
                var tr = new[]
                {
                    new Track { G = surprise, P = new[] { (0f, 0f), (SurpriseIn, 1f), (a, 1f), (z, 0f) } },
                    new Track { G = pain, P = new[] { (0f, 0f), (a, 0f), (z, 1f), (Mathf.Max(z, hold), 1f), (WcFall.FallSec, LiePain) } },
                };
                string nm = $"WC_FallFace_Fall_{c:F2}";
                var bl = PickBlinks(fs, tr, WcFall.FallSec, $"넘어짐({c:F2})", blinkNote, z + BlinkGap);
                var clip = MakeClip(nm, f.Path, WcFall.FallSec, tr, fs, bl, keys, baseW, overlap, save);
                fallClips[id] = clip;
                return clip;
            }
            bool dirFx = WcAnim.HasFloat(fx, WcConst.FallDirParam), backFx = WcAnim.HasFloat(fx, WcConst.FallBackParam);
            var dirM = new Motion[2];
            for (int b = 0; b < 2; b++)
            {
                var l = FallClip(contact[0, b]); var r = dirFx ? FallClip(contact[1, b]) : l;
                dirM[b] = l == r ? (Motion)l : WcAnim.Tree1D(WcFall.TreePrefix + "Face " + (b == 0 ? "F" : "B"), WcConst.FallDirParam, l, r, save);
            }
            Motion fallM = backFx && dirM[0] != dirM[1] ? WcAnim.Tree1D(WcFall.BackTreePrefix + "Face", WcConst.FallBackParam, dirM[0], dirM[1], save) : dirM[0];

            // ---- 누움·일어남·Reset
            var lieClip = MakeClip("WC_FallFace_Lie", f.Path, WcFall.LieLoopSec, new[] { new Track { G = pain, P = new[] { (0f, LiePain) } } }, fs, none, keys, baseW, overlap, save);
            var K = WcFall.RiseKeys;
            float riseLen = WcFall.RiseSec + ReliefHold + ReliefFade;
            var riseTr = new[]
            {
                new Track { G = pain, P = new[] { (0f, LiePain), (K.prone, 0f) } },
                new Track { G = effort, P = new[] { (0f, 0f), (K.prone, 1f), (K.squat, 1f), (K.stand, 0f), (K.walkEnd, 0f), (K.grab, EffortLift), (K.letGo, EffortLift), (K.liftEnd, 0f) } },
                new Track { G = breath, P = new[] { (K.stand, 0f), (K.breath, 1f), (K.walk + BreathHold, 1f), (K.walk + BreathOut, 0f) } },
                new Track { G = relief, P = new[] { (K.thud - ReliefIn, 0f), (K.thud + ReliefUp, 1f), (WcFall.RiseSec + ReliefHold, 1f), (riseLen, 0f) } },
            };
            // 깜빡임 후보 = 걸음 가운데·돌아서기(의자 반동 끝 + BlinkTurn)
            var riseBl = PickBlinks(fs, riseTr, riseLen, "일어남", blinkNote, 0.5f * (K.walk + K.walkEnd), K.liftEnd + BlinkTurn);
            var riseClip = MakeClip("WC_FallFace_Rise", f.Path, riseLen, riseTr, fs, riseBl, keys, baseW, overlap, save);
            var resetClip = MakeClip("WC_FallFace_Reset", f.Path, ResetSec, new Track[0], fs, none, keys, baseW, overlap, save);
            var empty = new AnimationClip { name = "WC_FallFace_Empty" }; save(empty);

            // ---- 레이어
            var on = WcAnim.Param(fx, WheelchairAfk.OnParam, AnimatorControllerParameterType.Float);
            var fall = WcAnim.Param(fx, WcConst.FallParam, AnimatorControllerParameterType.Bool);
            var afk = WcAnim.Param(fx, "AFK", AnimatorControllerParameterType.Bool);
            var sm = new AnimatorStateMachine { name = Layer, hideFlags = HideFlags.HideInHierarchy };
            save(sm);
            fx.layers = fx.layers.Concat(new[] { new AnimatorControllerLayer { name = Layer, stateMachine = sm, defaultWeight = 0f } }).ToArray();
            int idx = fx.layers.Length - 1;

            AnimatorState S(string n, Motion m, float x, float y)
            {
                var s = sm.AddState(n, new Vector3(x, y, 0));
                if (!EditorUtility.IsPersistent(s)) save(s);
                s.motion = m; s.writeDefaultValues = false; s.iKOnFeet = false;
                return s;
            }
            AnimatorStateTransition T(AnimatorState a, AnimatorState b, float exit = -1f)
            {
                var t = a.AddTransition(b);
                if (!EditorUtility.IsPersistent(t)) save(t);
                t.hasExitTime = exit >= 0f; t.exitTime = Mathf.Max(0f, exit); t.duration = 0f; t.hasFixedDuration = true;
                return t;
            }
            void Gate(AnimatorState s, float w)
            {
                var b = s.AddStateMachineBehaviour<VRCAnimatorLayerControl>();
                if (!EditorUtility.IsPersistent(b)) save(b);
                b.playable = VRC_AnimatorLayerControl.BlendableLayer.FX; b.layer = idx; b.goalWeight = w; b.blendDuration = 0f;
            }
            void Face(AnimatorState s, VRC_AnimatorTrackingControl.TrackingType tt)   // 눈·입만(나머지는 그대로)
            {
                var b = s.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
                if (!EditorUtility.IsPersistent(b)) save(b);
                var N = VRC_AnimatorTrackingControl.TrackingType.NoChange;
                b.trackingHead = b.trackingLeftHand = b.trackingRightHand = b.trackingHip = b.trackingLeftFoot = b.trackingRightFoot = N;
                b.trackingLeftFingers = b.trackingRightFingers = N;
                b.trackingEyes = b.trackingMouth = tt;
            }

            var A = VRC_AnimatorTrackingControl.TrackingType.Animation;
            var sOff = S("Off", empty, 300, 0); sm.defaultState = sOff;
            var sFall = S("Fall", fallM, 300, 100);
            var sLieA = S("Lie A", lieClip, 300, 200);
            var sLieB = S("Lie B", lieClip, 550, 200);
            var sRise = S("Rise", riseClip, 300, 300);
            var sReset = S("Reset", resetClip, 600, 100);
            Gate(sFall, 1f); Gate(sOff, 0f);
            foreach (var s in new[] { sFall, sLieA, sLieB, sRise }) Face(s, A);
            Face(sReset, VRC_AnimatorTrackingControl.TrackingType.Tracking);

            var t0 = T(sOff, sFall); WcAnim.AddCond(t0, on, true); WcAnim.AddCond(t0, fall, true); WcAnim.AddCond(t0, afk, false);
            // 조건 전이(휠체어 끔·AFK)를 exit time 전이보다 앞에
            WcAnim.AddCond(T(sFall, sReset), on, false);
            T(sFall, sLieA, 1f);
            foreach (var (x, y) in new[] { (sLieA, sLieB), (sLieB, sLieA) })
            {
                WcAnim.AddCond(T(x, sReset), on, false);
                WcAnim.AddCond(T(x, sRise), fall, false);
                T(x, y, 1f);
            }
            WcAnim.AddCond(T(sRise, sReset), on, false);
            WcAnim.AddCond(T(sRise, sReset), afk, true);
            T(sRise, sReset, 1f);
            T(sReset, sOff, 1f);
            EditorUtility.SetDirty(fx);

            string Var(int k, int b) => (b == 0 ? "앞 " : "뒤 ") + (k == 0 ? "왼" : "오른");
            var cNote = string.Join(" · ", from b in new[] { 0, 1 } from k in new[] { 0, 1 } select $"{Var(k, b)} {contact[k, b]:F2}s");
            var nonZero = baseW.Where(kv => kv.Value > 0.01f).Select(kv => $"{kv.Key}={kv.Value:0}").ToList();
            log.AppendLine($"fall: 표정 — 얼굴 '{f.Path}' 놀람 {surprise.Note} · 아픔 {pain.Note} · 힘줌 {effort.Note} · 숨 {breath.Note} · 안도 {relief.Note}"
                + $" · 닿는 시각(골반이 누운 높이 + {WcFall.ContactTol:0.00} hs) {cNote}"
                + $" · FX '{Layer}' #{idx}(기본 weight 0, WD off) — 넘어짐 클립 {fallClips.Count}개{(dirFx ? "" : $"(FX에 {WcConst.FallDirParam} 없음 — 왼쪽만)")}{(backFx ? "" : $"(FX에 {WcConst.FallBackParam} 없음 — 앞만)")}"
                + $", 누움 아픔 {LiePain * 100:0}%, 일어남 {riseLen:F2}s + Reset {ResetSec:F1}s"
                + (fs.Drawn != null ? $" · 그린 눈 '{fs.Drawn}' 0/100(무게 > {DrawnOn:0.00}, 바뀜 {DrawnRamp:0.00}s)" : " · 그린 눈 없음(눈 감기로 대신 — 값 그대로)")
                + (fs.Blink != null ? $" · 깜빡임 '{fs.Blink}' " + string.Join(", ", blinkNote.Distinct()) : " · 깜빡임 없음(눈 감기 키 없음)")
                + (nonZero.Count > 0 ? " · 바탕(빌드 기본값) " + string.Join(", ", nonZero) : "")
                + (gKeys.Count > 0 ? $" · 제스처 표정 키 {gKeys.Count}개 기본값으로 덮음(레이어 {string.Join(", ", gLayers)})" : " · 덮을 제스처 표정 키 없음"));
            foreach (var o in overlap) log.AppendLine("fall: WARN fall-over expressions overlap on one shape key: " + o);
            float upSec = WcFall.RiseSec + WcFall.CoolSec;
            if (riseLen + ResetSec > upSec + 1e-3f) log.AppendLine($"fall: WARN the rising expression ends at {riseLen + ResetSec:F2}s, after the fall judge cooldown {upSec:F2}s");
            return true;
        }
    }
}
#endif
