// Pyrite9 Wheelchair — 빌드 한 번 동안 패스끼리 넘기는 값(2026-11-28 검수 리팩터, docs/review-2026-11-28.md A6·A7)
//   전엔 static(플러그인 Log·heightScaled·menuTarget·leftOut, WheelchairFit 사전 3개, WcPose HeadDrop·ShiftCache)으로 넘겨
//   빌드 시작·끝에 손으로 비워야 했다. 이제 NDMF BuildContext마다 새로(ctx.GetState) — 비울 필요가 없고 다른 빌드와 섞이지 않는다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using nadena.dev.ndmf;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public sealed class WcBuildState
    {
        public static WcBuildState Of(BuildContext ctx) => ctx.GetState<WcBuildState>();

        public readonly StringBuilder Log = new StringBuilder();
        public bool Started;                 // 첫 패스가 머리줄을 썼나

        // 휠체어 일습(WheelchairRoot 마커가 붙은 오브젝트) — 찾은 마커가 살아 있는 동안은 다시 안 찾는다(전엔 패스마다 약 40번).
        //   마커가 여럿이면 하나만 쓰고(켜져 있고 EditorOnly가 아닌 것 먼저, 그다음 계층 순서) 나머지는 Extras → Guard가 첫 패스(MA 전)에서 빌드 사본에서 지운다.
        //   전엔 WARN만 '첫 번째만 쓴다'였고 나머지 일습의 Merge Animator·메뉴·Bone Proxy도 MA가 같이 합쳤다(10-30 검토 1-8, 2026-11-28 검수 3단계)
        Transform holder;
        public Transform Holder(Transform root)
        {
            if (Mark != null) return holder;
            var marks = root.GetComponentsInChildren<WheelchairRoot>(true).OrderBy(m => Live(m.transform) ? 0 : 1).ToArray();   // OrderBy는 안정 정렬
            if (marks.Length > 1) Extras.AddRange(marks.Skip(1));
            holder = marks.Length > 0 ? marks[0].transform : null;
            Mark = marks.Length > 0 ? marks[0] : null;
            return holder;
        }
        static bool Live(Transform t)
        {
            if (!t.gameObject.activeInHierarchy) return false;
            for (var x = t; x != null; x = x.parent) if (x.CompareTag("EditorOnly")) return false;
            return true;
        }
        // 쓰지 않을 나머지 휠체어 일습(Guard가 지우고 비운다)
        public readonly List<WheelchairRoot> Extras = new List<WheelchairRoot>();
        // 인스펙터 설정(마커는 마지막 패스 marker가 지운다 — 그 전까지 유효)
        public WheelchairRoot Mark { get; private set; }

        // fitA: 앉은 클립(MA 전 프리팹 Merge Animator 'On VR' 첫 클립 — MA 뒤엔 일습 안에서 못 찾는다) · 휠체어 배율(기록용)
        public AnimationClip SitClip;
        public float? Scale;
        // fitB: 몸 올림(루트 기준 m, 자동 + 수동) → seat·height·hip 패스
        public float? Raise;
        // pose: 골반 맞춘 자세 클립 → 머리가 기본보다 낮은 양(+ = 낮음) → height 패스 RestLift
        public readonly Dictionary<AnimationClip, float> HeadDrop = new Dictionary<AnimationClip, float>();
        // height·hip: (잎 클립, 올림) → 올린 사본(같은 잎을 트리마다 따로 복제하지 않게)
        public readonly Dictionary<(AnimationClip, float), AnimationClip> ShiftCache = new Dictionary<(AnimationClip, float), AnimationClip>();
        // fall: 변형별 바닥 닿는 시각 → 넘어질 때 표정(WcFallFace)
        public float[,] FallContact;
        // scale: 높이 Scaler를 붙였나 · menu: 메뉴를 놓은 곳(null = menu 패스가 안 끝남) · features: 뺀 기능(WheelchairRoot 필드 이름)
        public bool HeightScaled;
        public string MenuTarget;
        public readonly List<string> LeftOut = new List<string>();
        // bits: 실제로 동기화되는 휠체어 파라미터 비트(MA 뒤 Expression 파라미터에서 셈, 0 = 못 셈)
        public int SyncBits;
        // Guard: 예외로 멈춘 패스(needs로 뒤 패스가 건너뜀) · 기록에 남길 예외 한 줄(영어)
        public readonly HashSet<string> Failed = new HashSet<string>();
        public readonly List<string> Errors = new List<string>();
    }
}
#endif
