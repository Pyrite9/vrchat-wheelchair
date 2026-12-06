// Pyrite9 Wheelchair — 필요한 패키지 확인(2026-11-28 검수 리팩터, docs/review-2026-11-28.md A1)
//   휠체어 Editor 어셈블리(Pyrite9.Wheelchair.Editor)는 NDMF ≥ 1.13.1·Modular Avatar ≥ 1.17.1·VRChat SDK Avatars ≥ 3.10.5가
//   있을 때만 컴파일된다(asmdef versionDefines → defineConstraints, 두 asmdef 값이 같아야 한다). 하한은 README 요구 버전 표의 Minimum
//   (실제로 시험한 가장 낮은 버전)에 맞췄다(관리자 2026-12-06). 코드가 실제로 요구하는 하한은 이보다 낮다 — NDMF 1.7.0(AnimatorServicesContext)·
//   SDK 3.10.4(Contact 상자 크기, ContactBase.size). 1.2.0 공개판과 1.2.1 개발 중엔 그 값(NDMF 1.7.0·MA 1.0.0·SDK 3.10.4)이었다. 가드가 생기기 전(1.1.x)엔 하나라도 없거나 옛 버전이면 받는 사람 프로젝트 전체가 컴파일 오류로 멈췄다(Play·업로드 불가).
//   이 어셈블리는 아무 패키지도 참조하지 않아 늘 컴파일되고, 빠진 것이 있으면 콘솔에 오류 한 줄을 남긴다(받는 사람 콘솔이라 영어).
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Pyrite9.Wheelchair.Guard
{
    [InitializeOnLoad]
    static class WheelchairPackageGuard
    {
        static WheelchairPackageGuard()
        {
            string missing = "";
#if !PYRITE9_WC_NDMF
            missing += "\n- NDMF 1.13.1 or newer (installed with Modular Avatar)";
#endif
#if !PYRITE9_WC_MA
            missing += "\n- Modular Avatar 1.17.1 or newer";
#endif
#if !PYRITE9_WC_SDK
            missing += "\n- VRChat SDK - Avatars 3.10.5 or newer";
#endif
            if (missing.Length > 0)
                Debug.LogError("[Pyrite9 Wheelchair] The wheelchair build tools are turned off because these packages are missing or too old:" + missing +
                    "\nAdd or update them in VCC / ALCOM (Manage Project). Until then the wheelchair is not set up for your avatar when you build or upload.");
        }
    }
}
#endif
