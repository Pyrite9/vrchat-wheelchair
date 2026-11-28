// Pyrite9 Wheelchair — SDK 빌드·업로드가 시작되면 앉은 모습 미리보기를 끈다(2026-11-28 검수 리팩터, docs/review-2026-11-28.md A4)
//   미리보기를 켠 채 업로드하면 결과가 분홍으로 나온 기록이 있다(10-30). NDMF 빌드 훅(-11000)보다 먼저 돈다.
#if UNITY_EDITOR
using UnityEngine;
using VRC.SDKBase.Editor.BuildPipeline;

namespace Pyrite9.Wheelchair
{
    public class WcSitPreviewSdkHook : IVRCSDKPreprocessAvatarCallback
    {
        public int callbackOrder => -20000;

        public bool OnPreprocessAvatar(GameObject avatarGameObject)
        {
            try { WcSitPreview.Stop(); }
            catch (System.Exception e) { Debug.LogException(e); }
            return true;   // 업로드는 막지 않는다
        }
    }
}
#endif
