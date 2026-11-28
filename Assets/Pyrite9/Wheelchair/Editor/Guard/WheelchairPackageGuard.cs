// Pyrite9 Wheelchair — 필요한 패키지 확인(2026-11-28 검수 리팩터, docs/review-2026-11-28.md A1)
//   휠체어 Editor 어셈블리(Pyrite9.Wheelchair.Editor)는 NDMF ≥ 1.7.0(AnimatorServicesContext)·Modular Avatar·VRChat SDK Avatars ≥ 3.10.4(Contact 상자 크기)가
//   있을 때만 컴파일된다(asmdef defineConstraints). 전엔 하나라도 없거나 옛 버전이면 받는 사람 프로젝트 전체가 컴파일 오류로 멈췄다(Play·업로드 불가).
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
            missing += "\n- NDMF 1.7.0 or newer (installed with Modular Avatar)";
#endif
#if !PYRITE9_WC_MA
            missing += "\n- Modular Avatar";
#endif
#if !PYRITE9_WC_SDK
            missing += "\n- VRChat SDK - Avatars 3.10.4 or newer";
#endif
            if (missing.Length > 0)
                Debug.LogError("[Pyrite9 Wheelchair] The wheelchair build tools are turned off because these packages are missing or too old:" + missing +
                    "\nAdd or update them in VCC / ALCOM (Manage Project). Until then the wheelchair is not set up for your avatar when you build or upload.");
        }
    }
}
#endif
