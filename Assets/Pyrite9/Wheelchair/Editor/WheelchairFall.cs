// Pyrite9 Wheelchair — 넘어지기 (own-model 9-70 드리프트 B · 9-77 · 9-81 · 9-94 3차 — 휠체어에서 튀어나가 쓰러짐)
//   메뉴 '넘어지기'(Wheelchair/FallArm — 로컬 저장, 기본 끔)를 켜 두면 드리프트 판정이 날 때마다 100% 넘어지고, 몇 초 뒤 저절로 일어난다.
//   FX 'Wheelchair Fall Judge'(본인만 — IsLocal, 드라이버 localOnly)
//       Idle ─드리프트 들어가기 문턱(메뉴 D와 같은 값)·On·FallArm·!AFK·!Fall→ Wait ─WaitSec 동안 드리프트가 이어지면→
//         Crash L|R × F|B[Fall = true, FallDir = 0|1, FallBack = 0|1] ─FallSec + LieSec→ Up[Fall = false, RiseSec + CoolSec 쉼] → Idle
//       Wait에서 드리프트가 풀리면(메뉴 D 나오기 문턱과 같음)·휠체어 끔·토글 끔·AFK면 Idle(취소). Crash에서 휠체어 끔·토글 끔이면 바로 Up
//       방향(9-81, 원심력 = 회전 바깥): |AngularY| > 나오기 문턱이면 회전 방향 × 앞뒤(VelocityZ 부호)의 바깥쪽, 아니면 옆 미끄럼 쪽(VelocityX 부호)
//       앞뒤(9-94): VelocityZ 부호 — Wait는 |VelocityZ| < 나오기 문턱이면 취소되므로 넘어지는 순간 부호가 늘 있다
//         Fall·FallDir·FallBack은 같은 드라이버가 같은 프레임에 쓴다 → 원격도 같은 변형
//   Action 'Wheelchair Sit' — 게이트 G = On ∧ Fall ∧ !AFK
//       Off·'On/Hold A/Hold B <모드>' ─G(전이 목록 맨 앞)→ Fall ─FallSec→ Fall Lie A ↔ Fall Lie B ─!Fall→ Fall Rise ─RiseSec→ Fall Up
//       Fall Up → 'On <모드>'(Off → On 조건 복사 — Off를 거치지 않아 서는 자세로 튀지 않는다), 아무 모드에도 안 맞으면(풀 트래킹 메뉴 모드) UpSec 뒤 Off
//       Fall 쪽 상태 전부: 머리·손·골반·발 Animation(0.5초마다 다시), !On → Fall Out(Off 동작 사본·이동 켬) → 바로 Off.
//       Fall: Pose Space 들어감(지연 FallSec)·이동 끔.  Rise: Pose Space 나감.  Up·Out: 이동 켬(Off엔 없음 — 다른 기믹이 꺼 둔 이동을 풀지 않게, 9-79)
//       Fall·Lie·Rise는 발 IK 끔(굽는 클립에 IK 목표 커브가 없다 — 근육이 바뀌므로 앉기 목표를 쓰면 다리가 앉은 채로 당겨진다)
//   Action 'Wheelchair Fall Arms'(9-94 — 마스크 Wheelchair_ArmsOnly, 기본 weight 0): Sit과 같은 파라미터·같은 시간의 상태
//       Off ─G→ Fall[Layer Control 1/ArmsBlend] → Lie A ↔ Lie B ─!Fall→ Rise → Up[0/ArmsBlend] ─UpSec→ Off,  !On → Out[0/ArmsBlend] ─ArmsBlend→ Off
//       레이어 순서로 'Wheelchair Arms Desktop' 위(생성기가 맨 끝에 붙인다) — 데스크톱 무릎 팔을 Fall 동안 덮는다. Layer Control 인덱스는 빌드 때 이름으로 고친다
//   FX 'Wheelchair Fall'(모두): Off(WC_Root 원래 자세) ─G→ Tilt ─FallSec→ Tilted ─!Fall→ Untilt ─RiseSec→ Off,  !On → Off
//       Untilt(9-96)는 앞뒤 × 좌우 4벌(FX에 FallBack이 있으면) — 9-99부터 앞뒤 같은 곡선(틀만 그대로)
//   FBT 'Wheelchair Follow Hips': Fall이면 Fixed(휠체어 = 아바타 루트 = 바닥).  RearSeat 'Wheelchair Rear Step': Fall이면 발판 끔(탄 사람이 내림)
//       9-106: 둘 다 일어나기가 끝날 때까지 붙잡는다 — Fall Hold ─FallSec→ Fall Lie Hold ─!Fall→ Fall Rise Hold ─RiseSec→ Fixed|Off(Action Sit과 같은 시간),
//         들어가기 On ∧ Fall, 세 Hold에서 !On이면 바로 Fixed|Off. 전엔 Fall = 0이 되자마자 풀려 일어나는 6.5초 내내 휠체어가 걷는 골반에 붙었다(VR·FBT)
//   AFK 모션(WcAfkLayers): 넘어진 동안엔 안 들어간다(누운 채 그대로)
//   FX 'Wheelchair Fall Face'(9-104 WcFallFace — fall 패스가 Bake 뒤에 붙임): 넘어질 때 놀람 → 아픔, 일어날 때 힘줌 → 숨 → 안도. 닿는 시각은 Bake가 몸 클립에서 재서 out contact로 돌려준다(→ WcBuildState.FallContact)
//   상태·전이·레이어·메뉴는 개발 도구(Assets/_DistCheck 메뉴 F)가 배포판 컨트롤러에 넣는다. 프리팹엔 자리 클립(앉기 그대로·WC_Root 원래 자세)만 있어
//   빌드 패스 'fall'(seat 다음)이 굽지 않으면 넘어지지 않고 앉은 채로 있을 뿐이다.
//
//   Bake(9-94) — 휠체어와 몸의 궤적이 둘로 갈린다
//     휠체어: 피벗 = 넘어지는 쪽 뒷바퀴 접지점(fitB가 바퀴를 옮긴 뒤, 바깥으로 PivotOut), 축 = 모델 앞(z). 각도 곡선 ChairDeg(버팀 → 멈칫 → 넘어감 → 반동).
//       WC_Root localPosition·localRotation(부모 = WheelChairArmature). FX는 좌우 두 벌(FallDir 트리) — 앞뒤는 같은 곡선
//     몸: 아바타 루트 기준 RootT/RootQ(단위 = humanScale) + 근육값. 네 변형 = 넘어지는 쪽(FallDir) × 이동 방향(FallBack)
//       앞: 버팀(의자와 같이 기움) → 이탈(엉덩이가 뜸, 다리 폄) → 비행(앞 바깥 대각선 포물선, 머리부터) → 충돌(짚기·반동) → 정착(미끄러지며 옆으로 누움)
//       뒤(9-99 옆 뒤로 떨어짐): 의자와 같이 기욺(상체 젖힘) → 엉덩이가 넘어지는 쪽 바퀴·팔걸이 위로 빠짐 → 바퀴 너머 뒤 바깥 대각선으로 떨어져
//           넘어지는 쪽 어깨·등부터 닿음 → 반동 → 뒤 바깥으로 미끄러지며 옆 누움(등받이는 넘지 않는다)
//       근육은 열쇠 자세(아래 D 배열 — 앉기 클립에서 더할 각도)를 시각마다 두고 ClampedAuto 곡선으로 잇는다. 팔은 같은 값으로 팔 레이어 클립을 따로
//       누운 자세(Lie): 몸통 바닥 맞춤 → 두 팔을 목표점으로 풂(아래 손 = 머리 앞 바닥, 위 손 = 가슴 앞 바닥, 9-97) → 팔다리까지 바닥 맞춤(부위마다 두께)
//         → 끝 자세가 넘어진 의자와 LieClear보다 가까우면 머리 쪽으로 PushStep씩 밀어냄
//       9-97 바닥 — ① 열쇠 자세마다 바닥 아래로 간 팔다리를 근육 최소 변경으로 바로잡음(Rescue) ② 프레임마다 가장 깊은 부위만큼 루트를 올림(FloorGuard)
//         ③ 검사는 몸 클립 + 팔 레이어 클립(팔 덮어씀)을 합친 클립으로 몸통·다리(무릎·발목·발끝)·팔(팔꿈치·손목·손가락) 여유를 잰다
//       통과 검사: 몸 궤적(골반·머리·무릎)이 바퀴·등받이·발판(뒤는 + 팔걸이)과 떨어진 최소 거리를 로그에, PassWarn보다 가까우면 WARN.
//       앞 비행·뒤 떨어짐 궤적은 후보(바깥 부풂·솟음·앞당김)를 실제처럼 굽고 통과 최소로 고른다(ChooseFlight)
//     상태 모션 = 2단 1D 트리 — 바깥 FallBack[앞 @0, 뒤 @1], 안 FallDir[왼 @0, 오른 @1](자세 비트와 같은 Bool → Float).
//       컨트롤러에 FallBack이 없으면 앞만, FallDir가 없으면 왼쪽만(옛 생성기). 같은 상태의 잎은 길이가 같다 → FixTimes 그대로
//     일어나기(Rise, 9-100 팝업 점프로 일어나 천천히 세우기 — RiseSec 6.5초(9-99 3차 4.5, 1·2차 4.0), 네 변형 같은 길이). 굽는 곳은 RiseClips 하나
//       옆 누움 → 엎드림(팔굽혀펴기 아래) → 엎드려뻗침 → 팝업(손으로 밀며 튀어 두 발을 손 뒤로 — 공중, 손은 바닥) → 앞으로 숙인 웅크림 착지(손은 무릎 쪽)
//           → 숙임을 골반 오름과 같이 펴며 일어섬 → 숨 고름
//           → 걸어서 넘어진 의자 앞-바깥 → 무릎·허리 굽혀 위쪽 팔걸이를 잡고 천천히 들어 올림(한 걸음 따라 들어감) → 30°에서 놓으면 스스로 서며 반대쪽 4° 갔다 쿵
//           → 돌아서서 좌석 앞에 등지고 섬 → 팔걸이 짚고 천천히 앉음 → 털썩
//       선 자세는 다리를 절대값으로 펴고(StandBase), 팔다리 끝은 열쇠마다 목표점으로 푼다(Reach — 디딘 발·무릎·잡는 곳·팔걸이·내린 팔).
//       의자 각도 곡선 RiseDeg(앞뒤 같음). 통과(구간별)·바닥·손 ↔ 잡는 곳·디딘 발 미끄러짐·좌석 앞 모서리 검사 CheckRise
//
//   파일(2026-11-28 검수 리팩터 — partial로 나눔, 빌드 결과 같음): 여기 = 상수·열쇠 자세·FixTimes·Bake 진입 · WheelchairFallRig(Rig·부품·근육·Sample·MakeClip)
//     · WheelchairFallPoser(팔다리 풀기) · WheelchairFallFlight(누움·비행·바닥 지킴·몸 궤적·검사) · WheelchairFallRise(일어나기 상수·풀이·검사) · WheelchairFallRiseBuilder(일어나기 굽기)
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static partial class WcFall
    {
        public const string SitLayer = "Wheelchair Sit";
        public const string ArmsLayer = "Wheelchair Fall Arms";   // Action, 마스크 Wheelchair_ArmsOnly, 기본 weight 0(9-94)
        public const string FxLayer = "Wheelchair Fall";
        public const string JudgeLayer = "Wheelchair Fall Judge";
        // Action 상태 — 이름이 전부 'Fall'로 시작(개발 도구가 이 접두로 걷어낸다). 'Hold A ' 접두가 아니라 AFK 패스(PauseHoldLoop)가 건드리지 않는다
        //   팔 레이어도 같은 이름(+ Off)
        public const string StatePrefix = "Fall";
        public const string SFall = "Fall", SLieA = "Fall Lie A", SLieB = "Fall Lie B", SRise = "Fall Rise", SUp = "Fall Up";
        public const string SOut = "Fall Out";   // 넘어진 채 휠체어 끔(!On) — Off 동작 사본 + 이동 켬, 바로 Off(9-79). 굽기 대상 아님(빈 상태)
        public const string SOff = "Off";
        // FX 'Wheelchair Fall' 상태
        public const string TOff = "Off", TTilt = "Tilt", TTilted = "Tilted", TUntilt = "Untilt";
        // FX 'Wheelchair Fall Judge' 상태
        public const string JIdle = "Idle", JWait = "Wait", JUp = "Up";
        public static string JCrash(int dir, int back) => "Crash " + (dir == 0 ? "L" : "R") + (back == 0 ? " F" : " B");   // 9-94: 4개
        // FBT 'Wheelchair Follow Hips'·RearSeat 'Wheelchair Rear Step' 붙잡기 상태(9-106 — 이름이 'Fall' 접두, 생성기가 이 접두로 걷어낸다). 빌드 땐 FX에 합쳐져 있다
        public const string FollowLayer = "Wheelchair Follow Hips", RearLayer = "Wheelchair Rear Step";
        public const string HFall = "Fall Hold", HLie = "Fall Lie Hold", HRise = "Fall Rise Hold";
        public const string FollowFixed = "Fixed", RearOff = "Off";   // Rise Hold가 끝나고 돌아가는 상태
        public const string TreePrefix = "WC_Fall Dir ";       // 빌드 때 만드는 FallDir 1D 트리 이름 앞
        public const string BackTreePrefix = "WC_Fall Back ";  // 빌드 때 만드는 FallBack 1D 트리 이름 앞(바깥)

        public const float WaitSec = 1.0f;     // 드리프트 문턱에 이만큼 계속 걸려 있어야 넘어진다(9-81 — 바로 넘어지지 않게)
        // AngularY 부호: true = 양수가 오른쪽(위에서 볼 때 시계 방향) 회전. Unity 왼손 좌표계에서 +Y 회전은 +Z(앞)를 +X(오른쪽)로 돌린다 —
        //   VRChat 문서는 'Angular velocity on the Y axis'라고만 해서 같은 규약인지 확인 필요. 반대로 넘어지면 false로 바꾸고 메뉴 F
        public static readonly bool AngularYRightPositive = true;   // readonly — const면 분기 한쪽이 '닿지 않는 코드' 경고
        public const float AngleDeg = 80f;     // 90°면 핸드림이 바닥 아래로 들어간다(9-70)
        public const float FallSec = 1.4f;     // 넘어지는 시간(9-94 — 0.6 → 1.4, 앞뒤 공통)
        public const float PoseSpaceDelay = 1.3f;   // Fall 상태 Pose Space 지연 — FallSec보다 확실히 짧게(지연 전에 상태를 나가면 실행 안 됨, 9-92). 앞·뒤 0.95초 반동 끝 뒤
        public const float LieSec = 3.0f;      // 다 넘어진 뒤 누워 있는 시간 → 판정 레이어가 Fall을 끈다
        public const float LieLoopSec = 0.5f;  // Fall Lie A ↔ B 다시 들어가기 간격(트래킹 Animation 다시 걸기, Hold A ↔ B와 같은 꼴)
        public const float RiseSec = 6.5f;     // 일어나는 시간(9-100 팝업 점프로 일어나 천천히 세우기 — 9-99 3차 4.5, 1·2차 4.0, 9-96은 3.5). 판정 Up 시간(RiseSec + CoolSec = 7.5)은 생성기 F가 판정 레이어에 굽는다
        public const float CoolSec = 1.0f;     // 다 일어난 뒤 다시 넘어질 수 있을 때까지
        public const float UpSec = 0.5f;       // Fall Up에서 맞는 모드가 없을 때 Off로 가기까지
        public const float ArmsBlend = 0.25f;  // 팔 레이어 weight 올림·내림(초) — 앉기 상태 사이 전이와 같은 길이
        public const float PivotOut = 0.015f;  // 피벗을 바퀴 허브 x에서 바깥으로(설계 m — 타이어 폭 절반쯤)
        public const int SampleRate = 60;      // 루트·휠체어 키 간격(초당) — 반동(0.1초)을 담으려고 30 → 60
        const int CheckRate = 30;              // 통과·바닥 검사 샘플(초당)

        // ---------------------------------------------------------------- 휠체어 각도 곡선(9-94 1절 '휠체어' 열)
        //   (구간 끝 시각 s, 각도 °, 구간 모양) — 0초 0°에서 시작. 마지막 값 = AngleDeg
        //   명세 표의 '0.40초 45°'는 쓰지 않았다: 0.32초 멈칫 뒤 가속해 0.75초에 80°로 닿으면서 0.40초에 45°를 지나려면 그 뒤에 감속해야 한다.
        //   넘어지는 의자는 계속 빨라지므로 멈칫 → 한 번의 가속(u²)으로 0.75초 80°(0.40초 약 23°, 0.59초 약 45°) — 몸 이탈 시각(0.40)은 명세대로
        enum Ease { Lin, In, Out, S }
        static readonly (float t, float deg, Ease e)[] ChairKeys =
        {
            (0.25f, 20f, Ease.Out),       // 버팀 — 바깥 바퀴로 들려 20°에서 멈칫
            (0.32f, 21f, Ease.Lin),       //   멈칫(거의 멈춤)
            (0.75f, AngleDeg, Ease.In),   // 넘어감 — 가속, 0.75초에 바닥
            (0.83f, 72f, Ease.Out),       // 반동 80 → 72
            (0.93f, AngleDeg, Ease.In),   //   → 80
        };

        public static float ChairDeg(float t)
        {
            float t0 = 0f, v0 = 0f;
            foreach (var k in ChairKeys)
            {
                if (t <= k.t) return Mathf.Lerp(v0, k.deg, Shape(k.e, (t - t0) / Mathf.Max(1e-4f, k.t - t0)));
                t0 = k.t; v0 = k.deg;
            }
            return v0;
        }

        static float Shape(Ease e, float u)
        {
            u = Mathf.Clamp01(u);
            switch (e)
            {
                case Ease.In: return u * u;
                case Ease.Out: return 1f - (1f - u) * (1f - u);
                case Ease.S: return WcAnim.EaseS(u);
                default: return u;
            }
        }

        // ---------------------------------------------------------------- 몸 궤적 상수(9-94 1절 '몸' 열). 길이 단위 hs = humanScale(RootT 단위 — 서 있는 몸 중심 높이쯤, 성인 약 1)
        //   명세에 숫자가 없는 값은 전부 여기 — 근거는 줄마다. 확인은 빌드 로그 fall: 줄(바닥 맞춤·끝 자세 여유·통과 최소 거리)과 렌더
        // 앞(FallBack 0) — 시각(초)
        public const float LiftStart = 0.25f;   // 버팀 끝 = 엉덩이가 뜨기 시작
        public const float Detach = 0.40f;      // 이탈 끝 = 의자에서 떨어져 비행 시작
        public const float Land = 0.75f;        // 손 짚기(의자도 이때 바닥) — 명세 '비행 ~0.75'
        public const float Settle = 0.95f;      // 충돌 끝 → 정착(미끄러짐)
        public const float LiftUp = 0.06f, LiftFwd = 0.04f;   // 이탈 동안 의자 기준 위·앞으로(hs) — 엉덩이가 좌석에서 뜨는 만큼(성인 약 6·4 cm)
        public const float FlyApex = 0.10f;     // 비행 포물선이 직선보다 솟는 높이(hs) — 튀어나가는 느낌. 크면 '점프'처럼 보임
        public const float LandAbove = 0.10f;   // 손 짚는 순간 몸 중심이 누운 높이보다(hs) — 손·어깨가 먼저 닿고 몸이 내려앉음
        public const float Squash = 0.02f, Rebound = 0.025f;   // 충돌: 누운 높이보다 내려갔다(0.85초) 올라옴(0.90초) — 명세 '작은 반동'
        public const float Slide1 = 0.08f, Slide2 = 0.06f;     // 충돌·정착 동안 머리 쪽으로 미끄러지는 거리(hs) — '조금 미끄러지며'
        public const float LieYawF = 25f;       // 누운 머리 방향: 앞에서 바깥으로(°) — '앞 바깥 대각선'. 크면 발이 발판·앞바퀴 쪽에 걸린다(설계 치수로 어림)
        public const float LieDistF = 1.0f;     // 누운 몸 중심 ~ 좌석 중앙(수평, hs) — '약 1 m'. 끝 자세가 의자와 닿으면 PushStep씩 더 멀리
        // 뒤(FallBack 1) — 9-99 옆 뒤로 떨어짐. 9-95의 '등받이 너머로 굴러 나옴'은 의자가 옆으로 쓰러지는데 몸만 뒤로 날아가 두 궤적이 따로 놀았다(관리자 렌더 검토)
        //   의자와 같이 기욺(상체는 근육으로 젖힘) → 엉덩이가 넘어지는 쪽 바퀴·팔걸이 위로 빠짐(의자 기준, 위 먼저 → 바깥) → 바퀴 너머 뒤 바깥 대각선으로 떨어짐
        //   → 넘어지는 쪽 어깨·등부터 닿음 → 반동 → 뒤 바깥으로 조금 미끄러지며 옆 누움
        public const float BSlip = 0.55f;       // 엉덩이가 바퀴 위(의자 기준)까지 빠짐 = 떨어지기 시작(명세 '기욺 ~0.55')
        public const float BLand = 0.80f;       // 넘어지는 쪽 어깨·등이 바닥에(명세 '떨어짐 ~0.80')
        public const float BSettle = 0.95f;     // 반동 끝 → 미끄러짐·정착(앞 Settle과 같은 시각)
        public const float BRimClear = 0.12f;   // 빠질 때 골반 관절이 넘어지는 쪽 바퀴 위끝·팔걸이 윗면 중 높은 것보다 위(hs) — 엉덩이 살 두께 + 여유(9-99 1차 0.10 — 무릎 ↔ 팔걸이)
        public const float BRimOut = 0.03f;     // 빠진 골반 = 바퀴 가운데 면보다 바깥(hs)
        public const float BRimBack = 0.04f;    // 빠지는 동안 의자 기준 뒤로(hs) — 뒤로 가던 관성
        public const float BRecline = 20f;      // 빠지는 동안 몸을 뒤로 젖힘(°, 의자 기준 — 가속하며) — '몸은 이동 방향(뒤)으로 비스듬히'. 처음엔 근육으로만 젖혀 등받이를 뚫지 않게
        public const float BFlyApex = 0.04f;    // 떨어지는 포물선 솟음 기본(hs) — 튀어나가는 앞 변형(FlyApex 0.10)보다 작게. 후보 고르기가 더한다
        public const float BLandAbove = 0.06f;  // 닿는 순간 몸 중심이 누운 높이보다(hs)
        public const float BLandRoll = 30f;     // 닿는 순간 등을 바닥 쪽으로 돌림(°) — '넘어지는 쪽 어깨·등이 먼저', 반동 동안 옆 누움(LieRot)으로
        public const float LieYawB = 45f;       // 누운 머리 방향: 뒤에서 바깥으로(°) — '머리 = 뒤 바깥 대각선, 발 = 의자 쪽(앞 안)'(9-95 50°)
        public const float LieDistB = 1.1f;     // 누운 몸 중심 ~ 좌석 중앙(수평, hs) — 넘어지는 쪽 바퀴 바깥·의자 뒤끝보다 조금 뒤(9-95 1.2). 넘어진 의자와 가까우면 PushStep씩 머리 쪽으로
        public const float BCheckFrom = 0.35f;  // 뒤 변형 통과 검사 시작 — 빠짐(LiftStart 0.25)을 시작해 골반이 좌석에서 뜬 뒤(빠짐 약 1/3, 위로 약 40%). 앉은 자세는 등받이에 닿아 있는 게 정상이라
                                                //   그 전은 뺀다(9-95는 1.05 — 굴러 나오기 전까지 몸이 의자에 붙어 있었다). 부품에 팔걸이 더함(좌석 뺌) — 바퀴·팔걸이 위를 지나는 동안도 문턱 PassWarn 그대로
        // 공통
        public const float LieRollDeg = 15f;    // 옆 누움에서 가슴을 바닥 쪽으로(°) — 딱 옆보다 안정된 자세(회복 자세 쪽)
        public const float FloorMargin = 0.07f; // 바닥 두께 — 몸통 관절(어깨·위팔·골반·머리) 중심이 바닥 위(hs). 어깨 살 두께쯤(성인 약 7 cm)
        // 9-97: 팔다리 끝도 바닥 위에. 관절 중심에서 살 겉까지(hs, 성인 어림) — 이만큼 바닥 위면 살이 바닥에 닿은 것. 바닥 맞춤·팔다리 바로잡기·바닥 지킴·검사가 같이 쓴다
        public const float KneeMargin = 0.05f;    // 무릎(LowerLeg) — 무릎 폭 절반(9-95는 몸통과 같은 0.07)
        public const float FootMargin = 0.04f;    // 발목(Foot) — 옆으로 누운 복사뼈·발뒤꿈치 살
        public const float ToesMargin = 0.015f;   // 발가락 뿌리(Toes) — 발 두께 절반
        public const float ElbowMargin = 0.03f;   // 팔꿈치(LowerArm)
        public const float HandMargin = 0.02f;    // 손목(Hand) — 손목 두께 절반
        public const float KnuckleMargin = 0.015f;   // 가운데 손가락 뿌리(MiddleProximal, 있으면) — 손바닥 두께 절반
        public const float FloorTol = 0.01f;      // 검사 WARN: 여유(관절 높이 − 두께)가 −FloorTol(hs)보다 작으면 = 살이 1 cm 넘게 바닥에 묻힘.
                                                  //   0이 아닌 까닭: 두께가 어림이고, 바닥 지킴(초당 60)과 검사(30) 사이 근육 곡선 보간이 몇 mm 흔들린다
        public const float LiftWarn = 0.05f;      // 바닥 지킴이 몸을 이보다 많이 올리면(공중 구간 밖) WARN — 자세가 바닥을 뚫어 몸이 떠 보이는 것
        public const float GuardWin = 0.10f;      // 바닥 지킴 올림을 앞뒤로 펴는 창(초) — 한두 프레임만 튀지 않게(삼각 창 — 올림 속도 ≤ 최대 올림 / 창)
        public const float TorsoR = 0.09f;        // 누운 팔 풀기: 팔꿈치·손이 척추(골반 → 머리 선분)에서 이보다 가까우면 몸통을 뚫은 것(hs, 가슴 두께 절반)
        public const float LieHandFwdN = 0.20f;   // 누운 아래쪽 손 목표 = 머리에서 몸 앞으로(hs), 바닥 — '머리 앞'(회복 자세)
        public const float LieHandFwdF = 0.22f, LieHandDownF = 0.10f;   // 누운 위쪽 손 목표 = 어깨 가운데에서 몸 앞으로·발 쪽으로(hs), 바닥 — '가슴 앞'
        public const float LandPitch = 10f;       // 앞 변형 착지(Land) 때 머리가 골반보다 낮게(°) — 9-94 '머리부터'. 9-97: 0.75초에 몸이 70%만 누워 발이 바닥 아래로 들어갔다
        public const float LieClear = 0.10f;    // 끝 자세 관절(골반·머리·무릎·발) 중심이 넘어진 의자 표면에서(hs) — 다리 두께 절반 + 여유
        public const float PushStep = 0.10f;    // 끝 자세가 의자와 가까우면 머리 쪽으로 이만큼씩(hs)
        public const int PushMax = 10;          //   최대 횟수(= +1.0 hs). 그래도 모자라면 WARN
        public const float PassWarn = 0.06f;    // 통과 검사 문턱(hs) — 관절 중심이 바퀴·등받이·발판 표면에 이보다 가까우면 WARN
        public const float FitTolerance = 0.0005f;   // 바닥 맞춤 수렴(m)
        // 휠체어 치수(Source/blender/build_wheelchair.py, 배율 1 모델 단위) — 통과 검사용. 바퀴 반지름·좌석은 WheelchairFit 상수
        const float BackY0 = 0.48f, BackZ0 = -0.10f, BackY1 = 0.97f, BackZ1 = -0.215f;   // 등받이 판(좌석 뒤끝 → 손잡이 끝을 한 판으로 어림)
        const float RailX = 0.165f;             // RAIL_X — WC_Side_L/R가 없을 때
        const float TireHalf = 0.02f;           // 타이어 반폭
        const float PlateR = 0.05f;             // 발판 반폭(PLATE_X 0.025~0.125)

        // ---------------------------------------------------------------- 열쇠 자세(9-94 0절 '자세 값')
        //   값 = 앉기 클립(On VR 첫 클립)에서 더할 각도(°), Unity 기본 근육 범위로 정규값으로(WheelchairPoseBuild와 같은 규칙·부호 — 그 파일 머리말).
        //   "N …" = 넘어지는(바닥) 쪽 팔다리, "F …" = 위쪽. 몸통·머리의 'Left-Right' 근육 값은 왼쪽으로 넘어질 때(− = 바닥 쪽) — 오른쪽이면 부호를 뒤집는다.
        //   (확인 필요 — 렌더) 팔은 스윙 근육이라 각도 합이 직관과 다를 수 있다
        public readonly struct D
        {
            public readonly string m; public readonly float deg;
            public D(string m, float deg) { this.m = m; this.deg = deg; }
        }

        // 버팀(0.25) — 앞·뒤 공통: 바닥 쪽 팔이 바닥으로 움찔(벌림), 고개는 버팀
        static readonly D[] PBrace =
        {
            new D("N Arm Down-Up", 29f), new D("N Arm Front-Back", -27f), new D("N Forearm Stretch", 20f),
            new D("F Arm Down-Up", 9f), new D("F Arm Front-Back", -27f), new D("Head Tilt Left-Right", 8f),
        };
        // 앞 이탈(0.40) — 다리가 발판에서 빠지며 펴짐(허벅지 −74° → −45°, 무릎 80° → 45° 굽힘), 몸이 앞으로, 팔 앞으로 뻗기 시작
        static readonly D[] PLaunch =
        {
            new D("N Upper Leg Front-Back", 29f), new D("F Upper Leg Front-Back", 29f), new D("N Lower Leg Stretch", 35f), new D("F Lower Leg Stretch", 35f),
            new D("Spine Front-Back", -10f),
            new D("N Arm Down-Up", 34f), new D("N Arm Front-Back", -57f), new D("N Forearm Stretch", 20f),
            new D("F Arm Down-Up", 19f), new D("F Arm Front-Back", -47f), new D("F Forearm Stretch", 10f),
        };
        // 앞 비행(0.75) — 몸이 펴짐(허벅지 굽힘 15°, 무릎 20°), 고개 들어 앞, 바닥 쪽 손 앞으로(손목 젖힘)
        static readonly D[] PFly =
        {
            new D("N Upper Leg Front-Back", 89f), new D("F Upper Leg Front-Back", 80f), new D("N Lower Leg Stretch", 60f), new D("F Lower Leg Stretch", 60f),
            new D("Neck Nod Down-Up", 10f), new D("Head Nod Down-Up", 10f),
            new D("N Arm Down-Up", 59f), new D("N Arm Front-Back", -107f), new D("N Forearm Stretch", 35f), new D("N Hand Down-Up", -60f),
            new D("F Arm Down-Up", 49f), new D("F Arm Front-Back", -87f), new D("F Forearm Stretch", 20f),
        };
        // 앞 짚기(0.85) — 다리는 아직 비행(늦게 떨어짐), 바닥 쪽 손 짚기, 위쪽 팔 머리 쪽
        static readonly D[] PContact =
        {
            new D("N Upper Leg Front-Back", 89f), new D("F Upper Leg Front-Back", 80f), new D("N Lower Leg Stretch", 60f), new D("F Lower Leg Stretch", 60f),
            new D("Spine Front-Back", -5f), new D("Neck Nod Down-Up", 10f), new D("Head Nod Down-Up", 5f),
            new D("N Arm Down-Up", 54f), new D("N Arm Front-Back", -97f), new D("N Forearm Stretch", 10f), new D("N Hand Down-Up", -80f),
            new D("F Arm Down-Up", 69f), new D("F Arm Front-Back", -77f), new D("F Forearm Stretch", -80f),
        };
        // 앞 충돌(0.95) — 어깨·골반 착지, 다리·머리 떨어짐, 바닥 쪽 팔꿈치가 받음
        static readonly D[] PImpact =
        {
            new D("N Upper Leg Front-Back", 85f), new D("F Upper Leg Front-Back", 60f), new D("N Lower Leg Stretch", 55f), new D("F Lower Leg Stretch", 35f),
            new D("Spine Front-Back", -8f), new D("Neck Nod Down-Up", -5f), new D("Head Nod Down-Up", -5f),
            new D("N Arm Down-Up", 54f), new D("N Arm Front-Back", -97f), new D("N Forearm Stretch", -10f), new D("N Hand Down-Up", -80f),
            new D("F Arm Down-Up", 69f), new D("F Arm Front-Back", -77f), new D("F Forearm Stretch", -80f),
        };
        // 뒤 버팀(0.25, 9-99) — 버팀 + 뒤로 가던 관성으로 상체를 등받이 쪽으로 젖힘(Spine·Chest Front-Back + = 젖힘), 턱 당김
        static readonly D[] PBraceB = PBrace.Concat(new[]
        {
            new D("Spine Front-Back", 6f), new D("Chest Front-Back", 4f), new D("Neck Nod Down-Up", -10f),
        }).ToArray();
        // 뒤 빠짐(0.55) — 엉덩이가 바퀴 위로 빠지며 무릎을 당겨 올림(허벅지 −12/−10 더 굽힘 — 무릎이 넘어지는 쪽 팔걸이 위로 지나게. 9-99 1차는 +15/+10 폄이라
        //   무릎이 내려가 팔걸이에 0.038(Milfy, 문턱 0.045) @0.43), 정강이는 조금 폄(+20), 상체 젖힘. 바닥 쪽 팔은 뒤 아래로 뻗음(Arm Front-Back + = 뒤), 위쪽 팔은 머리 쪽으로
        static readonly D[] PSlipB =
        {
            new D("N Upper Leg Front-Back", -12f), new D("F Upper Leg Front-Back", -10f), new D("N Lower Leg Stretch", 20f), new D("F Lower Leg Stretch", 20f),
            new D("Spine Front-Back", 10f), new D("Chest Front-Back", 5f), new D("Neck Nod Down-Up", -15f), new D("Head Tilt Left-Right", 8f),
            new D("N Arm Down-Up", 30f), new D("N Arm Front-Back", 35f), new D("N Forearm Stretch", 30f),
            new D("F Arm Down-Up", 50f), new D("F Arm Front-Back", -50f), new D("F Forearm Stretch", -50f),
        };
        // 뒤 닿음(0.80) — 웅크려 어깨·등으로 받음, 다리는 관성으로 들림(허벅지 −15/−20 굽힘·무릎 +25 폄), 바닥 쪽 손 짚기(손목 젖힘), 위쪽 팔 머리 감싸기(팔꿈치 140°)
        static readonly D[] PLandB =
        {
            new D("N Upper Leg Front-Back", -15f), new D("F Upper Leg Front-Back", -20f), new D("N Lower Leg Stretch", 25f), new D("F Lower Leg Stretch", 25f),
            new D("Spine Front-Back", -8f), new D("Chest Front-Back", -5f), new D("Neck Nod Down-Up", -15f), new D("Head Nod Down-Up", -10f),
            new D("N Arm Down-Up", 60f), new D("N Arm Front-Back", 20f), new D("N Forearm Stretch", 20f), new D("N Hand Down-Up", -60f),
            new D("F Arm Down-Up", 89f), new D("F Arm Front-Back", -67f), new D("F Forearm Stretch", -100f),
        };
        // 뒤 반동 끝(0.95) — 다리가 늦게 떨어짐, 바닥 쪽 팔꿈치로 받음, 위쪽 팔은 감싼 채
        static readonly D[] PImpactB =
        {
            new D("N Upper Leg Front-Back", 5f), new D("F Upper Leg Front-Back", -5f), new D("N Lower Leg Stretch", 25f), new D("F Lower Leg Stretch", 20f),
            new D("Spine Front-Back", -8f), new D("Neck Nod Down-Up", -10f), new D("Head Nod Down-Up", -5f),
            new D("N Arm Down-Up", 54f), new D("N Forearm Stretch", -10f), new D("N Hand Down-Up", -60f),
            new D("F Arm Down-Up", 89f), new D("F Arm Front-Back", -67f), new D("F Forearm Stretch", -100f),
        };
        // 누운 자세(넘어지기 끝 = 일어나기 시작, 9-94 0절). 옆으로 누움 — 바닥 쪽 다리 굽힘 25°·무릎 30°, 위쪽 다리 굽힘 55°·무릎 50°(살짝 앞으로 모음),
        //   몸통 조금 웅크림, 머리는 바닥 쪽으로 기울여 바닥 쪽 팔 위에. 바닥 쪽 팔은 머리 위 앞으로 뻗음, 위쪽 팔은 가슴 앞에
        public static readonly D[] Lie =
        {
            new D("N Upper Leg Front-Back", 79f), new D("F Upper Leg Front-Back", 49f), new D("F Upper Leg In-Out", -5f),
            new D("N Lower Leg Stretch", 50f), new D("F Lower Leg Stretch", 30f),
            new D("Spine Front-Back", -8f), new D("Chest Front-Back", -5f), new D("Neck Tilt Left-Right", -8f), new D("Head Nod Down-Up", -5f),
            new D("N Arm Down-Up", 79f), new D("N Arm Front-Back", -67f), new D("N Forearm Stretch", 30f), new D("N Hand Down-Up", -30f),
            new D("F Arm Down-Up", -11f), new D("F Arm Front-Back", -97f), new D("F Forearm Stretch", -20f),
        };

        static readonly D[] PNone = new D[0];

        // 변형별 근육 열쇠(시각, 자세). 끝 시각 = FallSec, 끝 자세 = Lie
        static (float t, D[] d)[] MuscleKeys(int back) => back == 0
            ? new[] { (0f, PNone), (LiftStart, PBrace), (Detach, PLaunch), (Land, PFly), (0.85f, PContact), (Settle, PImpact), (FallSec, Lie) }
            : new[] { (0f, PNone), (LiftStart, PBraceB), (BSlip, PSlipB), (BLand, PLandB), (BSettle, PImpactB), (FallSec, Lie) };

        // 공중 구간(바닥 지킴이 올려도 '들림' WARN을 안 내는 구간) — 앞 이탈 ~ 충돌 끝, 뒤 빠짐 ~ 반동 끝
        static (float a0, float a1) Air(int b) => b == 0 ? (Detach, Settle) : (BSlip, BSettle);

        // ---------------------------------------------------------------- 전이 시간(exit time은 정규화라 클립 길이에 맞춰 다시 쓴다 — 개발 도구·빌드 패스가 같이 쓴다)
        public static int FixTimes(AnimatorController action, AnimatorController fx)
        {
            int n = 0;
            var sit = action != null ? action.layers.FirstOrDefault(l => l.name == SitLayer) : null;
            if (sit != null)
            {
                var sm = sit.stateMachine;
                n += SetExit(sm, SFall, SLieA, FallSec);
                n += SetExit(sm, SLieA, SLieB, LieLoopSec);
                n += SetExit(sm, SLieB, SLieA, LieLoopSec);
                n += SetExit(sm, SRise, SUp, RiseSec);
                n += SetExit(sm, SUp, SOff, UpSec);
            }
            var arms = action != null ? action.layers.FirstOrDefault(l => l.name == ArmsLayer) : null;
            if (arms != null)
            {
                var sm = arms.stateMachine;
                n += SetExit(sm, SFall, SLieA, FallSec);
                n += SetExit(sm, SLieA, SLieB, LieLoopSec);
                n += SetExit(sm, SLieB, SLieA, LieLoopSec);
                n += SetExit(sm, SRise, SUp, RiseSec);
                n += SetExit(sm, SUp, SOff, UpSec);
                n += SetExit(sm, SOut, SOff, ArmsBlend);   // weight가 0이 된 뒤 Off(빈 상태)
            }
            var fl = fx != null ? fx.layers.FirstOrDefault(l => l.name == FxLayer) : null;
            if (fl != null)
            {
                n += SetExit(fl.stateMachine, TTilt, TTilted, FallSec);
                n += SetExit(fl.stateMachine, TUntilt, TOff, RiseSec);
            }
            // 9-106 붙잡기 — 개발 도구는 FBT·RearSeat 컨트롤러를 fx 자리로 넘기고, 빌드 패스는 두 레이어가 합쳐진 FX를 넘긴다
            foreach (var (layer, back) in new[] { (FollowLayer, FollowFixed), (RearLayer, RearOff) })
            {
                var hl = fx != null ? fx.layers.FirstOrDefault(l => l.name == layer) : null;
                if (hl == null) continue;
                n += SetExit(hl.stateMachine, HFall, HLie, FallSec);
                n += SetExit(hl.stateMachine, HRise, back, RiseSec);
            }
            return n;
        }

        static int SetExit(AnimatorStateMachine sm, string from, string to, float sec)
        {
            var s = State(sm, from);
            if (s == null) return 0;
            float len = Mathf.Max(1e-3f, ClipLength(s.motion));
            int n = 0;
            foreach (var t in s.transitions.Where(t => t.hasExitTime && t.destinationState != null && t.destinationState.name == to))
            {
                t.exitTime = sec / len; EditorUtility.SetDirty(t); n++;
            }
            return n;
        }

        public static AnimatorState State(AnimatorStateMachine sm, string name) =>
            sm.states.Select(c => c.state).FirstOrDefault(s => s.name == name);

        static float ClipLength(Motion m) { var c = WcPose.FirstClip(m); return c != null ? c.length : 0f; }

        // 팔 레이어 Animator Layer Control(자기 레이어 weight 올림·내림) 인덱스를 빌드 Action 안 실제 위치로 — WcPose.FixSwingLayerControl과 같은 규칙.
        //   굽기(Bake)가 빠져도 해야 하므로 fall 패스가 Bake 앞에서 따로 부른다
        public static int FixArmsLayerControl(AnimatorController action, System.Func<Object, bool> writable, StringBuilder log)
        {
            int idx = System.Array.FindIndex(action.layers, l => l.name == ArmsLayer);
            if (idx < 0) { log.AppendLine($"fall: '{ArmsLayer}' 레이어 없음(옛 생성기) — 팔은 아래 레이어"); return 0; }
            int n = 0, same = 0, skipped = 0;
            foreach (var cs in action.layers[idx].stateMachine.states)
                foreach (var b in cs.state.behaviours.OfType<VRC.SDK3.Avatars.Components.VRCAnimatorLayerControl>())
                {
                    if (b.playable != VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.Action) continue;
                    if (b.layer == idx) { same++; continue; }
                    if (!writable(b)) { skipped++; continue; }
                    b.layer = idx; EditorUtility.SetDirty(b); n++;
                }
            log.AppendLine($"fall: '{ArmsLayer}' = Action 레이어 #{idx} — Layer Control 고침 {n}, 맞음 {same}" + (skipped > 0 ? $", 원본이라 건너뜀 {skipped}" : ""));
            if (skipped > 0) log.AppendLine("fall: WARN the fall-over arms layer could not be re-indexed — arms may not move while falling");
            return n;
        }

        // ---------------------------------------------------------------- 빌드 패스 'fall'
        //   writable: 빌드 사본만 고친다(원본 에셋 보호). save: 새 클립을 빌드 컨테이너에
        public static bool Bake(AnimatorController action, AnimatorController fx, Transform root, Transform holder,
            System.Func<Object, bool> writable, System.Action<Object> save, StringBuilder log, out float[,] contact)
        {
            contact = new float[2, 2];
            var sit = action.layers.FirstOrDefault(l => l.name == SitLayer);
            var sm = sit != null ? sit.stateMachine : null;
            var sFall = sm != null ? State(sm, SFall) : null;
            if (sFall == null) { log.AppendLine("fall: 넘어지기 상태 없음(배포판 1.1.2 이전 컨트롤러) — 건너뜀"); return false; }
            var sLieA = State(sm, SLieA); var sLieB = State(sm, SLieB); var sRise = State(sm, SRise); var sUp = State(sm, SUp);
            if (sLieA == null || sLieB == null || sRise == null || sUp == null) { log.AppendLine("fall: WARN some fall-over states are missing — fall over stays seated"); return false; }
            if (new[] { sFall, sLieA, sLieB, sRise, sUp }.Any(s => !writable(s))) { log.AppendLine("fall: 상태가 빌드 사본이 아님 — 원본 보호를 위해 건너뜀"); return false; }
            var anim = root.GetComponent<Animator>();
            if (anim == null || !anim.isHuman || anim.GetBoneTransform(HumanBodyBones.Hips) == null) { log.AppendLine("fall: WARN the avatar is not humanoid — fall over stays seated"); return false; }
            var onVr = State(sm, "On VR");
            var sitClip = onVr != null ? WcPose.FirstClip(onVr.motion) : null;
            if (sitClip == null) { log.AppendLine("fall: WARN sitting animation not found — fall over stays seated"); return false; }

            var model = holder != null ? holder.Find(WcConst.ModelName) : null;
            var arm = model != null ? model.Find("WheelChairArmature") : null;
            var wcRoot = arm != null ? arm.Find("WC_Root") : null;
            var wl = wcRoot != null ? wcRoot.Find("WC_Wheel_L") : null;
            var wr = wcRoot != null ? wcRoot.Find("WC_Wheel_R") : null;
            if (wl == null || wr == null) { log.AppendLine("fall: WARN wheelchair bones WC_Root/WC_Wheel_L/R not found — fall over stays seated"); return false; }

            // 팔 레이어(9-94) — 없거나(옛 생성기) 상태가 모자라면 몸만
            var armsL = action.layers.FirstOrDefault(l => l.name == ArmsLayer);
            AnimatorState[] aSt = null;
            string armsNote;
            if (armsL == null) armsNote = "팔 레이어 없음(옛 생성기) — 팔은 아래 레이어";
            else
            {
                var names = new[] { SFall, SLieA, SLieB, SRise, SUp, SOut };
                aSt = names.Select(n => State(armsL.stateMachine, n)).ToArray();
                if (aSt.Any(s => s == null)) { armsNote = "WARN fall-over arms states are missing — arms stay as they are"; aSt = null; }
                else if (aSt.Any(s => !writable(s))) { armsNote = "팔 상태가 빌드 사본이 아님 — 건너뜀"; aSt = null; }
                else armsNote = "팔 레이어 굽힘";
            }

            // ---- 휠체어 기하 — 왼쪽 = 모델 x < 0인 바퀴(fitB가 WC_Side_L·WC_Wheel_L을 −x로 넓힌다), 오른쪽 = 그 거울
            Vector3 hl = model.InverseTransformPoint(wl.position), hr = model.InverseTransformPoint(wr.position);
            var hubs = hl.x <= hr.x ? new[] { hl, hr } : new[] { hr, hl };   // [0] 왼, [1] 오른
            Vector3 axisW = model.TransformDirection(Vector3.forward).normalized;
            Vector3 upW = model.TransformDirection(Vector3.up).normalized;
            var pivotModel = new Vector3[2]; var pivotW = new Vector3[2]; var ang = new float[2];
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                pivotModel[k] = new Vector3(hubs[k].x + side * PivotOut, 0f, hubs[k].z);
                pivotW[k] = model.TransformPoint(pivotModel[k]);
                Vector3 sideW = model.TransformDirection(Vector3.right * side).normalized;
                ang[k] = AngleDeg;
                if (Vector3.Dot(Quaternion.AngleAxis(ang[k], axisW) * upW, sideW) < 0f) ang[k] = -ang[k];   // 위가 피벗 쪽으로 넘어가게
            }
            bool dirAct = WcAnim.HasFloat(action, WcConst.FallDirParam);
            bool backAct = WcAnim.HasFloat(action, WcConst.FallBackParam);

            var rig = new Rig { root = root, anim = anim, hs = Mathf.Max(1e-4f, anim.humanScale), settings = AnimationUtility.GetAnimationClipSettings(sitClip) };
            Vector3 RP(Vector3 modelPoint) => root.InverseTransformPoint(model.TransformPoint(modelPoint));
            Vector3 RV(Vector3 modelVec) => root.InverseTransformVector(model.TransformVector(modelVec));
            rig.axis = root.InverseTransformDirection(axisW).normalized;
            rig.fwd = Flat(RV(Vector3.forward)).normalized;
            rig.right = Flat(RV(Vector3.right)).normalized;
            for (int k = 0; k < 2; k++) { rig.pivot[k] = root.InverseTransformPoint(pivotW[k]); rig.sign[k] = Mathf.Sign(ang[k]); }
            rig.seat = RP(new Vector3(0f, WheelchairFit.SeatCenterY, (WheelchairFit.SeatZ0 + WheelchairFit.SeatZ1) * 0.5f));
            ReadSit(rig, sitClip);
            AddPrims(rig, model, wcRoot, wl, wr, RP, RV);
            // 일어나기(9-96)용 — 모델 단위 자리를 루트 기준으로, 옆판 x, 팔걸이·좌석을 더한 검사 부품
            rig.m2r = root.worldToLocalMatrix * model.localToWorldMatrix;
            AddRisePrims(rig, model, wcRoot, RP, RV);

            var bad = new List<string>();
            var vars = new List<Var>();
            for (int b = 0; b < (backAct ? 2 : 1); b++)
                for (int k = 0; k < (dirAct ? 2 : 1); k++)
                    vars.Add(new Var { k = k, b = b, tag = (b == 0 ? "앞 " : "뒤 ") + (k == 0 ? "왼" : "오른") });

            var bodyF = new Motion[2, 2]; var bodyL = new Motion[2, 2]; var bodyR = new Motion[2, 2];
            var armF = new Motion[2, 2]; var armL = new Motion[2, 2]; var armR = new Motion[2, 2];
            var all = root.GetComponentsInChildren<Transform>(true);
            var saved = all.Select(t => (t.localPosition, t.localRotation, t.localScale)).ToArray();
            int warns = 0;
            rig.poser = new Poser(rig);
            try
            {
                rig.hipSeat = HipsAt(rig, rig.sit, rig.t0, rig.q0);   // 9-99 앉은 골반 관절 — 뒤 변형 빠짐·일어나기 앉기 직전
                foreach (var v in vars)
                {
                    v.keys = MuscleKeys(v.b).Select(x => (x.t, Pose(rig.sit, x.d, v.k, bad))).ToArray();
                    v.lie = v.keys[v.keys.Length - 1].m;
                    warns += FitLie(rig, v, log);
                    string sfx = (v.b == 0 ? "_F" : "_B") + (v.k == 0 ? "L" : "R");
                    // 9-98 앞 비행 궤적(무릎 ↔ 발판) · 9-99 뒤 떨어짐 궤적(몸 ↔ 바퀴·팔걸이). E1·E2(2026-11-28): 고르면서 한 일을 그대로 넘긴다 —
                    //   v.fixNote(9-97 열쇠 자세의 팔다리를 바닥 위로) · 뒤는 v.pathNote(9-99 2차 열쇠 사이 바로잡기 — 반동 끝 → 누움에서 바닥 쪽 손가락) · v.guard(9-97 바닥 지킴) · v.keys
                    ChooseFlight(rig, v);
                    var body = MakeClip(rig, "WC_FallBody" + sfx, FallSec, v.guard.fn, v.keys, false, save);
                    bodyF[v.k, v.b] = body;
                    var armsClip = MakeClip(rig, "WC_FallArms" + sfx, FallSec, null, v.keys, true, save);
                    armF[v.k, v.b] = armsClip;
                    var lieKeys = new[] { (0f, v.lie), (LieLoopSec, v.lie) };
                    bodyL[v.k, v.b] = MakeClip(rig, "WC_FallLie" + sfx, LieLoopSec, t => (v.pLie, v.qLie), lieKeys, false, save);
                    armL[v.k, v.b] = MakeClip(rig, "WC_FallLieArms" + sfx, LieLoopSec, null, lieKeys, true, save);
                    warns += Check(rig, v, body, armsClip, log);
                    v.contact = FloorContactAt(rig, v, body);   // 9-104 표정 — 몸 클립에서 잼(동작은 그대로)
                    var rise = RiseClips(rig, v, sfx, save, bad, log);
                    bodyR[v.k, v.b] = rise.body; armR[v.k, v.b] = rise.arms; warns += rise.warns;
                }
            }
            finally
            {
                rig.poser.Dispose();
                if (rig.poseClip != null) { Object.DestroyImmediate(rig.poseClip); rig.poseClip = null; }   // E3 정지 자세 클립
                for (int i = 0; i < all.Length; i++) { all[i].localPosition = saved[i].Item1; all[i].localRotation = saved[i].Item2; all[i].localScale = saved[i].Item3; }
            }
            log.AppendLine($"fall: 팔다리 풀기(9-97) — {rig.poser.Note}");
            if (rig.poser.Drifted)
            {   // A5(2026-11-28): 판정은 첫 자세 한 번 — 뒤 자세에서 어긋나도 방식을 안 바꾸니 알리기만
                log.AppendLine($"fall: WARN limb fitting: the fast pose solver drifted {rig.poser.Later * 1000f:F1} mm from clip sampling after the first check — fixed limbs may sit a few mm off the floor");
                warns++;
            }
            if (bad.Count > 0) { log.AppendLine("fall: WARN unknown muscle names in fall-over poses: " + string.Join(", ", bad.Distinct())); warns++; }
            for (int b = 0; b < 2; b++) for (int k = 0; k < 2; k++) contact[k, b] = b == 0 ? Land : BLand;   // 9-104 표정 — 변형별 닿는 시각
            foreach (var v in vars) contact[v.k, v.b] = v.contact;
            if (!dirAct) for (int b = 0; b < 2; b++) contact[1, b] = contact[0, b];
            if (!backAct) for (int k = 0; k < 2; k++) contact[k, 1] = contact[k, 0];

            // ---- 상태 모션 — 새 트리·클립을 전부 만든 뒤 아래 '대입' 블록에서 한 번에 넣는다(검수 2026-11-28 A13: 전엔 Action 모션을 먼저 넣고 FX·FixTimes를
            //   이어 해서, 사이에서 예외면 새 클립 + 옛 exit time이 남았다). 만드는 차례(save 순서)는 그대로 — 몸 Lie → Body → Rise, 팔, FX
            Motion Pick4(Motion[,] m, string nm)
            {
                Motion Dir(int b) => dirAct ? WcAnim.Tree1D(TreePrefix + nm + (b == 0 ? " F" : " B"), WcConst.FallDirParam, m[0, b], m[1, b], save) : m[0, b];
                return backAct ? WcAnim.Tree1D(BackTreePrefix + nm, WcConst.FallBackParam, Dir(0), Dir(1), save) : Dir(0);
            }
            var lie = Pick4(bodyL, "Lie");   // Lie A·B가 같은 트리를 쓴다
            var mBody = Pick4(bodyF, "Body"); var mRise = Pick4(bodyR, "Rise");
            AnimationClip sitArms = null; Motion aLie = null, mArms = null, mRiseArms = null;
            if (aSt != null)
            {
                sitArms = MakeClip(rig, "WC_FallSitArms", Mathf.Max(1f / 24f, sitClip.length), null, new[] { (0f, rig.sit), (1f, rig.sit) }, true, save);
                aLie = Pick4(armL, "LieArms");
                mArms = Pick4(armF, "Arms"); mRiseArms = Pick4(armR, "RiseArms");
            }

            // ---- 휠체어: WC_Root(부모 WheelChairArmature 기준 local) — 좌우 두 벌, 앞뒤 같은 곡선
            string fxNote = "FX 없음 — 휠체어 안 기움";
            AnimatorState[] fxSt = null; Motion[] fxM = null;   // 넣을 FX 상태 Off·Tilt·Tilted·Untilt와 그 모션(만들었을 때만)
            var fl = fx != null ? fx.layers.FirstOrDefault(l => l.name == FxLayer) : null;
            if (fl != null)
            {
                var tOff = State(fl.stateMachine, TOff); var tTilt = State(fl.stateMachine, TTilt);
                var tTilted = State(fl.stateMachine, TTilted); var tUntilt = State(fl.stateMachine, TUntilt);
                if (tOff == null || tTilt == null || tTilted == null || tUntilt == null) fxNote = "WARN fall-over FX states are missing — the chair does not tip";
                else if (new[] { tOff, tTilt, tTilted, tUntilt }.Any(s => !writable(s))) fxNote = "FX 상태가 빌드 사본이 아님 — 건너뜀";
                else
                {
                    bool dirFx = WcAnim.HasFloat(fx, WcConst.FallDirParam);
                    bool backFx = WcAnim.HasFloat(fx, WcConst.FallBackParam);   // 9-96: 되세우기 시각이 앞뒤마다 다르다
                    string path = AnimationUtility.CalculateTransformPath(wcRoot, root);
                    Vector3 axisL = arm.InverseTransformDirection(axisW).normalized;
                    Vector3 p0 = wcRoot.localPosition; Quaternion r0 = wcRoot.localRotation;
                    var pL = new Vector3[2]; var mTilt = new Motion[2]; var mTilted = new Motion[2]; var mUntilt = new Motion[2, 2];
                    for (int k = 0; k < 2; k++) pL[k] = arm.InverseTransformPoint(pivotW[k]);   // 되세우기 반동(반대쪽으로 넘어감)은 반대쪽 피벗을 쓴다
                    string[] sfx = { "_L", "_R" };
                    for (int k = 0; k < (dirFx ? 2 : 1); k++)
                    {
                        float a = ang[k], sg = Mathf.Sign(ang[k]);
                        int kk = k;
                        mTilt[k] = ChairClip("WC_FallChairTilt" + sfx[k], path, FallSec, u => sg * ChairDeg(u * FallSec), pL[k], axisL, p0, r0, save);
                        mTilted[k] = ChairClip("WC_FallChairTilted" + sfx[k], path, 1f / 60f, u => a, pL[k], axisL, p0, r0, save);
                        for (int b = 0; b < (backFx ? 2 : 1); b++)
                        {
                            int bb = b;
                            // 양수 = 넘어진 쪽(피벗 k), 음수 = 반대쪽으로 넘어감(피벗 1-k, 그쪽 부호)
                            mUntilt[k, b] = ChairClipP("WC_FallChairUntilt" + (b == 0 ? "" : "B") + sfx[k], path, RiseSec, u =>
                            {
                                float d = RiseDeg(bb, u * RiseSec);
                                return d >= 0f ? (Mathf.Sign(ang[kk]) * d, pL[kk]) : (Mathf.Sign(ang[1 - kk]) * -d, pL[1 - kk]);
                            }, axisL, p0, r0, save);
                        }
                    }
                    Motion Pick2(Motion[] m, string name) => dirFx ? WcAnim.Tree1D(TreePrefix + name, WcConst.FallDirParam, m[0], m[1], save) : m[0];
                    Motion DirU(int b) => dirFx ? WcAnim.Tree1D(TreePrefix + "Untilt" + (b == 0 ? " F" : " B"), WcConst.FallDirParam, mUntilt[0, b], mUntilt[1, b], save) : mUntilt[0, b];
                    var mRest = ChairClip("WC_FallChairRest", path, 1f / 60f, u => 0f, pL[0], axisL, p0, r0, save);
                    var mTiltT = Pick2(mTilt, "Tilt"); var mTiltedT = Pick2(mTilted, "Tilted");
                    var mUntiltT = backFx ? WcAnim.Tree1D(BackTreePrefix + "Untilt", WcConst.FallBackParam, DirU(0), DirU(1), save) : DirU(0);
                    fxSt = new[] { tOff, tTilt, tTilted, tUntilt };
                    fxM = new Motion[] { mRest, mTiltT, mTiltedT, mUntiltT };
                    fxNote = $"FX '{FxLayer}' WC_Root {path} — 피벗(Armature) 왼 {pL[0].ToString("F4")}" + (dirFx ? $" 오른 {pL[1].ToString("F4")}" : $" (FX에 {WcConst.FallDirParam} 없음 — 왼쪽만)") + $" 축 {axisL.ToString("F3")}" +
                        (backFx ? " · 되세우기 앞뒤 2벌" : $" · 되세우기 앞 곡선만(FX에 {WcConst.FallBackParam} 없음)");
                }
            }
            else if (fx != null) fxNote = $"FX에 '{FxLayer}' 없음 — 휠체어 안 기움";

            // FX 넘어지기 두 레이어의 WD(아바타 FX 다수결)는 여기서 하지 않는다 — 굽기가 위에서 빠져도 맞춰야 하므로 drift 패스(WheelchairPlugin.DriftWriteDefaults)가 드리프트 레이어와 같이(9-79)
            // 판정 Up(9-96): 일어나는 동안 판정이 Idle로 돌아가지 않게 RiseSec + CoolSec — 생성기 F가 굽는 값이라 옛 컨트롤러면 알린다
            var jl = fx != null ? fx.layers.FirstOrDefault(l => l.name == JudgeLayer) : null;
            var jUp = jl != null ? State(jl.stateMachine, JUp) : null;
            if (jUp != null)
            {
                float upSec = jUp.speed > 1e-4f ? ClipLength(jUp.motion) / jUp.speed : 0f;
                if (Mathf.Abs(upSec - (RiseSec + CoolSec)) > 0.05f)
                {
                    log.AppendLine($"fall: WARN fall judge 'Up' lasts {upSec:F2}s but rising + cooldown is {RiseSec + CoolSec:F2}s — rerun generator F (dev tool)");
                    warns++;
                }
            }

            // ---- 대입(A13) — 위에서 다 만든 모션을 상태에 넣고 바로 전이 시간을 맞춘다(FixTimes는 넣은 클립 길이로 exit time을 쓴다)
            sFall.motion = mBody; sLieA.motion = lie; sLieB.motion = lie; sRise.motion = mRise; sUp.motion = sitClip;
            foreach (var s in new[] { sFall, sLieA, sLieB, sRise }) s.iKOnFeet = false;   // 굽는 클립엔 IK 목표 커브가 없다
            foreach (var s in new[] { sFall, sLieA, sLieB, sRise, sUp }) EditorUtility.SetDirty(s);
            if (aSt != null)
            {
                aSt[0].motion = mArms; aSt[1].motion = aLie; aSt[2].motion = aLie; aSt[3].motion = mRiseArms;
                aSt[4].motion = sitArms; aSt[5].motion = sitArms;
                foreach (var s in aSt) EditorUtility.SetDirty(s);
            }
            if (fxSt != null)
            {
                for (int i = 0; i < fxSt.Length; i++) fxSt[i].motion = fxM[i];
                foreach (var s in fxSt) EditorUtility.SetDirty(s);
            }
            int fixedT = FixTimes(action, fx);
            EditorUtility.SetDirty(action);
            if (fx != null) EditorUtility.SetDirty(fx);
            string varNote = $"변형 {vars.Count}개(" + (backAct ? "앞뒤" : $"Action에 {WcConst.FallBackParam} 없음 — 앞만") + " × " + (dirAct ? "좌우" : $"{WcConst.FallDirParam} 없음 — 왼쪽만") + ")";
            log.AppendLine($"fall: 앉기 '{sitClip.name}'(길이 {sitClip.length:F3}s) 기준 — {varNote}, 피벗 왼 모델 {pivotModel[0].ToString("F4")} {ang[0]:F0}° · 오른 {pivotModel[1].ToString("F4")} {ang[1]:F0}°, " +
                $"축 {rig.axis.ToString("F3")}, humanScale {rig.hs:F3} / 넘어짐 {FallSec}s(의자 " + string.Join(" → ", ChairKeys.Select(c => $"{c.deg:F0}°@{c.t:F2}")) + $")·누움 루프 {LieLoopSec}s·일어남 {RiseSec}s(9-100 팝업 일어나 세우기 — 의자 " + RiseChairNote(0) + $", 앞뒤 같음) / {armsNote} / {fxNote} / 전이 시간 {fixedT}개" +
                (warns > 0 ? $" / WARN {warns}줄" : ""));
            // 팔·FX 상태가 없을 때의 경고는 요약 줄 안에만 있었다 → 경고 줄로도(요약 줄은 경고로 세지 않는다, 9-112)
            if (armsNote.StartsWith("WARN")) log.AppendLine("fall: " + armsNote);
            if (fxNote.StartsWith("WARN")) log.AppendLine("fall: " + fxNote);
            return true;
        }
    }
}
#endif
