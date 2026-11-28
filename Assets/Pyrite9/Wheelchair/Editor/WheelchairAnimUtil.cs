// Pyrite9 Wheelchair — 애니메이터·클립 공용 헬퍼(2026-11-28 검수 리팩터, docs/review-2026-11-28.md)
//   전엔 파일마다 사본이 있었다(AllStates 2벌, Param/Cond 3벌, EaseS 4벌, Tree1D/HasFloat 2벌, 클립 고치기 재귀 3벌).
//   빌드 결과는 사본들과 같다 — 함수 몸은 옛 사본 그대로 옮겼다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static class WcAnim
    {
        // ---------------------------------------------------------------- 찾기
        // 상태 기계 안 상태 전부(하위 상태 기계 포함, 깊이 우선 — 옛 사본과 같은 순서)
        public static IEnumerable<AnimatorState> AllStates(AnimatorStateMachine sm)
        {
            foreach (var cs in sm.states) yield return cs.state;
            foreach (var c in sm.stateMachines) foreach (var x in AllStates(c.stateMachine)) yield return x;
        }

        // 컨트롤러 안 상태 전부(레이어 순서)
        public static IEnumerable<AnimatorState> AllStates(AnimatorController ac) =>
            ac.layers.Where(l => l.stateMachine != null).SelectMany(l => AllStates(l.stateMachine));

        // 모션 안의 블렌드 트리 전부(중첩 포함, 자신 먼저)
        public static IEnumerable<BlendTree> Trees(Motion m)
        {
            if (!(m is BlendTree bt)) yield break;
            yield return bt;
            foreach (var ch in bt.children) foreach (var x in Trees(ch.motion)) yield return x;
        }

        // ---------------------------------------------------------------- 아바타 제스처 표정 키(9-115)
        //   우리 표정 레이어(넘어짐·AFK)는 자기 키만 쓴다 → 손 제스처 표정이 눈을 감긴 채면 우리 눈 키가 겹쳐 눈꺼풀이 두 번 감겨 깨졌다
        //   (Milfy Fist 'blink' + 안도 '笑い' 100 — 속눈썹이 얼굴 안으로 말려 들어감, 관리자 2026-11-28).
        //   손 제스처로 움직이는 클립 = ① 전이 조건에 GestureLeft/Right(Weight)가 있는 레이어(우리 'Wheelchair…' 레이어 빼고)의 모든 상태 클립
        //     ② 그 밖의 레이어는 블렌드 트리 파라미터가 제스처인 트리 아래 클립만 — 메뉴 토글을 한 트리에 모은 레이어(Kaguya 'MainCtrlTree')의
        //        다른 가지(얼굴 모양 토글 등)까지 덮지 않게.
        //   그 클립이 얼굴 메시(facePath)에 쓰는 셰이프키를 모은다(립싱크 vrc.v_… 빼고). 호출하는 쪽이 이 키를 빌드 기본값으로 덮는다.
        //   layers에는 키를 낸 레이어를 '이름' 키 수로 적는다
        static readonly HashSet<string> GestureParams = new HashSet<string> { "GestureLeft", "GestureRight", "GestureLeftWeight", "GestureRightWeight" };

        static bool GestureTree(BlendTree bt) => GestureParams.Contains(bt.blendParameter) || GestureParams.Contains(bt.blendParameterY);

        static bool GestureTransitions(AnimatorStateMachine sm)
        {
            bool Conds(IEnumerable<AnimatorTransitionBase> ts) => ts.Any(t => t != null && t.conditions.Any(c => GestureParams.Contains(c.parameter)));
            if (Conds(sm.anyStateTransitions) || Conds(sm.entryTransitions)) return true;
            if (sm.states.Any(cs => Conds(cs.state.transitions))) return true;
            return sm.stateMachines.Any(c => Conds(sm.GetStateMachineTransitions(c.stateMachine)) || GestureTransitions(c.stateMachine));
        }

        static IEnumerable<AnimationClip> Clips(Motion m) =>
            m is BlendTree ? Trees(m).SelectMany(bt => bt.children).Select(ch => ch.motion as AnimationClip).Where(x => x != null)
                           : m is AnimationClip c ? new[] { c } : new AnimationClip[0];

        public static SortedSet<string> GestureFaceKeys(AnimatorController fx, string facePath, List<string> layers)
        {
            var keys = new SortedSet<string>(System.StringComparer.Ordinal);
            if (fx == null || facePath == null) return keys;
            foreach (var l in fx.layers)
            {
                if (l.stateMachine == null || l.name.StartsWith("Wheelchair")) continue;
                bool whole = GestureTransitions(l.stateMachine);
                var mine = new HashSet<string>();
                foreach (var st in AllStates(l.stateMachine))
                {
                    var clips = whole ? Clips(st.motion) : Trees(st.motion).Where(GestureTree).SelectMany(bt => Clips(bt));
                    foreach (var clip in clips)
                        foreach (var b in AnimationUtility.GetCurveBindings(clip))
                            if (b.type == typeof(SkinnedMeshRenderer) && b.path == facePath && b.propertyName.StartsWith("blendShape.") && !b.propertyName.StartsWith("blendShape.vrc.v_"))
                                mine.Add(b.propertyName.Substring("blendShape.".Length));
                }
                if (mine.Count == 0) continue;
                keys.UnionWith(mine);
                layers?.Add($"'{l.name}' {mine.Count}");
            }
            return keys;
        }

        // ---------------------------------------------------------------- 파라미터·조건
        public static bool HasFloat(AnimatorController ac, string name) =>
            ac != null && ac.parameters.Any(p => p.name == name && p.type == AnimatorControllerParameterType.Float);

        // 있으면 그대로(타입이 달라도), 없으면 addAs로 추가
        public static AnimatorControllerParameter Param(AnimatorController ac, string name, AnimatorControllerParameterType addAs)
        {
            var p = ac.parameters.FirstOrDefault(x => x.name == name);
            if (p != null) return p;
            ac.AddParameter(name, addAs);
            return ac.parameters.First(x => x.name == name);
        }

        // Bool이면 If/IfNot, 그 밖(동기화 Bool이 Float로 들어온 경우 포함)은 0.5 기준 Greater/Less
        public static AnimatorCondition Cond(AnimatorControllerParameter p, bool on)
        {
            if (p.type == AnimatorControllerParameterType.Bool)
                return new AnimatorCondition { parameter = p.name, mode = on ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot };
            return new AnimatorCondition { parameter = p.name, mode = on ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, threshold = 0.5f };
        }

        public static void AddCond(AnimatorStateTransition t, AnimatorControllerParameter p, bool on)
        {
            if (p.type == AnimatorControllerParameterType.Bool) t.AddCondition(on ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, p.name);
            else t.AddCondition(on ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, 0.5f, p.name);
        }

        // ---------------------------------------------------------------- 트리·곡선
        // 1D 트리 [a @0, b @1] — 동기화 Bool이 애니메이터에선 Float 0/1이라 섞이지 않고 한쪽만(자세 트리와 같은 방식)
        public static BlendTree Tree1D(string name, string param, Motion a, Motion b, System.Action<Object> save)
        {
            var t = new BlendTree
            {
                name = name, blendType = BlendTreeType.Simple1D, blendParameter = param, useAutomaticThresholds = false,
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

        // 사인 가감속 0→1
        public static float EaseS(float u) { u = Mathf.Clamp01(u); return 0.5f - 0.5f * Mathf.Cos(Mathf.PI * u); }

        public static AnimationCurve Linear(AnimationCurve cv)
        {
            for (int i = 0; i < cv.length; i++) { AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.Linear); }
            return cv;
        }

        public static AnimationCurve Linear(List<Keyframe> keys) => Linear(new AnimationCurve(keys.ToArray()));

        // ---------------------------------------------------------------- 클립 고쳐 쓰기
        // 레이어(filter가 null이면 전부) 상태 모션 안의 클립마다 fix(clip)을 불러 돌려받은 클립으로 바꾼다. fix가 null이면 그대로.
        //   같은 클립은 한 번만 고치고, 고친 사본도 기억한다 — 같은 블렌드 트리를 두 상태가 쓰면 두 번째 방문은 이미 고친 사본을 만나므로
        //   두 번 고치지 않는다(옛 ScaleFbtOffsets는 사본을 기억하지 않아 그 경우 두 번 곱할 수 있었다 — 검수 2026-11-28 A8).
        //   블렌드 트리는 제자리로 고친다(빌드 사본 — 호출하는 쪽이 컨트롤러가 빌드 사본인지 확인한다)
        public static void RewriteClips(AnimatorController ac, System.Func<AnimatorControllerLayer, bool> filter, System.Func<AnimationClip, AnimationClip> fix)
        {
            var done = new Dictionary<AnimationClip, AnimationClip>();
            Motion Go(Motion m)
            {
                if (m is BlendTree bt) { var ch = bt.children; for (int i = 0; i < ch.Length; i++) ch[i].motion = Go(ch[i].motion); bt.children = ch; return bt; }
                var clip = m as AnimationClip;
                if (clip == null) return m;
                if (done.TryGetValue(clip, out var d)) return d;
                var c = fix(clip) ?? clip;
                done[clip] = c; done[c] = c;
                return c;
            }
            foreach (var l in ac.layers)
                if (l.stateMachine != null && (filter == null || filter(l)))
                    foreach (var st in AllStates(l.stateMachine)) st.motion = Go(st.motion);
        }
    }
}
#endif
