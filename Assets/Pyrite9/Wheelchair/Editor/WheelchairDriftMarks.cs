// Pyrite9 Wheelchair — 드리프트 타이어 자국(Trail Renderer 'WC_DriftMarks_L/R', 9-70 드리프트 A 2차)이 휠체어 배율·아바타 크기를 따라가게
//   Trail Renderer 너비(widthMultiplier)·점 간격(minVertexDistance)은 월드 단위라 Transform 배율을 안 따른다(파티클 Scaling Mode Hierarchy와 다름).
//   빌드 때(Transforming, fitA 뒤)
//     ① 프리팹 값(설계 단위 = 휠체어 모델 배율 1의 m) × 그 오브젝트의 월드 배율 → 컴포넌트에 씀 = 업로드 크기(ScaleFactor 1)의 너비
//     ② FX 레이어 'Wheelchair Drift Marks Scale' — VRChat 내장 ScaleFactor 1D 트리 [너비 0 @0, 너비 × ScaleMax @ScaleMax] (선형이라 정확, 9-53 Height Scale과 같은 꼴)
//   자국을 켜고 끄는 건 FX 'Wheelchair Drift Sparks'(m_Emitting — 개발 도구 메뉴 D가 만든 클립). 이 파일은 너비만 다룬다
#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static class WcDriftMarks
    {
        public const string MarkPrefix = "WC_DriftMarks_";                        // 프리팹 오브젝트 이름 앞(개발 도구와 같이 쓴다)
        public const string ScaleLayer = WcConst.DriftLayerPrefix + " Marks Scale";   // 'Wheelchair Drift' 접두 → drift 패스가 WD를 다시 맞춤
        public const string ScaleParam = "ScaleFactor";                            // VRChat 내장(지금 크기 ÷ 업로드 크기)
        public const float ScaleMax = 10f;                                         // 10배까지 정확, 그 위는 10배 너비로 멈춤(안전한 쪽)
        public const string WidthProp = "m_Parameters.widthMultiplier";

        public static bool Apply(AnimatorController fx, Transform root, Transform holder, System.Action<Object> save, StringBuilder log)
        {
            var trails = holder.GetComponentsInChildren<TrailRenderer>(true).Where(t => t.gameObject.name.StartsWith(MarkPrefix)).ToList();
            if (trails.Count == 0) { log.AppendLine("marks: 타이어 자국 없음 — 건너뜀"); return false; }
            var c0 = new AnimationClip { name = "WC_DriftMarksWidth_0" };
            var c1 = new AnimationClip { name = "WC_DriftMarksWidth_Max" };
            var parts = new System.Collections.Generic.List<string>();
            foreach (var t in trails)
            {
                float k = Mathf.Abs(t.transform.lossyScale.x);
                if (k < 1e-6f) k = 1f;
                float w = t.widthMultiplier * k;
                t.widthMultiplier = w;                                 // 빌드 사본 — 프리팹 원본은 그대로
                t.minVertexDistance = t.minVertexDistance * k;
                string path = AnimationUtility.CalculateTransformPath(t.transform, root);
                var b = EditorCurveBinding.FloatCurve(path, typeof(TrailRenderer), WidthProp);
                AnimationUtility.SetEditorCurve(c0, b, new AnimationCurve(new Keyframe(0, 0f), new Keyframe(1f / 60f, 0f)));
                AnimationUtility.SetEditorCurve(c1, b, new AnimationCurve(new Keyframe(0, w * ScaleMax), new Keyframe(1f / 60f, w * ScaleMax)));
                parts.Add($"{path} 너비 {w:F4}m(월드 배율 {k:F3})");
            }
            save(c0); save(c1);
            if (!fx.parameters.Any(p => p.name == ScaleParam)) fx.AddParameter(new AnimatorControllerParameter { name = ScaleParam, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var tree = new BlendTree { name = "Wheelchair Drift Marks Width (ScaleFactor)", blendType = BlendTreeType.Simple1D, blendParameter = ScaleParam, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            tree.children = new[] { new ChildMotion { motion = c0, threshold = 0f, timeScale = 1f }, new ChildMotion { motion = c1, threshold = ScaleMax, timeScale = 1f } };
            save(tree);
            fx.AddLayer(ScaleLayer);
            var ls = fx.layers; ls[ls.Length - 1].defaultWeight = 1f; fx.layers = ls;
            var sm = fx.layers[fx.layers.Length - 1].stateMachine;
            if (!EditorUtility.IsPersistent(sm)) save(sm);
            var st = sm.AddState("Width");
            bool wd = WheelchairFit.AvatarWriteDefaults(fx, out int wdOn, out int wdOff);   // 트리가 너비를 늘 다 써서 WD on/off 어느 쪽이든 같은 값
            st.motion = tree; st.writeDefaultValues = wd;
            sm.defaultState = st;
            EditorUtility.SetDirty(fx);
            log.AppendLine($"marks: FX '{ScaleLayer}' — {string.Join(" · ", parts)}, 너비 = 위 값 × {ScaleParam}, WD {(wd ? "on" : "off")}(아바타 FX 상태 on {wdOn} / off {wdOff})");
            return true;
        }
    }
}
#endif
