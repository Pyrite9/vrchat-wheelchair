// Pyrite9 Wheelchair — 비FBT 앉은 자세 선택 (docs/wheelchair-own-model.md 9-74 · 9-82 · 9-85)
//   자세 3개: 0 기본 · 1 다리 꼬기 & 기댐(왼 다리 위) · 2 다리 흔들기
//     (옛 '한쪽 무릎 세우기'는 9-82, 옛 '기대 앉기'는 9-85에서 삭제 — 번호를 당겼다. 클립 파일 이름은 9-40대로 그대로: PoseCross·PoseSwing)
//   메뉴(라디오 3개) → 로컬 Int 'Wheelchair/PoseMenu'(동기화 안 함·저장) → FX 'Wheelchair Pose Sync'(본인만, 드라이버 localOnly)가
//   동기화 Bool 2개 'Wheelchair/PoseBit0·1'(값 = 1·2 자리, 저장)와 'Pyrite9WC_PoseChanged'(로컬)를 쓴다.
//   Action 'Wheelchair Sit'·'Wheelchair Arms Desktop'의 앉기 클립 자리 = '자세 고르는 트리'(비트를 Float로 읽는 1D 트리 겹침):
//     PoseBit1 [ PoseBit0 [P0 @0, P1 @1] @0, PoseBit0 [P2 @0, P0 @1] @1 ]   — 남는 조합 3 = 기본
//   Hold A/B → On <모드> = PoseChanged(자세를 바꾸면 처음 앉을 때처럼 Pose Space·트래킹을 다시), On 진입 드라이버가 false로.
//   다리 흔들기 루프는 Hold A↔B 재진입(약 0.5초)이 되감지 않게 따로 레이어 'Wheelchair Pose Swing'(다리만 마스크, 기본 weight 0 —
//     흔들 때만 Animator Layer Control로 1, 그래서 빈 Off 상태가 앉기 다리를 덮지 않는다).
//   에셋(클립·트리·레이어·메뉴)은 개발 도구 Assets/_DistCheck/Editor/WheelchairPoseBuild.cs가 만든다.
//
//   빌드 패스 'pose'(fitB 다음, seat 앞) — KeepHips:
//     자세 클립은 근육값만 기본에서 바꾼 것이라 RootT/RootQ(= 몸 무게중심·몸 방향)를 기본에서 그대로 두면 무게중심이 바뀐 만큼 골반이 움직인다.
//     → 이 아바타로 기본 클립과 자세 클립을 샘플해 골반 위치·회전이 기본과 같아지도록 RootT/RootQ를 고친 빌드 사본으로 바꾼다.
//       그래서 fitA·fitB·좌석 올림·센서는 기본 자세 하나로 잰 그대로 맞는다(9-74 '골반 위치는 기본과 같게' — 9-82 기대 앉기의 예외는 9-85에서 없어짐).
//     + FixSwingLayerControl — 흔들기 레이어 Layer Control 인덱스를 빌드 Action에서 이름으로 다시 맞춤
//     + 자세마다 머리가 기본보다 낮은 양(HeadDrop)을 기록 → height 패스가 VR 높이 트리의 그 잎을 그만큼 올림(RestLift, 9-82)
//   ShiftRootY — height·hip 패스가 '앉기 클립' 자리에 자세 트리가 있어도 올린/내린 사본을 만들 수 있게(클립이면 예전과 같은 동작).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static class WcPose
    {
        public const int Count = 3;                                       // 자세 수 — 메뉴 토글·Sync 상태·클립
        public const int Slots = 4;                                       // 트리 잎 자리 = 비트 2개 조합. Count 이상인 자리(3)는 P0
        public const int SwingIndex = 2;                                  // 다리 흔들기 — 루프는 SwingLayer가
        public const string MenuParam = "Wheelchair/PoseMenu";            // 로컬 Int(0~2), 저장 — 메뉴 라디오가 쓴다
        public static readonly string[] BitParams = { "Wheelchair/PoseBit0", "Wheelchair/PoseBit1" };   // 동기화 Bool(애니메이터에선 Float), 저장
        public const string ChangedParam = "Pyrite9WC_PoseChanged";       // 로컬 Bool — 자세를 바꾸면 true, 'On <모드>' 진입에서 false
        public const string TreeVR = "Wheelchair Pose (VR)";              // 바깥 트리 이름 — 안쪽은 이 이름 + " /…"
        public const string TreeDesktop = "Wheelchair Pose (Desktop)";
        public const string SyncLayer = "Wheelchair Pose Sync";           // FX(weight 1 — 드라이버만, 커브 0개)
        public const string SwingLayer = "Wheelchair Pose Swing";         // Action(다리만 마스크)
        public const float HipTolerance = 0.0005f;                        // m — KeepHips 수렴 판정
        public const float HipAngleTolerance = 0.05f;                     // °
        // m — 자세 머리가 기본보다 이만큼 넘게 낮으면 경고. 낮은 만큼은 height 패스 RestLift가 올리지만 그 대가로 3점 VR에서 골반·휠체어가 그만큼 뜬다(9-82 C)
        //   → 9-78 문턱(3 cm)으로 되돌림(9-85). 남은 자세는 꼬기 −1.0 cm가 가장 크다
        public const float HeadWarn = 0.03f;

        public static int Bit(int pose, int bit) => (pose >> bit) & 1;

        // 빌드 한 번 동안: 골반 맞춘 자세 클립 → 머리가 기본보다 낮은 양(루트 기준 m, + = 낮음) — WcBuildState.HeadDrop(KeepHips가 쓰고 RestLift가 읽음)

        public static bool IsPoseTree(Motion m) => m is BlendTree bt && (bt.name == TreeVR || bt.name == TreeDesktop);

        // ---------------------------------------------------------------- 트리 구조
        // p = P0..P(Count−1). 남는 잎 자리(Count..Slots−1)는 P0. save = 새로 만든 BlendTree를 저장(개발 도구는 AddObjectToAsset, 빌드는 AssetSaver)
        public static BlendTree NewTree(string name, Motion[] p, System.Action<Object> save)
        {
            if (p == null || p.Length != Count) throw new System.ArgumentException("pose tree needs " + Count + " motions");
            Motion P(int i) => i < p.Length ? p[i] : p[0];
            BlendTree T(string n, string param, Motion a, Motion b)
            {
                var t = new BlendTree
                {
                    name = n, blendType = BlendTreeType.Simple1D, blendParameter = param, useAutomaticThresholds = false,
                    hideFlags = HideFlags.HideInHierarchy,
                };
                t.children = new[]
                {
                    new ChildMotion { motion = a, threshold = 0f, timeScale = 1f },
                    new ChildMotion { motion = b, threshold = 1f, timeScale = 1f },
                };
                save(t);
                return t;
            }
            var b01 = T(name + " /bit0 01", BitParams[0], P(0), P(1));
            var b23 = T(name + " /bit0 23", BitParams[0], P(2), P(3));
            return T(name, BitParams[1], b01, b23);
        }

        // 바깥 트리 → 잎 자리 Slots개(P0, P1, P2, 남는 자리 = P0). 구조가 다르면 null — 9-82 전 3단 트리도 null.
        //   개발 도구 걷어내기는 FirstClip으로 P0을 찾으므로 깊이와 무관
        public static Motion[] Leaves(BlendTree outer)
        {
            if (!IsPoseTree(outer) || outer.children.Length != 2 || outer.blendParameter != BitParams[1]) return null;
            if (!(outer.children[0].motion is BlendTree b01) || !(outer.children[1].motion is BlendTree b23)) return null;
            if (b01.children.Length != 2 || b23.children.Length != 2) return null;
            return new[] { b01.children[0].motion, b01.children[1].motion, b23.children[0].motion, b23.children[1].motion };
        }

        // 바깥 트리의 잎 자리 Slots개를 바꾼다(제자리 — 빌드 사본·개발 도구에서만)
        public static void SetLeaves(BlendTree outer, Motion[] p)
        {
            var b01 = (BlendTree)outer.children[0].motion;
            var b23 = (BlendTree)outer.children[1].motion;
            void Set(BlendTree t, int i, Motion m) { var ch = t.children; ch[i].motion = m; t.children = ch; EditorUtility.SetDirty(t); }
            Set(b01, 0, p[0]); Set(b01, 1, p[1]); Set(b23, 0, p[2]); Set(b23, 1, p[3]);
        }

        // 상태 모션 안의 자세 트리(바깥) 전부
        public static IEnumerable<BlendTree> PoseTrees(Motion m)
        {
            if (!(m is BlendTree bt)) yield break;
            if (IsPoseTree(bt)) { yield return bt; yield break; }
            foreach (var ch in bt.children) foreach (var x in PoseTrees(ch.motion)) yield return x;
        }

        // 첫 클립(트리는 첫 자식 = 기본 자세·바닥 앉기를 따라감). 이 패키지에서 '앉기 클립 찾기'는 전부 이것 하나(9-79 — 전엔 사본 4개, 깊이 8·12 제각각).
        //   지금 On VR은 fall 패스 시점에 4단(9-82에서 자세 트리가 한 단 줄어듦), height·hip·scale 뒤 더 깊어진다 — 한도는 넉넉히(순환 트리 방지용)
        public const int FirstClipDepth = 16;
        public static AnimationClip FirstClip(Motion m)
        {
            for (int d = 0; d < FirstClipDepth && m != null; d++)
            {
                if (m is AnimationClip c) return c;
                m = m is BlendTree bt && bt.children.Length > 0 ? bt.children[0].motion : null;
            }
            return null;
        }

        // ---------------------------------------------------------------- height·hip 패스용
        // 모션(클립 또는 트리)의 모든 클립 RootT.y에 add를 더한 새 사본. 클립은 newCopy(항상 새 빌드 사본) + 이름 뒤에 suffix,
        //   트리는 같은 설정의 새 BlendTree(save로 저장, 이름 그대로). RootT.y 커브가 없는 클립이 하나라도 있으면 null
        //   올린 클립은 (잎 클립, add)로 빌드 한 번 동안 공유 — 높이·아래·hip 트리마다 같은 잎 5개를 따로 복제하지 않게(9-79). 트리 노드는 호출마다 새로.
        //   공유해도 되는 이유: 올린 사본은 이 함수만 만들고 그 뒤 아무도 제자리 수정하지 않는다. 이름 접미는 처음 만든 호출 것
        //   공유 사전(cache)은 빌드마다 새로 만드는 WcBuildState.ShiftCache(2026-11-28 — 전엔 static이라 빌드 시작·끝에 비웠다)
        public static Motion ShiftRootY(Motion m, float add, string suffix, System.Func<AnimationClip, AnimationClip> newCopy, System.Action<Object> save,
            Dictionary<(AnimationClip, float), AnimationClip> cache) =>
            ShiftRootY(m, _ => add, suffix, newCopy, save, cache);

        // VR 높이 따라가기(9-26)의 바닥 가지용 — 머리가 기본보다 낮은 자세 잎을 그만큼 올린 사본 트리(9-82).
        //   높이 트리는 '실제 머리 = 기본 자세 앉은 머리'일 때 올림 0이고 1:1로 따라간다. 머리가 L 낮은 자세를 그대로 두면 자세를 바꿀 때
        //   Pose Space가 시점을 L 낮은 머리에 다시 맞추고 → 높이 트리가 그 L만큼 몸을 내린다(휠체어도 골반을 따라 L 가라앉고, 자세를 왕복할 때마다 쌓인다).
        //   잎을 L 올려 두면 클립 머리가 기본 앉은 머리와 같아 Pose Space가 같은 높이로 잡고 높이 트리 무게 0 그대로 — 왕복해도 쌓이지 않는다.
        //   대가: 쉬는 상태의 머리는 기본과 같고 골반이 L 높다 → 3점 VR에서 휠체어(골반 추종)도 L 뜬다(추정, 9-82 C). 자세별 v0(머리 L 낮고 골반 기본)와는 다르다.
        //   그래서 L이 큰 자세는 만들지 않는다(HeadWarn). humanScale = 루트 기준 m → RootT 단위. 낮은 양이 없으면 그대로 돌려준다
        public static Motion RestLift(Motion low, float humanScale, System.Func<AnimationClip, AnimationClip> newCopy, System.Action<Object> save, WcBuildState state, string tag)
        {
            var log = state.Log; var HeadDrop = state.HeadDrop;
            if (HeadDrop.Count == 0 || !HeadDrop.Values.Any(d => d > HipTolerance)) return low;
            float hs = Mathf.Max(1e-4f, humanScale);
            var lifted = new List<string>();
            float Add(AnimationClip c)
            {
                if (!HeadDrop.TryGetValue(c, out var d) || d <= HipTolerance) return 0f;
                lifted.Add($"{c.name} +{d * 100:F1}cm");
                return d / hs;
            }
            var r = ShiftRootY(low, Add, "_Rest", newCopy, save, state.ShiftCache);
            if (r == null) { log.AppendLine($"{tag}: WARN sit pose rest lift skipped (no RootT.y curve) — VR height follow may sink after changing the sit pose"); return low; }
            if (lifted.Count > 0) log.AppendLine($"{tag}: 자세별 쉬는 높이 — 머리가 낮은 잎 올림 " + string.Join(", ", lifted.Distinct()));
            return r;
        }

        static Motion ShiftRootY(Motion m, System.Func<AnimationClip, float> addOf, string suffix, System.Func<AnimationClip, AnimationClip> newCopy, System.Action<Object> save,
            Dictionary<(AnimationClip, float), AnimationClip> ShiftCache)
        {
            var done = new Dictionary<Motion, Motion>();
            bool ok = true;
            var b = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y");
            Motion Go(Motion x)
            {
                if (x == null) return null;
                if (done.TryGetValue(x, out var d)) return d;
                Motion r;
                if (x is AnimationClip clip)
                {
                    float add = addOf(clip);
                    if (add == 0f) { done[x] = clip; return clip; }   // 올릴 것 없음 — 원래 클립 그대로(RestLift의 기본 자세 잎)
                    if (ShiftCache.TryGetValue((clip, add), out var shared) && shared != null) r = shared;
                    else
                    {
                        var cv = AnimationUtility.GetEditorCurve(clip, b);
                        if (cv == null) { ok = false; done[x] = clip; return clip; }
                        var up = newCopy(clip); up.name = clip.name + suffix;
                        var ks = cv.keys;
                        for (int k = 0; k < ks.Length; k++) ks[k].value += add;
                        cv.keys = ks;
                        AnimationUtility.SetEditorCurve(up, b, cv);
                        ShiftCache[(clip, add)] = up;
                        r = up;
                    }
                }
                else if (x is BlendTree bt)
                {
                    var t = new BlendTree
                    {
                        name = bt.name, blendType = bt.blendType, blendParameter = bt.blendParameter, blendParameterY = bt.blendParameterY,
                        useAutomaticThresholds = bt.useAutomaticThresholds, minThreshold = bt.minThreshold, maxThreshold = bt.maxThreshold,
                        hideFlags = HideFlags.HideInHierarchy,
                    };
                    var ch = bt.children;
                    for (int i = 0; i < ch.Length; i++) ch[i].motion = Go(ch[i].motion);
                    t.children = ch;
                    save(t);
                    r = t;
                }
                else r = x;
                done[x] = r;
                return r;
            }
            var res = Go(m);
            return ok ? res : null;
        }

        // ---------------------------------------------------------------- 빌드 패스 'pose'
        struct Pose { public Vector3 p; public Quaternion r; public Vector3 s; }
        struct Hips { public Vector3 pos; public Quaternion rot; public Vector3 head; }

        static Hips Sample(Transform root, Animator anim, AnimationClip clip)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            var saved = all.Select(t => new Pose { p = t.localPosition, r = t.localRotation, s = t.localScale }).ToArray();
            try
            {
                clip.SampleAnimation(root.gameObject, 0f);
                var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                var head = anim.GetBoneTransform(HumanBodyBones.Head);
                return new Hips
                {
                    pos = root.InverseTransformPoint(hips.position),
                    rot = Quaternion.Inverse(root.rotation) * hips.rotation,
                    head = head != null ? root.InverseTransformPoint(head.position) : Vector3.zero,
                };
            }
            finally
            {
                for (int i = 0; i < all.Length; i++) { all[i].localPosition = saved[i].p; all[i].localRotation = saved[i].r; all[i].localScale = saved[i].s; }
            }
        }

        static readonly string[] RootTNames = { "RootT.x", "RootT.y", "RootT.z" };
        static readonly string[] RootQNames = { "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };

        static float Read(AnimationClip c, string prop)
        {
            var cv = AnimationUtility.GetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Animator), prop));
            return cv != null && cv.length > 0 ? cv.keys[0].value : float.NaN;
        }

        // 정적 클립(키 값이 모두 같음)이라 모든 키를 같은 값으로
        static void Write(AnimationClip c, string prop, float v)
        {
            var b = EditorCurveBinding.FloatCurve("", typeof(Animator), prop);
            var cv = AnimationUtility.GetEditorCurve(c, b);
            var keys = cv != null && cv.length > 0 ? cv.keys : new[] { new Keyframe(0, 0) };
            for (int k = 0; k < keys.Length; k++) { keys[k].value = v; keys[k].inTangent = 0; keys[k].outTangent = 0; }
            AnimationUtility.SetEditorCurve(c, b, new AnimationCurve(keys));
        }

        // Action 빌드 사본의 'Wheelchair Sit'·'Wheelchair Arms…' 안 자세 트리마다 P1·P2를 '골반이 P0과 같은' 빌드 사본으로
        //   writable: 빌드 사본만 고친다(원본 에셋 보호 — FixSwingLayerControl과 같은 규칙). 트리 노드(SetLeaves가 제자리로 고침)를 못 쓰면 WARN 후 그 트리는 그대로
        //   잎이 P0과 같은 클립이면(남는 자리 3) 건너뜀
        public static int KeepHips(AnimatorController action, Transform root, System.Func<AnimationClip, AnimationClip> newCopy, System.Func<Object, bool> writable,
            Dictionary<AnimationClip, float> headDrop, StringBuilder log)
        {
            var anim = root.GetComponent<Animator>();
            if (anim == null || !anim.isHuman || anim.GetBoneTransform(HumanBodyBones.Hips) == null)
            { log.AppendLine("pose: WARN the avatar is not humanoid — sit poses other than Default may move the hips"); return 0; }
            var trees = action.layers.Where(l => l.name.StartsWith("Wheelchair Sit") || l.name.StartsWith("Wheelchair Arms"))
                .SelectMany(l => WcAnim.AllStates(l.stateMachine)).SelectMany(st => PoseTrees(st.motion)).Distinct().ToList();
            if (trees.Count == 0) { log.AppendLine("pose: 자세 트리 없음 — 건너뜀"); return 0; }
            float hs = Mathf.Max(1e-4f, anim.humanScale);
            var fixedClips = new Dictionary<(AnimationClip, AnimationClip), AnimationClip>();
            int bad = 0, skipped = 0;
            foreach (var t in trees)
            {
                var p = Leaves(t);
                if (p == null || !(p[0] is AnimationClip baseClip)) { log.AppendLine($"pose: WARN unexpected sit pose tree '{t.name}' — left as is"); bad++; continue; }
                if (!TreeNodes(t).All(writable)) { skipped++; continue; }
                Hips? baseHips = null;
                for (int i = 1; i < p.Length; i++)
                {
                    if (!(p[i] is AnimationClip c) || c == baseClip) continue;
                    if (fixedClips.TryGetValue((baseClip, c), out var done)) { p[i] = done; continue; }
                    if (baseHips == null) baseHips = Sample(root, anim, baseClip);
                    var fx = Correct(root, anim, hs, baseClip, baseHips.Value, c, newCopy, headDrop, log);
                    fixedClips[(baseClip, c)] = fx;
                    p[i] = fx;
                }
                SetLeaves(t, p);
            }
            log.AppendLine($"pose: 자세 트리 {trees.Count}개(이상 {bad}" + (skipped > 0 ? $", 원본이라 건너뜀 {skipped}" : "") + $"), 골반 맞춘 클립 {fixedClips.Count}개 (humanScale {hs:F3})");
            if (skipped > 0) log.AppendLine($"pose: WARN {skipped} sit pose tree(s) are not build copies — left as is, so sit poses other than Default may move the hips");
            return fixedClips.Count;
        }

        // 자세 트리(바깥)와 SetLeaves가 고치는 안쪽 트리 2개(구조는 Leaves가 이미 확인)
        static IEnumerable<BlendTree> TreeNodes(BlendTree outer) =>
            new[] { outer, (BlendTree)outer.children[0].motion, (BlendTree)outer.children[1].motion };

        // body' = Δ ∘ body, Δ = 지금 골반 → 기본 골반(루트 기준). body 위치 = RootT × humanScale, 방향 = RootQ(루트 기준) — 가정이 어긋나도 되풀이로 수렴
        //   머리가 기본보다 낮은 양은 HeadDrop에 남긴다(height 패스 RestLift)
        static AnimationClip Correct(Transform root, Animator anim, float hs, AnimationClip baseClip, Hips want, AnimationClip clip, System.Func<AnimationClip, AnimationClip> newCopy,
            Dictionary<AnimationClip, float> headDrop, StringBuilder log)
        {
            var c = newCopy(clip); c.name = clip.name;
            if (RootTNames.Concat(RootQNames).Any(n => float.IsNaN(Read(c, n))))
            { log.AppendLine($"pose: WARN '{clip.name}' has no RootT/RootQ curves — the hips may move in this pose"); return c; }
            Hips got = default;
            float err = 0, ang = 0;
            int it;
            for (it = 0; it < 6; it++)
            {
                got = Sample(root, anim, c);
                err = (got.pos - want.pos).magnitude; ang = Quaternion.Angle(got.rot, want.rot);
                if (err < HipTolerance && ang < HipAngleTolerance) break;
                var dR = want.rot * Quaternion.Inverse(got.rot);
                var T = new Vector3(Read(c, "RootT.x"), Read(c, "RootT.y"), Read(c, "RootT.z")) * hs;
                var Q = new Quaternion(Read(c, "RootQ.x"), Read(c, "RootQ.y"), Read(c, "RootQ.z"), Read(c, "RootQ.w"));
                var T2 = (dR * (T - got.pos) + want.pos) / hs;
                var Q2 = (dR * Q).normalized;
                if (Quaternion.Dot(Q2, Q) < 0) Q2 = new Quaternion(-Q2.x, -Q2.y, -Q2.z, -Q2.w);   // 부호 연속(같은 회전)
                for (int k = 0; k < 3; k++) Write(c, RootTNames[k], T2[k]);
                Write(c, "RootQ.x", Q2.x); Write(c, "RootQ.y", Q2.y); Write(c, "RootQ.z", Q2.z); Write(c, "RootQ.w", Q2.w);
            }
            float dHead = got.head.y - want.head.y;
            log.AppendLine($"pose: '{clip.name}' ← 기본 '{baseClip.name}' 골반 맞춤 {it}회, 남은 차 {err * 100:F2}cm·{ang:F2}°, 머리 높이 차 {dHead * 100:+0.0;-0.0}cm");
            if (err >= HipTolerance * 4 || ang >= HipAngleTolerance * 4)
                log.AppendLine($"pose: WARN sit pose '{clip.name}' could not keep the hips in place ({err * 100:F1} cm, {ang:F1}°)");
            if (-dHead > HeadWarn)
                log.AppendLine($"pose: WARN sit pose '{clip.name}' puts the head {-dHead * 100:F1} cm lower than the default pose — in VR the body and wheelchair may sit that much higher in this pose");
            if (-dHead > 0f) headDrop[c] = -dHead;
            return c;
        }

        // 흔들기 레이어의 Animator Layer Control(자기 레이어 weight 올림·내림) 인덱스를 빌드 Action 안 실제 위치로 — MA 병합 순서·다른 레이어 추가와 무관하게
        public static int FixSwingLayerControl(AnimatorController action, System.Func<Object, bool> writable, StringBuilder log)
        {
            int idx = System.Array.FindIndex(action.layers, l => l.name == SwingLayer);
            if (idx < 0) { log.AppendLine($"pose: '{SwingLayer}' 레이어 없음 — 건너뜀"); return 0; }
            int n = 0, same = 0, skipped = 0;
            foreach (var st in WcAnim.AllStates(action.layers[idx].stateMachine))
                foreach (var b in st.behaviours.OfType<VRC.SDK3.Avatars.Components.VRCAnimatorLayerControl>())
                {
                    if (b.playable != VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.Action) continue;
                    if (b.layer == idx) { same++; continue; }
                    if (!writable(b)) { skipped++; continue; }
                    b.layer = idx; EditorUtility.SetDirty(b); n++;
                }
            log.AppendLine($"pose: '{SwingLayer}' = Action 레이어 #{idx} — Layer Control 고침 {n}, 맞음 {same}" + (skipped > 0 ? $", 원본이라 건너뜀 {skipped}" : ""));
            if (skipped > 0) log.AppendLine("pose: WARN the leg swing layer could not be re-indexed — Swing Legs may not show");
            return n;
        }
    }
}
#endif
