// Pyrite9 Wheelchair — AFK 모션 시간 상수(2026-11-28 검수 리팩터, docs/review-2026-11-28.md)
//   WcAfkMotion(걷기 끝 감속·AFK_Sit 길이)과 WcAfkLayers(Leave → Back 크로스페이드·사라지기 시간표)에 숫자로 흩어져 있던 것을 옮겼다.
//   값은 그대로이고 전부 const라 컴파일된 코드도 옛 숫자와 같다(계산식은 각 파일에 그대로 둔다)
#if UNITY_EDITOR
namespace Pyrite9.Wheelchair
{
    internal static class WcAfkTiming
    {
        // 걷기 끝 감속(초) — WcAfkMotion 걸음 속도 곡선. 사라지기(FX Fade)는 이 감속이 시작되기 FadeMargin 전에 다 끝낸다(WcAfkLayers)
        public const float WalkDecel = 0.9f, FadeMargin = 0.1f;

        // 1초짜리 앉기 AFK_Sit 길이 = Action 'Leave → Back' 크로스페이드(초)
        public const float BackFade = 1f;

        // 사라지기 — FadeOut 상태 안의 초: 눈 감기 끝(즉시면 이때 한 번에 숨김) · 디졸브 시작 · 디졸브 길이
        public const float CloseT = 0.4f, AlphaT0 = 0.5f, FadeT = 1.5f;
        // 돌아오기 — FadeIn 상태 안의 초: 숨긴 채 기다림 · 디졸브 길이 · 눈 뜨기 시작·끝(디졸브) · 상태 길이
        public const float InHold = 1.0f, InT = 1.0f, InOpen0 = 1.95f, InOpen1 = 2.25f, InLen = 2.3f;
    }
}
#endif
