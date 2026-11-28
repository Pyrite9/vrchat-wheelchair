// Pyrite9 Wheelchair — 아바타 Gesture 컨트롤러를 Action에 합칠 빌드 사본(10-30 검토 1-6, 2026-11-28 검수 3단계)
//   전엔 Object.Instantiate(컨트롤러)로 레이어 목록만 복사해 상태 기계를 원본과 같이 썼다 → 아바타 Gesture 레이어의
//   Parameter Driver·Play Audio·Tracking Control 같은 behaviour가 Action 사본에서 한 번 더 돌았다(Add·Random 드라이버는 두 번 더해지고 소리는 두 번).
//   이제 상태 기계·상태·전이까지 깊게 복사하고 behaviour는 뺀다(손가락 모션만 필요 — behaviour는 원래 Gesture 레이어에서 그대로 돈다).
//   Override 컨트롤러는 바탕 컨트롤러를 복사하면서 덮어쓴 클립으로 바꾼다(전엔 마스크 보정도 건너뛰었다).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public sealed class WcGestureCopy
    {
        readonly System.Action<Object> save;
        readonly Dictionary<AnimationClip, AnimationClip> clipMap = new Dictionary<AnimationClip, AnimationClip>();
        readonly Dictionary<Motion, Motion> motionMap = new Dictionary<Motion, Motion>();
        readonly Dictionary<AnimatorState, AnimatorState> states = new Dictionary<AnimatorState, AnimatorState>();
        readonly Dictionary<AnimatorStateMachine, AnimatorStateMachine> machines = new Dictionary<AnimatorStateMachine, AnimatorStateMachine>();
        public int Behaviours;     // 뺀 behaviour 수
        public bool WasOverride;   // Override 컨트롤러였나

        WcGestureCopy(System.Action<Object> save) { this.save = save; }

        // 깊은 사본(behaviour 없음). 바탕 컨트롤러를 못 찾으면 null
        public static AnimatorController Copy(RuntimeAnimatorController ctrl, System.Action<Object> save, out WcGestureCopy info)
        {
            info = new WcGestureCopy(save);
            return info.Run(ctrl);
        }

        AnimatorController Run(RuntimeAnimatorController ctrl)
        {
            // Override 사슬: 안쪽(바탕에 가까운 것)부터 바깥으로 덮어쓴다
            var chain = new List<AnimatorOverrideController>();
            while (ctrl is AnimatorOverrideController aoc) { chain.Add(aoc); ctrl = aoc.runtimeAnimatorController; }
            if (!(ctrl is AnimatorController src)) return null;
            WasOverride = chain.Count > 0;
            for (int i = chain.Count - 1; i >= 0; i--)
            {
                var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                chain[i].GetOverrides(pairs);
                foreach (var kv in pairs)
                {
                    if (kv.Key == null || kv.Value == null) continue;
                    // 바깥이 안쪽 결과를 다시 덮을 수 있다: 바깥 키(원래 클립)에 매긴다
                    clipMap[kv.Key] = kv.Value;
                }
            }

            var copy = Object.Instantiate(src);
            copy.name = src.name;
            var ls = copy.layers;
            var srcLayers = src.layers;
            for (int i = 0; i < ls.Length; i++)
                if (srcLayers[i].stateMachine != null && srcLayers[i].syncedLayerIndex < 0) ls[i].stateMachine = Machine(srcLayers[i].stateMachine);
            foreach (var kv in machines) Wire(kv.Key, kv.Value);
            // 동기화 레이어: 원본 레이어의 상태를 열쇠로 둔 모션 덮어쓰기를 사본 상태로 옮긴다(behaviour 덮어쓰기는 뺀다)
            for (int i = 0; i < ls.Length; i++)
            {
                int j = srcLayers[i].syncedLayerIndex;
                if (j < 0 || j >= ls.Length || srcLayers[j].stateMachine == null) continue;
                foreach (var s in AllStates(srcLayers[j].stateMachine))
                {
                    var m = srcLayers[i].GetOverrideMotion(s);
                    if (m != null && states.TryGetValue(s, out var d)) ls[i].SetOverrideMotion(d, Remap(m));
                    if (srcLayers[i].GetOverrideBehaviours(s)?.Length > 0) Behaviours += srcLayers[i].GetOverrideBehaviours(s).Length;
                    if (states.TryGetValue(s, out var d2)) ls[i].SetOverrideBehaviours(d2, new StateMachineBehaviour[0]);
                }
            }
            copy.layers = ls;
            save(copy);
            return copy;
        }

        static IEnumerable<AnimatorState> AllStates(AnimatorStateMachine sm) =>
            sm.states.Select(c => c.state).Concat(sm.stateMachines.SelectMany(c => AllStates(c.stateMachine)));

        // 1차: 상태 기계·상태를 만든다(전이는 2차 — 모든 상태 사본이 생긴 뒤)
        AnimatorStateMachine Machine(AnimatorStateMachine src)
        {
            var dst = new AnimatorStateMachine
            {
                name = src.name, hideFlags = src.hideFlags,
                anyStatePosition = src.anyStatePosition, entryPosition = src.entryPosition, exitPosition = src.exitPosition,
                parentStateMachinePosition = src.parentStateMachinePosition,
            };
            machines[src] = dst;
            Behaviours += src.behaviours.Length;
            dst.states = src.states.Select(c => new ChildAnimatorState { state = State(c.state), position = c.position }).ToArray();
            dst.stateMachines = src.stateMachines.Select(c => new ChildAnimatorStateMachine { stateMachine = Machine(c.stateMachine), position = c.position }).ToArray();
            save(dst);
            return dst;
        }

        AnimatorState State(AnimatorState src)
        {
            // 🔴 Object.Instantiate(상태)는 상태가 품은 전이(strong 참조)마다 'kStrongPPtrMask' Assert를 낸다(Milfy Gesture 전이 48개 = 48줄, 2026-11-28 덤프) → 새로 만들어 필드를 옮긴다
            var dst = new AnimatorState
            {
                name = src.name, hideFlags = src.hideFlags, tag = src.tag,
                speed = src.speed, speedParameter = src.speedParameter, speedParameterActive = src.speedParameterActive,
                cycleOffset = src.cycleOffset, cycleOffsetParameter = src.cycleOffsetParameter, cycleOffsetParameterActive = src.cycleOffsetParameterActive,
                mirror = src.mirror, mirrorParameter = src.mirrorParameter, mirrorParameterActive = src.mirrorParameterActive,
                timeParameter = src.timeParameter, timeParameterActive = src.timeParameterActive,
                iKOnFeet = src.iKOnFeet, writeDefaultValues = src.writeDefaultValues,
            };
            Behaviours += src.behaviours.Length;
            dst.motion = Remap(src.motion);
            states[src] = dst;
            save(dst);
            return dst;
        }

        // 2차: 전이(목적지를 사본으로)·기본 상태
        void Wire(AnimatorStateMachine src, AnimatorStateMachine dst)
        {
            foreach (var c in src.states) states[c.state].transitions = c.state.transitions.Select(Trans).ToArray();
            dst.anyStateTransitions = src.anyStateTransitions.Select(Trans).ToArray();
            dst.entryTransitions = src.entryTransitions.Select(Entry).ToArray();
            foreach (var c in src.stateMachines)
                dst.SetStateMachineTransitions(machines[c.stateMachine], src.GetStateMachineTransitions(c.stateMachine).Select(Entry).ToArray());
            if (src.defaultState != null && states.TryGetValue(src.defaultState, out var d)) dst.defaultState = d;
        }

        T Retarget<T>(T src) where T : AnimatorTransitionBase
        {
            var t = Object.Instantiate(src);   // 조건·exit time·길이·끊기 설정 전부
            t.name = src.name; t.hideFlags = src.hideFlags;
            t.destinationState = src.destinationState != null && states.TryGetValue(src.destinationState, out var s) ? s : null;
            t.destinationStateMachine = src.destinationStateMachine != null && machines.TryGetValue(src.destinationStateMachine, out var m) ? m : null;
            save(t);
            return t;
        }
        AnimatorStateTransition Trans(AnimatorStateTransition src) => Retarget(src);
        AnimatorTransition Entry(AnimatorTransition src) => Retarget(src);

        // Override 컨트롤러면 덮어쓴 클립으로 — 블렌드 트리 안에 덮어쓴 클립이 있으면 그 트리만 사본
        Motion Remap(Motion m)
        {
            if (m == null || clipMap.Count == 0) return m;
            if (motionMap.TryGetValue(m, out var done)) return done;
            Motion r = m;
            if (m is AnimationClip c && clipMap.TryGetValue(c, out var o)) r = o;
            else if (m is BlendTree bt)
            {
                var ch = bt.children;
                bool changed = false;
                for (int i = 0; i < ch.Length; i++) { var n = Remap(ch[i].motion); if (n != ch[i].motion) { ch[i].motion = n; changed = true; } }
                if (changed)
                {
                    var nb = Object.Instantiate(bt);
                    nb.name = bt.name; nb.hideFlags = bt.hideFlags;
                    nb.children = ch;
                    save(nb);
                    r = nb;
                }
            }
            motionMap[m] = r;
            return r;
        }
    }
}
#endif
