// Pyrite9 Wheelchair — 넘어지기 뒤 일어나기(9-100) 상수·자세·목표점 풀이·걷는 길·루트 고정·디딘 발 고정·검사 — WcFall partial
//   2026-11-28 검수 리팩터(docs/review-2026-11-28.md 3절): WheelchairFall.cs에서 그대로 옮겼다. 굽는 흐름(옛 RiseClips)은 WheelchairFallRiseBuilder.cs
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
        // ================================================================ 일어나기(9-100 팝업 점프 → 9-99 서서 세우기)
        //   입력: v.pLie·v.qLie·v.lie(누운 자세 — 넘어지기 끝과 같음), r.t0·r.q0·r.sit(앉기)·r.hipSeat. 출력: 몸 클립(Sit 레이어)·팔 클립(팔 레이어), 길이 = RiseSec(네 변형 같게)
        //   흐름(명세 9-100, 착지는 3판): 옆 누움 → 엎드림 → 엎드려뻗침 → 팝업(손으로 밀며 튀어 두 발을 손 뒤로, 공중) → 웅크려 착지 → 일어섬 → 숨 고름 → 잡을 자리로 걷기
        //   → 숙여 위쪽 팔걸이를 두 손으로 잡고 한 걸음 따라가며 80° → 30°까지 들어 놓음(무게중심이 넘어진 쪽 피벗을 넘는 각 약 34°를 지남) → 의자가 스스로 서며 반대쪽 4° 반동 →
        //   돌아서서 좌석 앞(발판 앞끝 앞)에 등지고 섬 → 무릎 굽히며 두 손을 뒤 팔걸이로 → 골반을 좌석 위로 천천히 내림 → 털썩 → 앉기.
        //   서 있는 동안 다리·손은 목표점 풀이(Reach — 9-97 팔다리 풀기와 같은 격자): 디딘 발 = 발자국 자리(발목), 잡는 손 = 그 시각 의자 각도의 팔걸이 자리.
        //   시각은 Rise 상태 기준 초, 앞뒤 같음(누운 자리가 달라 걸음 수만 다름). 9-99 3차(땅 짚고 일어남 11단계, 4.5초)는 관리자 '너무 빠르고 불편' → 9-100 RiseSec 6.5
        //   9-100 2판(master 렌더 "걷기 너무 빠름 0.34초/걸음"): 일어서기 끝을 2.00 → 1.78로 당기고 걷기 1.02 → 1.60초(뒤 3걸음 + 모음이 걸음당 0.46초),
        //   잡기 3.20 → 3.54(의자 곡선도 같이 밂), 돌아서기 0.95 → 0.92·앉기 1.20 → 0.89초. RiseSec 6.5 그대로
        const float RProne = 0.45f;                            // 엎드림 = 팔굽혀펴기 아래 — 두 손 어깨 아래(어깨 너비 조금 바깥), 팔꿈치 굽힘, 몸 곧게 낮게, 발끝 세움
        const float RPlank = 0.80f;                            // 엎드려뻗침 — 팔꿈치 거의 폄(손은 어깨 바로 아래), 몸 곧게(손·발끝 디딘 채)
        const float RTakeoff = 0.86f;                          // 뜀 — 발끝으로 밀며 골반이 오름, 발끝이 바닥에서 떨어짐(공중 시작)
        const float RApex = 0.95f;                             // 공중 꼭대기 — 골반이 어깨보다 위, 두 발 듦·무릎 당김(두 손은 바닥 그대로)
        const float RLand = 1.04f;                             // 착지 — 앞으로 숙인 웅크림(3판), 두 발은 손 뒤 발바닥 전체, 두 손은 바닥에서 떨어져 정강이 앞(HandLift초 전에 뗌)
        const float RSquat = 1.10f;                            // 충격 — 골반이 가장 낮음, 두 손 무릎 위
        static readonly float[] RRiseT = { 1.20f, 1.29f, 1.38f, 1.48f };   // 일어남 열쇠(3판) — 다리 각 s(0 웅크림 … 1 섬)를 S자로, 숙임은 골반 높이 비율만큼(두 손 무릎 위 → 마지막은 늘어뜨림)
        const float RStand = 1.58f;                            // 섬 — 두 발은 착지 자리 그대로
        const float RBreath = 1.68f;                           // 숨 — 어깨 듦·가슴 폄, 걸어갈 쪽으로 조금 돌아봄
        const float RWalkT = 1.78f;                            // 숨 내쉼 = 걷기 시작(일어서기 끝)
        const float RWalkEnd = 3.38f;                          // 잡을 자리에 두 발 모음 — 걸음 시간은 Walk(걸음 WalkStepMax까지, 남으면 걷기 전에 서서 숨 고름)
        const float RGrabT = 3.54f;                            // 숙여 두 손이 위쪽 팔걸이에 — 의자 되세우기 곡선의 0초
        const float RBrace = 3.79f;                            // 버팀(의자 77°)
        const float LiftStepMid = 4.12f;                       // 들며 한 걸음: 안쪽 발(RBrace → 여기) → 바깥 발(→ RLetGoT)
        const float RLetGoT = 4.44f;                           // 놓음(의자 ReleaseDeg) — 잡기 → 놓기 9-99 0.32초 → 0.90초(명세 '약 2배 느리게, 힘 주는 느낌')
        const float RArmsDown = 4.59f;                         // 팔 내려옴·몸 세움
        const float RLiftEnd = 4.69f;                          // 의자 반동 끝 = 돌아서기 시작
        const float RTurnEnd = 5.61f;                          // 좌석 앞에 등지고 섬(1걸음 + 모음, 걸음당 0.46초)
        const float RReachBack = 5.94f;                        // 무릎 굽히며 두 손을 뒤 팔걸이 위로
        const float RPreSit = 6.27f;                           // 골반이 좌석 위(앞 모서리 쪽)·두 손 팔걸이 — 내림
        const float RThud = 6.40f;                             // 털썩 — 앉기보다 Thud만큼 내려갔다가 RiseSec에 앉기
        // 표정 시간표(9-104, WcFallFace)가 쓰는 일어나기 열쇠 시각(Rise 상태 기준 초)
        public static readonly (float prone, float squat, float stand, float breath, float walk, float walkEnd, float grab, float letGo, float liftEnd, float thud) RiseKeys =
            (RProne, RSquat, RStand, RBreath, RWalkT, RWalkEnd, RGrabT, RLetGoT, RLiftEnd, RThud);
        const float WalkStepMax = 0.55f, WalkGather = 0.22f;   // 걷기(9-100 2판): 걸음 시간 최대·두 발 모음 시간 — 걸음 = (걷기 시간 − 모음) / 걸음 수, 최대를 넘는 만큼은 걷기 전에 서 있음

        // 의자 되세우기 곡선(RGrabT 기준 초, 각도 °, 모양) — 잡기 전엔 AngleDeg 그대로. 음수 = 반대쪽으로 넘어감(반대쪽 바퀴 접지점 축). 앞뒤 같은 곡선
        const float ReleaseDeg = 30f;   // 손을 놓는 각 — 의자 무게중심(좌석 중앙, 높이 약 0.35 m)이 넘어진 쪽 피벗(바깥 0.24 m) 위를 지나는 각 atan(0.24/0.35) ≈ 34°를 조금 지나서
        const float OverDeg = 4f;       // 반대쪽으로 넘어가는 각(명세 '3~5°')
        static readonly (float t, float deg, Ease e)[] RiseChairKeys =
        {
            (RBrace - RGrabT, 77f, Ease.Out),                  // 잡고 버팀 — 조금 들림(3.79)
            (RLetGoT - RGrabT, ReleaseDeg, Ease.S),            // 들어 올림(한 걸음 따라감, 4.44)
            (RLetGoT - RGrabT + 0.07f, 0f, Ease.In),           // 놓음 → 스스로 서며 가속(4.51)
            (RLetGoT - RGrabT + 0.15f, -OverDeg, Ease.Out),    // 반대쪽으로 4°(4.59)
            (RLiftEnd - RGrabT, 0f, Ease.In),                  // 돌아와 바퀴가 쿵(4.69)
        };

        public static float RiseDeg(int back, float t)   // back — 9-99부터 앞뒤 같은 곡선(FX 되세우기 앞뒤 2벌 틀은 그대로 둠)
        {
            float x = t - RGrabT, t0 = 0f, v0 = AngleDeg;
            if (x <= 0f) return AngleDeg;
            foreach (var k in RiseChairKeys)
            {
                if (x <= k.t) return Mathf.Lerp(v0, k.deg, Shape(k.e, (x - t0) / Mathf.Max(1e-4f, k.t - t0)));
                t0 = k.t; v0 = k.deg;
            }
            return v0;
        }

        static string RiseChairNote(int back) =>
            $"{AngleDeg:F0}°@{RGrabT:F2} → " + string.Join(" → ", RiseChairKeys.Select(c => $"{c.deg:F0}°@{RGrabT + c.t:F2}"));

        // 자리 — 휠체어 모델 단위(m, build_wheelchair.py). 루트로는 r.m2r(길이는 cs배)
        const float ArmTubeY = 0.625f, ArmZ0 = -0.09f, ArmZ1 = 0.28f, ArmOff = 0.015f, ArmTubeR = 0.012f;   // 팔걸이(ARM_TUBE_Y·ARM_Z, ARM_X − RAIL_X)
        const float FootTipZDef = 0.60f;        // 발판 앞끝 z — WC_FootTip 본이 없을 때(설계 어림)
        const float GripA = 0.03f, GripB = 0.22f;   // 두 손 = 위쪽(넘어진 반대쪽) 팔걸이 관 앞끝에서 뒤로 0.03·0.22 — 어깨 폭쯤 벌림. 명세 '손잡이 + 팔걸이'는 바꿈(9-99 구현 기록)
        const float GrabOut = 0.12f, GrabFwd = 0.45f;   // 잡는 얼굴 = (바깥 0.12, 앞 0.45)의 반대 — 넘어진 의자의 앞-바깥에 서서 손잡이 쪽을 봄. 거리는 GripHips(9-99 2차)
        const float TurnToeGap = 0.06f;         // 돌아선 자리: 발뒤꿈치 = 발판 앞끝에서 앞으로 0.06
        const float PreSitFwd = 0.10f;          // 앉기 직전 골반 = 앉은 골반에서 앞으로 0.10(좌석 앞 모서리 쪽)
        // 몸(hs)
        public const float HipFloor = 0.10f;    // 바닥에 앉은 골반 관절 높이(hs) — 엉덩이 살 두께(성인 약 9~10 cm)
        public const float PreSitUp = 0.05f;    // 앉기 직전 골반이 앉은 골반보다 위(hs)
        public const float Thud = 0.02f;        // 털썩 — 앉기보다 내려가는 깊이(hs, 명세 '작은 털썩')
        public const float GrabWarn = 0.10f;    // 손 ↔ 잡는 곳 거리 WARN 문턱(hs) — 손목 관절 기준이라 손바닥 길이 절반쯤 여유(9-96은 근육 근사라 0.25)
        const float SettleSkip = 0.15f;         // 끝(앉기) 직전은 통과 검사에서 뺌 — 좌석·등받이에 닿아 있는 게 정상
        const float HeelAnkle = 0.06f;          // 발뒤꿈치 뒤끝 → 발목 관절(수평, hs)
        const float StepLen = 0.62f;            // 한 걸음 최대 보폭(hs) — 걸음 수 = 길 / 이것 올림(1~3) + 두 발 모음 1
        const float StepLift = 0.07f;           // 내딛는 발을 드는 높이(hs)
        const float ArmSwing = 12f;             // 걸을 때 팔 흔듦(°, Arm Front-Back)
        const float LegReach = 0.985f;          // 골반 ↔ 발목이 선 다리 길이의 이 비율을 넘으면 골반을 내린다(다리 거의 폄)
        const float HipDropMax = 0.30f;         //   최대 내림(hs)
        // 팝업 일어나기(9-100) — 길이는 hs, 각도는 °
        const float GetUpStep = 0.10f;          // 일어서기 열쇠 간격(초) — 열쇠마다 닿은 점(손·발끝·발)을 목표점 풀이(9-99 3차와 같은 틀)
        const float LeadQ = 0.85f, LeadH = 0.10f;   // 열쇠 사이: 몸 방향은 구간의 앞 85% 안에 끝나고 골반은 10% 늦게 시작 — 머리·가슴이 먼저, 골반이 따라옴
        const float RollShift = 0.08f;          // 엎드린 어깨 = 누운 몸에서 가슴 쪽으로(옆 → 가슴으로 구르며 몸 두께 절반쯤)
        //   9-100 2판(master 렌더 "엎드려뻗침에서 팔이 가슴 밑으로 접혀 안 보임"): 1판은 손을 '엎드린 어깨에서 골반 쪽 0.06'에 두고 가슴을 바닥에 붙여(어깨 높이 ≈ 0.07 hs)
        //   어깨 ↔ 손이 약 0.1 hs — 팔이 접힐 데가 없어 가슴 밑으로 말렸다. 2판: 손 = 뻗침의 어깨 바로 아래(어깨 너비보다 HandWide 바깥), 엎드림 = 팔굽혀펴기 아래
        //   (어깨 ↔ 손 = 편 팔 × ProneArm, 팔꿈치 굽힘), 뻗침 = 편 팔 × PlankArm(팔꿈치 거의 폄). 두 판 다 발끝 ↔ 어깨 곧은 몸(발끝 둘레로 돌아 올라감)
        const float HandWide = 0.04f;           // 손 = 어깨보다 바깥으로(hs)
        const float ProneArm = 0.72f;           // 엎드림(팔굽혀펴기 아래): 어깨 ↔ 손목 = 편 팔(위팔 + 아래팔) × 이것 — 3판 0.55 → 0.72(0.55는 팔이 못 닿아 엎드림 손 0.093 → 뻗침까지 손이 0.103 밀림)
        const float PlankArm = 0.96f;           // 뻗침: 어깨 ↔ 손목 = 편 팔 × 이것(팔꿈치 거의 폄)
        const float PlankDyMax = 0.02f;         // 엎드림·뻗침 열쇠 골반 높이 찾기 최대(hs) — 몸 곧게(골반이 처지거나 솟지 않게)
        const float PopClear = 0.03f, PopShiftMax = 0.10f;   // 4판: 엎드림 ~ 뻗침 두 발(발목·발끝) ↔ 넘어진 의자가 PassWarn + PopClear보다 가까우면 팝업 자리 전체를 의자에서 멀리(최대 PopShiftMax, hs)
                                                             //   — 뒤 변형 '발 ↔ 바퀴 0.054 @0.73'(문턱 0.054)
        const float TakeoffU = 0.25f;           // 뜀: 뻗침 → 공중 꼭대기의 이만큼(골반·몸 방향·근육)
        const float AirArm = 0.97f, AirFwd = 0.03f, AirHipUp = 0.06f;   // 공중 꼭대기: 어깨 ↔ 손 = 편 팔 × AirArm·어깨가 손보다 머리 쪽으로 AirFwd, 골반은 어깨보다 AirHipUp 위(몸통이 앞으로 기욺)
        const float AirFootU = 0.55f, JumpFoot = 0.12f;   // 공중 꼭대기 발목 = 발끝 자리 → 착지 자리의 이만큼, 높이 = 선 발목 + JumpFoot
        // 착지 웅크림(9-100 3판, master 결정 '손을 바닥에 두는 쪼그림은 버린다') — 1·2판은 쪼그림 골반 높이를 다리 풀이로 재려 했는데 두 번 다 첫 높이부터 못 닿았고
        //   (1판 골반째 45° 숙임 → 허벅지 굽힘이 범위 밖 / 2판 선 높이 − 0.06 hs에서도 오른다리 0.048 — 풀이가 접힌 다리에서 시작하거나 다리를 크게 바꾸면 몸 중심이 옮겨
        //   골반을 다시 맞출 때 발이 밀린다), 대신 쓴 높이가 반쯤 선 모양 + 손을 바닥에 대려는 등 숙임 80°가 '허공 의자'가 됐다.
        //   3판: 웅크림을 두 마디 다리 기하로 정한다 — 정강이 앞으로 CrouchShin°, 허벅지는 골반에 대해 CrouchHipFlex° 굽힘(골반은 CrouchPelvis° 숙임 → 허벅지는 세로에서
        //   CrouchHipFlex − CrouchPelvis°), 몸통 숙임 = 골반 + 등뼈 CrouchSpine°(합 약 45°). 골반 높이·두 발 자리는 그 각도에서 바로 나온다(재기 없음).
        //   두 손은 착지와 함께 바닥에서 떨어져(HandLift초 전) 무릎 위·정강이 앞으로(목표점 없음 — 자세만). 착지 → 섬은 숙임이 골반 높이 비율만큼 같이 펴짐
        //   다리 근육은 FK로 각을 재며 하나씩 찾는다(Upper Leg Front-Back → Lower Leg Stretch → Foot Up-Down 발바닥 수평, 두 다리 같게) — 목표점 풀이가 아니라 어긋남이 없다
        //   4판(master 굽기 '웅크림이 아예 안 나옴' — 3판 열쇠 실측 허벅지 0°, 골반 0.754 ~ 0.825 = 선 높이 근처): Poser가 재는 관절(AllBones)에 UpperLeg·Neck이 없어
        //   허벅지 각이 늘 '없음 → 0'이라 Upper Leg Front-Back 찾기가 움직이지 않았다(정강이만 맞음). 이제 각은 그 자세의 본 Transform에서 바로 잰다(TryBone),
        //   찾은 각이 목표에서 CrouchTol 넘게 벗어나거나 골반 높이 몫이 CrouchRatio 밖이면 WARN
        const float CrouchShin = 35f, CrouchHipFlex = 95f, CrouchPelvis = 25f, CrouchSpine = 20f;   // ° — 허벅지는 세로 아래에서 70°, 무릎 사이각 약 75°, 골반 ≈ 선 골반의 60%
        const float CrouchTol = 5f;             // 각 찾기 WARN(°)
        const float CrouchRatioMin = 0.50f, CrouchRatioMax = 0.70f;   // 충격 골반 높이 / 선 골반 높이 WARN 범위(master 목표 55 ~ 65%)
        const float LandS = 0.10f, ImpactS = 0f, RiseS0 = 0.08f;   // 착지(1.04)·충격(1.10, 가장 낮음)·일어남 첫 열쇠(1.20)의 다리 각 s — 착지 → 충격이 '골반 살짝 더 내려감'
        const float RiseHandS = 0.55f;          // 일어남 열쇠에서 s가 이보다 작으면 두 손 무릎 위, 크면 팔 늘어뜨림(선 자세)
        const float LandToeGap = 0.06f;         // 착지 발끝 = 손보다 이만큼 뒤(hs)
        const float HandLift = 0.07f;           // 손 닿은 점이 착지보다 이만큼(초) 먼저 끝남 — 0.97까지 짚음(4판 0.04 → 0.07: 3판은 공중 → 착지 사이 열쇠 1.00에서 손이 0.452 못 닿음)
        const float ShinFront = 0.06f;          // 착지 손 = 정강이 가운데에서 앞으로(hs) — 이후 무릎 위(무릎 두께 + 손 두께)
        const float BreathTurn = 25f;           // 숨 고르며 걸어갈 쪽으로 돌아보는 최대(두 발 디딘 채 — 나머지는 걷기 첫걸음)
        // 열쇠 닿은 점 어긋남이 ReachWarn × BodyTry보다 크면 골반 높이만 찾음(±BodyDyMax, BodyDyStep 걸음), 높이 변화 비용 BodyReg.
        //   몸 방향(돌림·숙임·기울임)은 열쇠마다 정한 값 그대로 — 9-99 3차 고침 첫판은 돌림·숙임·기울임까지 찾아 열쇠마다 몸이 +38° → −38°로 비틀렸다(master 렌더)
        const float BodyTry = 0.7f, BodyReg = 0.004f, BodyDyStep = 0.025f, BodyDyMax = 0.10f;
        const float AnchorFade = 0.30f;         // 몸무게 받는 닿은 점 루트 고정 마지막 판: 걷기 시작 뒤 남은 수평 이동(작음 — 첫 판을 루트 열쇠에 넣고 걷기를 거기서 시작)을 이 시간(초)에 풂
        const float PathFineGap = 0.005f;       // 마지막 열쇠 사이 바로잡기(클립 전체) — 기존 열쇠와 같은 프레임만 뺌(PlantFix 열쇠가 0.05초 간격이라 PathGap 0.04로는 넣을 데가 없음)
        const float LiftStepLift = 0.04f;       // 의자 들며 걷는 발 드는 높이(hs) — 걷기 0.07보다 낮게(무릎이 일어서는 의자 발판에 닿음, 3차 0.044 @3.17)
        const float LiftKneeClear = 0.05f;      //   (9-100 2판 0.03 → 0.05, 들기 걸음에 1/4·3/4 열쇠를 더해 같이 봄 — 1판 발 ↔ 바퀴 0.010·무릎 ↔ 좌석 0.020 @3.57 열쇠 사이) 들기 열쇠마다 무릎·발 ↔ 의자가 PassWarn + 이것보다 가까우면 한 번만 띄운 발(없으면 골반)을 얼굴 반대로 물려 다시 풂
        const float LiftBackMax = 0.07f;        //   물림 최대(hs) — 손잡이에서 멀어지지 않게(3차 고침 첫판 0.096·4번 → 놓기 손 0.154)
        const float GetUpLift = 0.02f;          // 일어서기 동안(공중 뺌) 바닥 지킴 들림 WARN(hs) — 몸이 뜨면 바로 부자연스러워 보임
        const float HangOut = 0.05f, HangFwd = 0.02f, HangDown = 0.08f;   // 선 자세 손 = 어깨에서 바깥·앞(hs), 골반 높이 − HangDown
        const float GrabCrouch = 0.20f, GrabBack = 0.08f;   // 잡기: 골반 내림(hs)·두 발 가운데보다 골반이 뒤로(hs)
        const float LiftCrouch = 0.03f, LiftBack = 0.02f;   // 들기 끝(놓기) — LiftBack 9-100 2판 0.04 → 0.02(놓기 손 0.080 > 문턱 0.075 — 손잡이 쪽으로 붙어 섬). 9-99 3차 고침 0.06 → 0.03(무릎 굽힘을 줄여 일어서는 의자 발판에서 뗌, 잡기 → 놓기 √u로 빨리 폄)
        // 9-99 2차 — 잡는 동안 골반 자리·숙임을 몸 치수로: 어깨가 손잡이보다 GripDrop × 팔 길이 위에 오게 숙임(GripPitchMin ~ Max),
        //   어깨 ↔ 손잡이 = GripArm × 팔 길이. 1차는 모델 고정 거리(앞 0.45 m)·숙임 35°라 작은 아바타(Milfy)에서 손이 0.15 ~ 0.32 모자랐다
        const float GripDrop = 0.75f, GripArm = 0.92f, GripPitchMin = 10f, GripPitchMax = 60f;
        const float PlantStep = 0.05f;          // 닿은 점 고정 간격(초, 9-99 2차)
        const float ReachPitch = 15f, ReachCrouch = 0.12f, ReachAbove = 0.10f;   // 뒤 팔걸이로 손: 숙임·무릎 굽힘(골반 내림)·손을 팔걸이 위로(hs)
        const float PreSitPitch = 25f;          // 앉기 직전 몸 숙임(°)
        const float StandThigh = 0.58f, StandKnee = 0.96f;   // 선 다리(정규값, 절대) — 허벅지 곧게(T 자세 +0.6쯤)·무릎 거의 폄(+1 = 곧게). 목표점 풀이의 시작값
        const float ReachReg = 0.002f;          // 목표점 풀이: 목표가 먼저(누운 팔 LieReg와 같음)
        const float ReachWarn = 0.05f;          // 풀이 어긋남 WARN(hs)
        const float SlideWarn = 0.03f;          // 닿은 점(디딘 발·짚은 손·바닥 무릎) 수평 미끄러짐 WARN(hs, 9-99 3차 0.04 → 0.03)
        const float EdgeZone = 0.12f;           // 좌석 앞 모서리에서 앞으로 이 안(모델 m)에 골반이 오면 좌석 윗면과 높이 비교
        const float WalkClear = 0.15f, WalkRound = 0.30f, WalkSkip = 0.25f;   // 걷는 길: 넘어진 의자와 이만큼(hs) · 돌아가는 점 간격(hs) · 길 양끝 이만큼은 검사 뺌(hs — 서 있는·잡는 자리)
        const float WalkKneeLead = 0.20f;       //   길 검사에 무릎 자리도 — 골반 길에서 걷는 쪽으로 이만큼(hs) 앞, 무릎 높이(9-100 2판 — 뒤 무릎 ↔ 등받이 0.030 @2.60: 골반 길은 0.234 떨어졌는데 내딛는 무릎이 앞으로 나감)
        const float PreSitReach = 0.97f;        // 앉기 직전 골반 ↔ 디딘 발목 ≤ 선 다리 × 이것 — 넘으면 골반을 발 쪽으로 당김(9-100 2판 — 디딘 발 미끄러짐 0.175~0.258 @돌아섬 ~ 앉기 직전: 다리가 발에 안 닿음)

        // 일어나기 근육 열쇠(위 '열쇠 자세' 규칙). N = 넘어진 쪽 팔다리. 이하 선 자세 기준(StandBase + 팔 늘어뜨림 풀이에서 더함) — 몸 방향은 열쇠의 Upright가 눕히거나 숙인다.
        //   다리·닿는 손은 목표점 풀이가 정한다(여기 값은 풀이 시작점 — 접는 자세는 다리를 접은 채로 시작해야 목표로 접힌다, 9-99 3판)
        // 엎드림(9-100 2판 = 팔굽혀펴기 아래) — 손은 어깨 아래 바닥, 위팔은 몸 옆 뒤로·팔꿈치 굽힘(아래팔은 바닥 쪽), 다리 곧게·발목 0(발끝 세움), 고개 조금 듦
        static readonly D[] PProne =
        {
            new D("Neck Nod Down-Up", 15f),
            new D("N Arm Down-Up", 25f), new D("N Arm Front-Back", -30f), new D("N Forearm Stretch", -80f),
            new D("F Arm Down-Up", 25f), new D("F Arm Front-Back", -30f), new D("F Forearm Stretch", -80f),
        };
        // 엎드려뻗침 — 팔 곧게 폄(몸 앞으로 = 바닥으로, 팔꿈치 거의 폄), 몸 곧게, 고개 조금 듦
        static readonly D[] PPlank =
        {
            new D("Neck Nod Down-Up", 10f),
            new D("N Arm Front-Back", -80f), new D("N Forearm Stretch", 30f), new D("F Arm Front-Back", -80f), new D("F Forearm Stretch", 30f),
        };
        // 공중 — 엉덩이·무릎 크게 굽혀 무릎을 가슴 쪽으로, 팔 폄(손은 바닥), 고개 듦
        static readonly D[] PTuck =
        {
            new D("Spine Front-Back", -10f), new D("Neck Nod Down-Up", 20f),
            new D("N Arm Front-Back", -85f), new D("F Arm Front-Back", -85f),
            new D("N Upper Leg Front-Back", -100f), new D("F Upper Leg Front-Back", -100f), new D("N Lower Leg Stretch", -130f), new D("F Lower Leg Stretch", -130f),
        };
        // 웅크림(9-100 3판 — 착지 ~ 일어남) — 고개 들어 앞을 봄, 팔은 앞 아래·팔꿈치 조금 굽힘(손은 정강이 앞 → 무릎 위 풀이의 시작점).
        //   다리는 FK 각 찾기, 몸통 숙임은 골반(Upright) + 등뼈(LeanM)가 정한다
        static readonly D[] PCrouch =
        {
            new D("Neck Nod Down-Up", 20f),
            new D("N Arm Front-Back", -50f), new D("N Forearm Stretch", -30f), new D("F Arm Front-Back", -50f), new D("F Forearm Stretch", -30f),
        };
        // 숨 고름 — 어깨 듦·가슴 폄(들이쉼), 고개 조금 듦
        static readonly D[] PBreath = { new D("N Shoulder Down-Up", 8f), new D("F Shoulder Down-Up", 8f), new D("Chest Front-Back", 3f), new D("Neck Nod Down-Up", 5f) };
        // 잡기 — 허리 숙임, 고개 들어 손 쪽을 봄(Neck Nod + = 듦), 두 팔 앞으로
        static readonly D[] PGrab =
        {
            new D("Spine Front-Back", -20f), new D("Chest Front-Back", -10f), new D("Neck Nod Down-Up", 12f),
            new D("N Arm Down-Up", 20f), new D("N Arm Front-Back", -80f), new D("N Forearm Stretch", 10f),
            new D("F Arm Down-Up", 20f), new D("F Arm Front-Back", -80f), new D("F Forearm Stretch", 10f),
        };
        // 들기 끝(놓기 직전) — 몸을 거의 세움, 팔이 앞·위로
        static readonly D[] PLift =
        {
            new D("Spine Front-Back", -5f), new D("Neck Nod Down-Up", 5f),
            new D("N Arm Down-Up", 30f), new D("N Arm Front-Back", -70f), new D("F Arm Down-Up", 30f), new D("F Arm Front-Back", -70f),
        };
        // 뒤로 손 — 팔을 뒤로(Arm Front-Back + = 뒤)
        static readonly D[] PReachBack =
        {
            new D("Spine Front-Back", -10f), new D("Neck Nod Down-Up", -5f),
            new D("N Arm Front-Back", 30f), new D("N Forearm Stretch", -10f), new D("F Arm Front-Back", 30f), new D("F Forearm Stretch", -10f),
        };
        // 앉기 직전 — 앞으로 숙여 무게를 팔걸이에
        static readonly D[] PPreSit =
        {
            new D("Spine Front-Back", -20f), new D("Chest Front-Back", -8f), new D("Neck Nod Down-Up", -5f),
            new D("N Arm Front-Back", 35f), new D("N Forearm Stretch", -20f), new D("F Arm Front-Back", 35f), new D("F Forearm Stretch", -20f),
        };
        // 털썩(앉기 기준) — 손이 무릎·팔걸이로 내려옴
        static readonly D[] PThud = { new D("Spine Front-Back", -5f), new D("N Arm Down-Up", 5f), new D("F Arm Down-Up", 5f), new D("F Forearm Stretch", 10f) };

        // 두 D 배열을 이름마다 섞음(없는 이름 = 0°)
        static D[] Mix(D[] a, D[] b, float u)
        {
            float V(D[] ds, string n) { foreach (var d in ds) if (d.m == n) return d.deg; return 0f; }
            return a.Select(x => x.m).Concat(b.Select(x => x.m)).Distinct().Select(n => new D(n, Mathf.Lerp(V(a, n), V(b, n), u))).ToArray();
        }

        static void SetAbs(Dictionary<string, float> m, string name, float v) { if (MuscleIndex.ContainsKey(name)) m[name] = v; }

        static void AddDeg(Dictionary<string, float> m, string name, float deg)
        {
            if (!MuscleIndex.TryGetValue(name, out int mi)) return;
            m.TryGetValue(name, out float v);
            m[name] = FromDeg(mi, ToDeg(mi, v) + deg);
        }

        // 선 자세 바탕 — 앉기 근육에서 다리(절대값)·몸통·목·머리(0 = 곧게)만 바꿈. 팔은 MeasureStand가 늘어뜨림으로 푼다
        static Dictionary<string, float> StandBase(Rig r)
        {
            var m = new Dictionary<string, float>(r.sit);
            foreach (var side in new[] { "Left", "Right" })
            {
                SetAbs(m, side + " Upper Leg Front-Back", StandThigh); SetAbs(m, side + " Upper Leg In-Out", 0f); SetAbs(m, side + " Upper Leg Twist In-Out", 0f);
                SetAbs(m, side + " Lower Leg Stretch", StandKnee); SetAbs(m, side + " Lower Leg Twist In-Out", 0f);
                SetAbs(m, side + " Foot Up-Down", 0f); SetAbs(m, side + " Foot Twist In-Out", 0f); SetAbs(m, side + " Toes Up-Down", 0f);
            }
            foreach (var part in new[] { "Spine", "Chest", "UpperChest" })
            {
                SetAbs(m, part + " Front-Back", 0f); SetAbs(m, part + " Left-Right", 0f); SetAbs(m, part + " Twist Left-Right", 0f);
            }
            foreach (var n in new[] { "Neck Nod Down-Up", "Neck Tilt Left-Right", "Neck Turn Left-Right", "Head Nod Down-Up", "Head Tilt Left-Right", "Head Turn Left-Right" }) SetAbs(m, n, 0f);
            return m;
        }

        // 선 몸 방향 — 얼굴 dir(수평), pitch° 앞으로 숙임(+ = 몸 위가 앞으로)
        static Quaternion Upright(Vector3 dir, float pitch = 0f)
        {
            var d = Flat(dir);
            if (d.sqrMagnitude < 1e-8f) d = Vector3.forward;
            d.Normalize();
            return Quaternion.AngleAxis(pitch, Vector3.Cross(Vector3.up, d)) * Quaternion.LookRotation(d, Vector3.up);
        }

        static Vector3 FaceLerp(Vector3 a, Vector3 b, float u)
        {
            a = Flat(a).normalized; b = Flat(b).normalized;
            return Quaternion.AngleAxis(Vector3.SignedAngle(a, b, Vector3.up) * u, Vector3.up) * a;
        }

        struct Goal
        {
            public string side; public bool arm; public Vector3 at; public HumanBodyBones? tip;   // tip = 끝 대신 맞출 관절(반 무릎 무릎 등, 9-99 2차)
            public Goal(string side, bool arm, Vector3 at, HumanBodyBones? tip = null) { this.side = side; this.arm = arm; this.at = at; this.tip = tip; }
        }

        sealed class Stand
        {
            public Dictionary<string, float> m;                  // 선 자세 근육(다리 절대값·몸통 0·팔 늘어뜨림 풀이)
            public float hipY, ankleY, footHalf, thigh, leff;    // 루트 기준(바닥 0): 골반 높이·발목 높이·두 발목 반 간격·골반 ↔ 무릎·골반 ↔ 발목
            public float toe;                                    // 발목 ↔ 발가락 뿌리(Toes) — 없으면 0(9-99 3차 고침 3판, 반 무릎 뒷발끝)
            public float arm, torso, shoulderHalf;               // 어깨(위팔 관절) ↔ 손목(늘어뜨린 팔)·어깨 높이 − 골반 높이·두 어깨 반 간격(선 자세)
            public float armFull;                                // 편 팔 = 위팔 + 아래팔(관절 사이 길이, 9-100 2판 — 늘어뜨린 팔은 팔꿈치가 조금 굽어 짧다)
            public string note = "";
        }

        // 웅크림 자세(9-100 3판) — RiseClips의 CrouchAt이 FK로 만듦. 자리는 골반 관절 기준(루트 local 방향)
        sealed class Crouch
        {
            public float s, lf;                                  // 다리 각(0 웅크림 … 1 섬)·몸통 숙임 몫
            public float hy;                                     // 골반 높이(두 발목이 선 발목 높이에 오게)
            public float thigh, shin, lean, toeF;                // 잰 허벅지(세로 아래에서 앞으로)·정강이(세로에서 앞으로)·몸통(골반 → 목, 세로에서 앞으로) °·발끝이 두 발목 가운데보다 앞(길이)
            public float kneeDeg;                                // 무릎 사이각(°, 180 = 곧게 — master 실측과 같은 꼴)
            public Quaternion q; public Dictionary<string, float> m;
            public Vector3 off;                                  // 골반 − 두 발목 가운데(수평)
            public Vector3[] ank, knee;                          // 골반 → 발목·무릎
        }

        // 본 자리(루트 local)를 Transform에서 바로 — Poser·Sample이 자세를 놓은 직후에 부름. AllBones에 없는 본(UpperLeg·Neck)도 잰다(9-100 4판)
        static bool TryBone(Rig r, HumanBodyBones b, out Vector3 x)
        {
            var t = r.anim.GetBoneTransform(b);
            x = t != null ? r.root.InverseTransformPoint(t.position) : Vector3.zero;
            return t != null;
        }

        // 무릎 사이각 평균(°, 180 = 곧게) — 자세를 놓은 직후
        static float KneeIn(Rig r)
        {
            float a = 0f; int c = 0;
            foreach (var (u, l, f) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
                if (TryBone(r, u, out var ux) && TryBone(r, l, out var lx) && TryBone(r, f, out var fx)) { a += Vector3.Angle(ux - lx, fx - lx); c++; }
            return c > 0 ? a / c : float.NaN;
        }

        // 닿은 점(9-99 3차) — 팔다리(0 왼 · 1 오른)의 관절 tip(손목·팔꿈치·무릎·발목)이 t0 ~ t1 동안 at에 고정. 9-99 2차 '디딘 발'을 넓힘
        sealed class Contact
        {
            public int side; public bool arm; public HumanBodyBones tip; public float t0, t1; public Vector3 at;
            public Contact(int side, bool arm, HumanBodyBones tip, float t0, float t1, Vector3 at) { this.side = side; this.arm = arm; this.tip = tip; this.t0 = t0; this.t1 = t1; this.at = at; }
        }
        static HumanBodyBones Bone(int side, HumanBodyBones left, HumanBodyBones right) => side == 0 ? left : right;

        sealed class RiseInfo
        {
            public float miss; public string missAt = "";        // 목표점 풀이 최대 어긋남
            public float lastMax, lastSum; public string lastWhat = "";   // 마지막 풀이의 어긋남 최대·제곱 합(/hs²)
            public readonly List<Contact> contacts = new List<Contact>();   // 닿은 점(디딘 발·짚은 손·팔꿈치·바닥 무릎)
            public readonly List<string> rescued = new List<string>();   // 풀이 뒤 바닥 아래 팔다리 바로잡음
            public int rescuedQuiet;                             // 일어서기 사이 열쇠에서 바로잡은 수(로그엔 수만)
            public Dictionary<HumanBodyBones, Vector3> last;     // 마지막 풀이 결과 관절(루트 local)
            public readonly List<(string what, float t, IList<Goal> goals)> hands = new List<(string, float, IList<Goal>)>();   // 손 검사 시각·목표
            public string getUpKeys = "", getUpPlan = "", denseAt = "", anchorNote = ""; public float denseMiss;   // 일어서기 로그
            public float ankleY, squatY;                         // 선 발목 높이·웅크림(충격) 골반 높이(9-100 팝업 로그)
            public float standHipY, leff;                        // 선 골반 높이·골반 ↔ 발목(9-100 4판 실측 줄)
            public readonly List<string> standMiss = new List<string>();   // 서 있는 열쇠(걷기 ~ 앉기 직전) 목표 어긋남 > ReachWarn/2(9-100 4판)
            public string plantWorst = "";                       // PlantFix 가장 큰 어긋남의 시각·관절
            public readonly List<(float t0, float t1, HumanBodyBones a, HumanBodyBones b)> anchors = new List<(float, float, HumanBodyBones, HumanBodyBones)>();   // 몸무게 받는 닿은 점(두 관절 가운데를 루트로 고정, 9-99 3차 고침 · 9-100 두 손·두 발)
            public void AddFoot(int side, float t0, float t1, Vector3 at) => contacts.Add(new Contact(side, false, Bone(side, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot), t0, t1, at));
        }

        // 목표점 풀이 — 근육 m·방향 q로 골반 관절을 hips에 두고 goals 팔다리 끝(손목·발목)을 목표점으로(LimbJob 근육 3개씩, 격자 단계는 SolveLie와 같은 꼴).
        //   m을 고치고 몸 중심을 돌려준다(팔다리가 바뀌면 질량 중심이 옮겨 — 끝에 골반을 다시 맞춤). 어긋남 최대는 ri에
        //   local(9-99 3차 — 일어서기 사이 열쇠): 전 범위 격자를 건너뛰고 지금 근육(앞뒤 열쇠 섞음) 둘레만 — 열쇠마다 다른 풀이 갈래로 튀지 않게.
        //   note가 거짓이면 바로잡음을 로그 목록 대신 수로만 센다. 목표가 없으면 골반 맞춤 + 바닥 아래 팔다리 바로잡기만
        //   foot: 다리 job에 발목(9-99 3차 — 일어서기). quick: 몸 찾기 시험용(굵은 단만). track이 거짓이면 전체 최대 어긋남(ri.miss)에 넣지 않음
        static Vector3 Reach(Rig r, Dictionary<string, float> m, Quaternion q, Vector3 hips, IList<Goal> goals, RiseInfo ri, string what, bool local = false, bool note = true,
            bool foot = false, bool quick = false, bool track = true)
        {
            ri.lastMax = 0f; ri.lastSum = 0f; ri.lastWhat = "";
            var p = PlaceHips(r, m, q, hips, false);
            var jobs = new List<Job>();
            if (goals != null && goals.Count > 0)
            {
                var bs = r.poser.Begin(m, p, q);
                foreach (var g in goals)
                {
                    var j = LimbJob(m, g.side, g.arm, ReachReg, foot);
                    j.target = g.at;
                    if (g.tip.HasValue) { j.tip = g.tip.Value; j.name = BoneName(j.tip); }
                    j.bestCost = Cost(r, j, j.best, bs, 0f);
                    jobs.Add(j);
                }
                System.Func<Dictionary<HumanBodyBones, Vector3>, float> zero = _ => 0f;
                var grid = local ? Step10 : AbsGrid;
                if (foot) Stage(r, m, jobs, zero, 3, -1, grid, !local);
                Stage(r, m, jobs, zero, 0, 1, grid, !local);
                Stage(r, m, jobs, zero, 0, 1, Step10);
                Stage(r, m, jobs, zero, 2, -1, grid, !local);
                if (foot) Stage(r, m, jobs, zero, 3, -1, grid, !local);
                if (!quick)
                {
                    Stage(r, m, jobs, zero, 0, 1, Step05);
                    Stage(r, m, jobs, zero, 2, -1, Step05);
                    if (foot) Stage(r, m, jobs, zero, 3, -1, Step05);
                    Stage(r, m, jobs, zero, 0, 1, Step025);
                    Stage(r, m, jobs, zero, 2, -1, Step025);
                    if (foot) Stage(r, m, jobs, zero, 3, -1, Step025);
                }
                p = PlaceHips(r, m, q, hips, false);
            }
            {   // 목표가 없는 팔다리(반 무릎의 팔 등)가 바닥 아래면 바로잡음(9-99 2차)
                var n = Rescue(r, m, p, q, _ => 0f, GArms | GLegs, foot);
                if (n != null) { if (note) ri.rescued.Add($"{what} {n}"); else ri.rescuedQuiet++; p = PlaceHips(r, m, q, hips, false); }
            }
            var after = r.poser.Begin(m, p, q);
            ri.last = after;
            foreach (var j in jobs)
            {
                float d = after.TryGetValue(j.tip, out var x) ? (x - j.target.Value).magnitude : float.PositiveInfinity;
                if (d > ri.lastMax) { ri.lastMax = d; ri.lastWhat = j.name; }
                ri.lastSum += float.IsInfinity(d) ? 1f : (d / r.hs) * (d / r.hs);
                if (track && d > ri.miss) { ri.miss = d; ri.missAt = $"{what} {j.name}"; }
            }
            return p;
        }

        // 두 근육 사전을 섞음(한쪽에 없는 이름은 다른 쪽 값)
        static Dictionary<string, float> MixM(Dictionary<string, float> a, Dictionary<string, float> b, float u)
        {
            var m = new Dictionary<string, float>(a);
            foreach (var kv in b) m[kv.Key] = a.TryGetValue(kv.Key, out var x) ? Mathf.Lerp(x, kv.Value, u) : kv.Value;
            return m;
        }

        // 선 자세 재기 — StandBase로 가장 낮은 부위를 바닥에 놓고 팔을 늘어뜨림(손 = 어깨 바깥·골반 높이 아래)으로 푼 뒤 골반·발목 높이 등을 잰다
        static Stand MeasureStand(Rig r, RiseInfo ri)
        {
            float hs = r.hs;
            var st = new Stand { m = StandBase(r) };
            Vector3 f = Flat(r.fwd).normalized, rt = Vector3.Cross(Vector3.up, f);
            var q = Upright(f);
            var p = PlaceHips(r, st.m, q, Vector3.zero, true);
            var bs = r.poser.Begin(st.m, p, q);
            Vector3 hips = bs[HumanBodyBones.Hips];
            var goals = new List<Goal>();
            foreach (var (side, sg, ua) in new[] { ("Left", -1f, HumanBodyBones.LeftUpperArm), ("Right", 1f, HumanBodyBones.RightUpperArm) })
                if (bs.TryGetValue(ua, out var sh))
                    goals.Add(new Goal(side, true, Flat(sh) + rt * sg * HangOut * hs + f * HangFwd * hs + Vector3.up * (hips.y - HangDown * hs)));
            Reach(r, st.m, q, hips, goals, ri, "선 팔");
            p = PlaceHips(r, st.m, q, new Vector3(hips.x, 0f, hips.z), true);
            bs = r.poser.Begin(st.m, p, q);
            hips = bs[HumanBodyBones.Hips];
            Vector3 fl = bs[HumanBodyBones.LeftFoot], fr = bs[HumanBodyBones.RightFoot];
            st.hipY = hips.y; st.ankleY = (fl.y + fr.y) * 0.5f;
            st.footHalf = Mathf.Abs(Vector3.Dot(fr - fl, rt)) * 0.5f;
            st.thigh = ((bs[HumanBodyBones.LeftLowerLeg] - hips).magnitude + (bs[HumanBodyBones.RightLowerLeg] - hips).magnitude) * 0.5f;
            st.leff = ((fl - hips).magnitude + (fr - hips).magnitude) * 0.5f;
            st.toe = bs.TryGetValue(HumanBodyBones.LeftToes, out var toeL) && bs.TryGetValue(HumanBodyBones.RightToes, out var toeR) ? ((toeL - fl).magnitude + (toeR - fr).magnitude) * 0.5f : 0f;
            Vector3 sl = bs[HumanBodyBones.LeftUpperArm], sr = bs[HumanBodyBones.RightUpperArm];
            st.torso = (sl.y + sr.y) * 0.5f - hips.y;
            st.arm = ((bs[HumanBodyBones.LeftHand] - sl).magnitude + (bs[HumanBodyBones.RightHand] - sr).magnitude) * 0.5f;
            st.shoulderHalf = Mathf.Abs(Vector3.Dot(sr - sl, rt)) * 0.5f;
            st.armFull = st.arm;
            if (bs.TryGetValue(HumanBodyBones.LeftLowerArm, out var el) && bs.TryGetValue(HumanBodyBones.RightLowerArm, out var er))
                st.armFull = ((el - sl).magnitude + (bs[HumanBodyBones.LeftHand] - el).magnitude + (er - sr).magnitude + (bs[HumanBodyBones.RightHand] - er).magnitude) * 0.5f;
            st.note = $"선 자세 골반 높이 {st.hipY:F3}·발목 {st.ankleY:F3}·두 발 반 간격 {st.footHalf:F3}·골반 ↔ 무릎 {st.thigh:F3}·골반 ↔ 발목 {st.leff:F3}·발목 ↔ 발가락 뿌리 {st.toe:F3}·팔 {st.arm:F3}(편 팔 {st.armFull:F3})·몸통 {st.torso:F3}·어깨 반 간격 {st.shoulderHalf:F3}";
            return st;
        }

        // 걷는 골반 높이 — 선 높이에서, 골반 ↔ 발목(디딘 발·띄운 발)이 선 다리 길이 × LegReach를 넘지 않게 내림(최대 HipDropMax)
        static float WalkHipY(Stand st, Vector3 hc, Vector3 fa, Vector3 fb, float hs)
        {
            float y = st.hipY, L = st.leff * LegReach;
            foreach (var f in new[] { fa, fb })
            {
                float h = Flat(hc - f).magnitude;
                y = Mathf.Min(y, f.y + (h < L ? Mathf.Sqrt(L * L - h * h) : 0f));
            }
            return Mathf.Max(y, st.hipY - HipDropMax * hs);
        }

        static float PathLen(IList<Vector3> pts) { float L = 0f; for (int i = 1; i < pts.Count; i++) L += (pts[i] - pts[i - 1]).magnitude; return L; }

        static (Vector3 p, Vector3 dir) PathAt(IList<Vector3> pts, float d)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                float l = (pts[i] - pts[i - 1]).magnitude;
                if (d <= l || i == pts.Count - 1)
                {
                    var dir = l > 1e-6f ? (pts[i] - pts[i - 1]) / l : Vector3.forward;
                    return (pts[i - 1] + dir * Mathf.Clamp(d, 0f, l), dir);
                }
                d -= l;
            }
            return (pts[0], Vector3.forward);
        }

        // 걷는 길(골반 수평) — 곧게, 아니면 가운데를 넘어진 쪽 바깥으로 WalkRound씩 밀어 돌아감. 넘어진 의자(80°, 좌석·팔걸이 포함)와 발 높이·무릎 높이에서
        //   WalkClear 넘게 떨어지는 첫 길, 없으면 가장 넓은 길(로그에 여유)
        static (List<Vector3> pts, float clear, string note) PlanWalk(Rig r, int k, Vector3 a, Vector3 b)
        {
            float hs = r.hs;
            Vector3 near = r.Near(k), mid = (a + b) * 0.5f;
            var cands = new List<(List<Vector3> pts, string name)> { (new List<Vector3> { a, b }, "곧게") };
            for (int i = 1; i <= 4; i++) cands.Add((new List<Vector3> { a, mid + near * WalkRound * i * hs, b }, $"바깥으로 {WalkRound * i:F2} hs 돌아"));
            (List<Vector3> pts, float clear, string note) best = (null, float.MinValue, "");
            foreach (var c in cands)
            {
                float cl = WalkMin(r, k, c.pts);
                if (cl >= WalkClear * hs) return (c.pts, cl, c.name);
                if (cl > best.clear) best = (c.pts, cl, c.name);
            }
            return best;
        }

        static float WalkMin(Rig r, int k, List<Vector3> pts)
        {
            float hs = r.hs, L = PathLen(pts), best = float.MaxValue;
            int n = Mathf.Max(2, Mathf.CeilToInt(L / (0.05f * hs)));
            for (int i = 0; i <= n; i++)
            {
                float d = L * i / n;
                if (d < WalkSkip * hs || d > L - WalkSkip * hs) continue;
                var (p, dir) = PathAt(pts, d);
                foreach (float y in new[] { 0.10f, 0.45f }) best = Mathf.Min(best, NearestRise(r, k, AngleDeg, new Vector3(p.x, y * hs, p.z), false).d);
                var kn = p + Flat(dir) * WalkKneeLead * hs;   // 내딛는 무릎(9-100 2판)
                best = Mathf.Min(best, NearestRise(r, k, AngleDeg, new Vector3(kn.x, 0.45f * hs, kn.z), false).d);
            }
            return best == float.MaxValue ? 1f : best;
        }

        // 루트 열쇠(시각 순) → 시각마다 루트 자리·방향(열쇠 사이 Ease)
        static System.Func<float, (Vector3, Quaternion)> RootOf(List<(float t, Vector3 p, Quaternion q, Ease e)> rk)
        {
            return t =>
            {
                for (int i = 1; i < rk.Count; i++)
                    if (t <= rk[i].t)
                    {
                        float u = Shape(rk[i].e, (t - rk[i - 1].t) / Mathf.Max(1e-4f, rk[i].t - rk[i - 1].t));
                        return (Vector3.Lerp(rk[i - 1].p, rk[i].p, u), Quaternion.Slerp(rk[i - 1].q, rk[i].q, u));
                    }
                return (rk[rk.Count - 1].p, rk[rk.Count - 1].q);
            };
        }

        // 몸무게 받는 닿은 점 루트 고정(9-99 3차 고침, master 지시) — 풀이로 닿은 점을 다 맞추지 않고, 클립을 굽고 SampleRate마다 구간별 닿은 점
        //   (segs — 두 관절 a·b의 가운데, 9-100: 두 손 → 두 발)을 재 디딘 순간 자리에서 수평으로 움직인 만큼 루트를 반대로 옮긴다(바닥 지킴의 수평판).
        //   구간이 바뀌면 그때 자리에서 다시 잼(옮김은 이어짐). 마지막 구간 끝 뒤 남은 옮김은 fade초에 걸쳐 0으로(걷기 첫걸음 동안). 다른 닿은 점은 로그로만
        static (System.Func<float, (Vector3, Quaternion)> fn, string note) AnchorRoot(Rig r, float len, System.Func<float, (Vector3, Quaternion)> rootFn,
            List<(float t, Dictionary<string, float> m)> mk, List<(float t0, float t1, HumanBodyBones a, HumanBodyBones b)> segs, float fade,
            out Vector3[] offOut, out Vector3?[] refs)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(len * SampleRate));
            var off = new Vector3[n + 1];
            offOut = off; refs = new Vector3?[segs.Count];
            if (segs.Count == 0) return (rootFn, "없음");
            var tmp = MakeClip(r, "WC_FallAnchor", len, rootFn, mk, false, null);
            float end = segs.Max(x => x.t1);
            Vector3 cur = Vector3.zero, refP = Vector3.zero, endOff = Vector3.zero; int si = -1; bool ended = false;
            float maxOff = 0f, maxAt = 0f;
            for (int i = 0; i <= n; i++)
            {
                float t = len * i / n;
                if (t >= end - 1e-4f)
                {
                    if (!ended) { ended = true; endOff = cur; }
                    off[i] = endOff * (1f - Mathf.Clamp01((t - end) / Mathf.Max(1e-3f, fade)));
                    continue;
                }
                int s = segs.FindIndex(x => t >= x.t0 - 1e-4f && t < x.t1 - 1e-4f);
                if (s >= 0)
                {
                    var bs = Sample(r, tmp, t);
                    bool ha = bs.TryGetValue(segs[s].a, out var xa), hb = bs.TryGetValue(segs[s].b, out var xb);
                    if (ha || hb)
                    {
                        Vector3 x0 = ha && hb ? (xa + xb) * 0.5f : ha ? xa : xb;
                        if (s != si) { si = s; refP = x0 + cur; refs[s] = refP; }
                        cur = Flat(refP - x0);
                    }
                }
                off[i] = cur;
                if (cur.magnitude > maxOff) { maxOff = cur.magnitude; maxAt = t; }
            }
            Object.DestroyImmediate(tmp);
            string note = $"루트 수평 옮김 최대 {maxOff:F3} @{maxAt:F2}s · 끝 {end:F2}s에 남은 옮김 {endOff.magnitude:F3}(뒤 {fade:F2}초에 풂)";
            return (t =>
            {
                var (p, q) = rootFn(t);
                float x = Mathf.Clamp(t / len * n, 0f, n); int i0 = Mathf.Min(n - 1, Mathf.FloorToInt(x));
                return (p + Vector3.Lerp(off[i0], off[i0 + 1], x - i0), q);
            }, note);
        }

        // 디딘 발 고정(9-99 2차) — 근육은 ClampedAuto·루트는 열쇠 사이 보간이라 열쇠에서 맞춘 발목이 열쇠 사이에서 밀린다(1차 0.26 — 반 무릎 → 섬 → 첫 걸음,
        //   들며 한 걸음. PathRescue가 디딘 구간에 넣은 바로잡기 열쇠도 다리를 돌려 발을 옮겼다). 디딘 구간마다 PlantStep초 간격 + 구간 안의 기존 근육 열쇠에서,
        //   그 시각 루트 자리(rootFn)·보간 근육으로 디딘 다리만 발목을 발자국에 다시 풀어 근육 열쇠로 넣는다(루트는 그대로). 풀이 비용에 바닥 벌점이 있어 바닥 위도 지킨다
        static string PlantFix(Rig r, float len, System.Func<float, (Vector3, Quaternion)> rootFn, List<(float t, Dictionary<string, float> m)> mk, RiseInfo ri, float footUntil)
        {
            var tmp = MakeClip(r, "WC_FallPlant", len, rootFn, mk, false, null);
            var curves = AnimationUtility.GetCurveBindings(tmp).Where(b => !b.propertyName.StartsWith("Root"))
                .Select(b => (b.propertyName, AnimationUtility.GetEditorCurve(tmp, b))).ToList();
            Object.DestroyImmediate(tmp);
            var times = new List<float>();
            foreach (var s in ri.contacts)
            {
                for (float t = s.t0 + PlantStep; t < s.t1 - 0.5f * PlantStep; t += PlantStep) times.Add(t);
                foreach (var x in mk) if (x.t > s.t0 + 1e-3f && x.t < s.t1 - 1e-3f) times.Add(x.t);
            }
            var uniq = new List<float>();
            foreach (float t in times.OrderBy(x => x)) if (uniq.Count == 0 || t - uniq[uniq.Count - 1] > 0.01f) uniq.Add(t);
            float worst = 0f; int added = 0, redone = 0, seeded = 0, again = 0; string worstAt = "";
            System.Func<Dictionary<HumanBodyBones, Vector3>, float> zero = _ => 0f;
            var prevSol = new Dictionary<Contact, (float t, float[] v)>();   // 9-100 4판 — 같은 닿은 점의 바로 앞(PlantStep 안) 풀이를 시작점 후보로
            foreach (float t in uniq)
            {
                var act = new List<Contact>();
                foreach (var c in ri.contacts)   // 한 팔다리에 하나만(구간 끝이 맞닿는 두 닿은 점)
                    if (t >= c.t0 - 1e-4f && t <= c.t1 + 1e-4f && !act.Any(a => a.side == c.side && a.arm == c.arm)) act.Add(c);
                if (act.Count == 0) continue;
                int at = mk.FindIndex(x => Mathf.Abs(x.t - t) < 0.006f);
                Dictionary<string, float> m;
                if (at >= 0) { m = mk[at].m; redone++; }
                else
                {
                    m = curves.ToDictionary(c => c.propertyName, c => c.Item2.Evaluate(t));
                    int ins = mk.FindIndex(x => x.t > t);
                    mk.Insert(ins < 0 ? mk.Count : ins, (t, m));
                    added++;
                }
                var (p, q) = rootFn(t);
                var bs = r.poser.Begin(m, p, q);
                var jobs = new List<Job>();
                foreach (var s in act)
                {
                    var j = LimbJob(m, s.side == 0 ? "Left" : "Right", s.arm, ReachReg, t < footUntil);
                    j.tip = s.tip; j.target = s.at;
                    j.bestCost = Cost(r, j, j.best, bs, 0f);
                    jobs.Add(j);
                }
                {   // 4판: 앞 풀이(같은 닿은 점, PlantStep + 0.011초 안)가 더 가까우면 거기서 시작 — 열쇠 사이 근육 섞음이 크게 벗어난 곳(앉기 직전 등)에서 이어 붙잡음
                    bool any = false;
                    for (int n = 0; n < act.Count; n++)
                        if (prevSol.TryGetValue(act[n], out var pv) && t - pv.t <= PlantStep + 0.011f && pv.v.Length == jobs[n].mn.Length)
                        { jobs[n].cur = pv.v; for (int i = 0; i < pv.v.Length; i++) m[jobs[n].mn[i]] = pv.v[i]; any = true; }
                        else jobs[n].cur = jobs[n].best;
                    if (any)
                    {
                        var sb = r.poser.Eval(m);
                        foreach (var j in jobs) { float c = Cost(r, j, j.cur, sb, 0f); if (c < j.bestCost - 1e-7f) { j.bestCost = c; j.best = j.cur; seeded++; } }
                        foreach (var j in jobs) for (int i = 0; i < j.best.Length; i++) m[j.mn[i]] = j.best[i];
                    }
                }
                float miss = 0f; HumanBodyBones missB = HumanBodyBones.Hips;
                for (int round = 0; round < 3; round++)   // 4판: 어긋남이 BodyTry × ReachWarn을 넘으면 같은 단을 두 번까지 더(한 판은 근육을 약 0.275까지만 옮김)
                {
                    if (round > 0) again++;
                    Stage(r, m, jobs, zero, 0, 1, Step10);
                    Stage(r, m, jobs, zero, 0, 1, Step10);
                    Stage(r, m, jobs, zero, 2, -1, Step10);
                    Stage(r, m, jobs, zero, 3, -1, Step10);   // 발목(일어서기 다리 — 넷째 근육이 없으면 건너뜀)
                    Stage(r, m, jobs, zero, 0, 1, Step05);
                    Stage(r, m, jobs, zero, 2, -1, Step05);
                    Stage(r, m, jobs, zero, 0, 1, Step025);
                    Stage(r, m, jobs, zero, 2, -1, Step025);
                    Stage(r, m, jobs, zero, 3, -1, Step025);
                    var after = r.poser.Eval(m);
                    miss = 0f;
                    foreach (var j in jobs) if (after.TryGetValue(j.tip, out var x) && (x - j.target.Value).magnitude > miss) { miss = (x - j.target.Value).magnitude; missB = j.tip; }
                    if (miss <= BodyTry * ReachWarn * r.hs) break;
                }
                for (int n = 0; n < act.Count; n++) prevSol[act[n]] = (t, (float[])jobs[n].best.Clone());
                if (miss > worst) { worst = miss; worstAt = $"{t:F2}s {BoneName(missB)}"; }
            }
            ri.plantWorst = worstAt;
            return $"닿은 점 고정 — 열쇠 {added}개 넣고 {redone}개 다시 풂(앞 풀이에서 시작 {seeded}·더 푼 판 {again}), 관절 ↔ 닿은 자리 최대 {worst:F3}" + (worstAt != "" ? $"({worstAt})" : "");
        }

        // 일어나기 검사(9-99) — 몸 + 팔 레이어(인게임과 같음)
        //   ① 구간별 통과: 골반·머리·무릎·발 ↔ 의자(그 시각 RiseDeg — 되세우는 동안 포함, 좌석·팔걸이 더함). 시각 = 초당 CheckRate + 의자 곡선 열쇠 시각.
        //      앉기 구간은 발·좌석을 뺀다(발은 발판으로, 골반은 좌석으로 가는 게 정상), 끝 SettleSkip은 뺌
        //   ② 바닥 여유(9-97) ③ 손 ↔ 잡는 곳(잡기·놓기·앉기 직전, 손목 관절) ④ 디딘 발 수평 미끄러짐(디딘 구간마다 처음 자리에서)
        //   ⑤ 앉기 전 골반 ↔ 좌석 윗면(앞 모서리에서 EdgeZone 안에 골반이 오면 높이 − 엉덩이 살 HipFloor)
        static readonly string[] RiseSeg = { "일어서기", "걷기", "세우기", "돌아서기", "앉기" }, RiseSegEn = { "getting up", "walking", "righting the chair", "turning", "sitting down" };
        static int CheckRise(Rig r, Var v, AnimationClip body, AnimationClip arms, Guard guard, RiseInfo ri, string place, string fix, StringBuilder log)
        {
            float hs = r.hs; int k = v.k, b = v.b;
            float[] segT = { 0f, RWalkT, RGrabT, RLiftEnd, RTurnEnd, RiseSec - SettleSkip };
            var pass = new (float d, string what, float t)[RiseSeg.Length];
            for (int i = 0; i < pass.Length; i++) pass[i] = (float.MaxValue, "", 0f);
            var floor = new FloorStat();
            var clip = Merged(body, arms);
            var times = new List<float>();
            int n = Mathf.CeilToInt(RiseSec * CheckRate);
            for (int i = 0; i <= n; i++) times.Add(RiseSec * i / n);
            foreach (var c in RiseChairKeys) times.Add(RGrabT + c.t);
            times = times.Distinct().OrderBy(x => x).ToList();
            Vector3 edge = r.m2r.MultiplyPoint3x4(new Vector3(0f, WheelchairFit.SeatRailY + WheelchairFit.SeatTubeR, WheelchairFit.SeatZ1));   // 좌석 앞 모서리 윗면(루트)
            float cs = r.m2r.MultiplyVector(Vector3.forward).magnitude;
            (float d, float t) seat = (float.MaxValue, 0f);
            foreach (float t in times)
            {
                var bones = Sample(r, clip, t);
                floor.Add(r, bones, t);
                if (t >= RTurnEnd && t <= RPreSit && bones.TryGetValue(HumanBodyBones.Hips, out var hp) && Vector3.Dot(hp - edge, r.fwd) < EdgeZone * cs)
                {
                    float m = hp.y - edge.y - HipFloor * hs;
                    if (m < seat.d) seat = (m, t);
                }
                if (t > segT[segT.Length - 1]) continue;
                int sg = 0; while (sg < RiseSeg.Length - 1 && t >= segT[sg + 1]) sg++;
                bool sitting = sg == RiseSeg.Length - 1;
                float deg = RiseDeg(b, t);
                foreach (var hb in ClearBones)
                {
                    if (sitting && (hb == HumanBodyBones.LeftFoot || hb == HumanBodyBones.RightFoot)) continue;
                    if (!bones.TryGetValue(hb, out var p)) continue;
                    var nr = NearestRise(r, k, deg, p, sitting);
                    if (nr.d < pass[sg].d) pass[sg] = (nr.d, $"{BoneName(hb)} ↔ {nr.prim}", t);
                }
            }
            // 손
            var warn = new List<string>();
            var handNotes = new List<string>();
            foreach (var h in ri.hands)
            {
                var bones = Sample(r, clip, h.t);
                var parts = new List<string>();
                foreach (var g in h.goals)
                {
                    var hb = g.side == "Left" ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
                    string hn = g.side == "Left" ? "왼손" : "오른손";
                    float d = bones.TryGetValue(hb, out var x) ? (x - g.at).magnitude : float.NaN;
                    parts.Add($"{hn} {d:F3}");
                    if (!(d <= GrabWarn * hs)) warn.Add($"fall: WARN {v.tag}: the {(g.side == "Left" ? "left" : "right")} hand is {d:F3} from its {h.what} point at {h.t:F2}s");   // NaN(손 본 없음)도 WARN
                }
                handNotes.Add($"{h.what} @{h.t:F2}s {string.Join(" ", parts)}");
            }
            // 닿은 점(디딘 발·짚은 손·발끝) — 닿은 동안 처음 자리에서 수평으로 움직인 최대. 걷기 뒤 발은 '디딘 발' 줄, 일어서기(걷기 전에 시작) 것은 '팝업' 줄
            (float d, string what) slide = (0f, ""), touch = (0f, ""), anch = (0f, ""), popHand = (0f, ""), popFoot = (0f, "");
            var popHandS = new float[2];   // 손 고정 미끄러짐 왼·오른(9-100 2판)
            Contact slideC = null;         // 가장 많이 미끄러진 디딘 발(9-100 4판 — 아래 시각별 자취)
            foreach (var s in ri.contacts)
            {
                if (s.t1 - s.t0 < 1e-3f) continue;
                Vector3? p0 = null; float worst = 0f;
                for (float t = s.t0; ; t += 1f / CheckRate)
                {
                    float tt = Mathf.Min(t, s.t1);
                    if (!Sample(r, clip, tt).TryGetValue(s.tip, out var x)) break;
                    if (p0 == null) p0 = x;
                    worst = Mathf.Max(worst, Flat(x - p0.Value).magnitude);
                    if (tt >= s.t1) break;
                }
                string nm = $"{BoneName(s.tip)} {s.t0:F2}~{s.t1:F2}s";
                bool getUp = s.t0 < RWalkT - 1e-3f;
                bool isAnchor = ri.anchors.Any(a => (a.a == s.tip || a.b == s.tip) && Mathf.Abs(a.t0 - s.t0) < 1e-3f);
                if (!getUp && !s.arm && (s.tip == HumanBodyBones.LeftFoot || s.tip == HumanBodyBones.RightFoot) && worst > slide.d) { slide = (worst, nm); slideC = s; }   // 디딘 발 = 걷기 시작 뒤(걷기·들기·앉기 직전)
                if (getUp && isAnchor && worst > anch.d) anch = (worst, nm);
                if (getUp && !isAnchor && worst > touch.d) touch = (worst, nm);
                if (s.arm && Mathf.Abs(s.t0 - RProne) < 1e-3f) { popHandS[s.side] = Mathf.Max(popHandS[s.side], worst); if (worst > popHand.d) popHand = (worst, nm); }    // 손 고정(엎드림 ~ 손 뗌)
                if (!s.arm && Mathf.Abs(s.t0 - RLand) < 1e-3f && worst > popFoot.d) popFoot = (worst, nm);    // 착지 ~ 걷기 두 발
            }
            // 팝업(9-100) — 공중 발목 최고, 착지 두 발목 높이, 웅크림 골반 최저(착지 ~ 일어남 첫 열쇠).
            //   9-100 2판: 좌우를 따로 적음(1판은 큰 쪽 하나만 — 두 발이 거의 같은 높이라 같으면 먼저 본 '왼'이 남아 오른 변형에서도 '왼'이었다. 넘어진 쪽은 누운 자세에만 남고
            //   엎드림부터는 좌우 대칭이라 네 변형 수치가 같은 건 정상 — 좌우 거울 변형이면 왼·오른 값이 서로 바뀌어야 한다)
            var airTop = new (float y, float t)[] { (float.MinValue, 0f), (float.MinValue, 0f) };
            for (float t = RTakeoff; t <= RLand + 1e-4f; t += 1f / SampleRate)
            {
                var ab = Sample(r, clip, t);
                for (int i = 0; i < 2; i++)
                    if (ab.TryGetValue(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot, out var fx) && fx.y > airTop[i].y) airTop[i] = (fx.y, t);
            }
            var lb = Sample(r, clip, RLand);
            float landL = lb.TryGetValue(HumanBodyBones.LeftFoot, out var lfx) ? lfx.y : float.NaN, landR = lb.TryGetValue(HumanBodyBones.RightFoot, out var rfx) ? rfx.y : float.NaN;
            (float y, float t) sqLow = (float.MaxValue, 0f);
            for (float t = RLand; t <= RRiseT[0] + 1e-4f; t += 1f / SampleRate)
                if (Sample(r, clip, t).TryGetValue(HumanBodyBones.Hips, out var hx) && hx.y < sqLow.y) sqLow = (hx.y, t);
            var gu0 = guard.MaxIn(0f, RTakeoff); var gu1 = guard.MaxIn(RLand, RWalkT);
            var gu = gu0.d >= gu1.d ? gu0 : gu1;   // 공중(뜀 ~ 착지)은 뺌
            // 9-100 4판 실측 — 굽은 클립(몸 + 팔)에서 시각마다 골반 높이(선 골반 몫)·무릎 사이각(180 = 곧게)·몸통 숙임(골반 → 머리, 세로에서)·두 손 중 낮은 높이
            var crT = new List<float> { 0.90f, 0.96f, RApex + 0.02f, RLand, 0.5f * (RLand + RSquat), RSquat };
            crT.AddRange(RRiseT); crT.Add(RStand);
            var crM = new List<string>();
            foreach (float t in crT)
            {
                var cb = Sample(r, clip, t);
                float hy = cb.TryGetValue(HumanBodyBones.Hips, out var hx2) ? hx2.y : float.NaN;
                float lean = TryBone(r, HumanBodyBones.Hips, out var hb2) && TryBone(r, HumanBodyBones.Head, out var hd2) ? Vector3.Angle(hd2 - hb2, Vector3.up) : float.NaN;
                float hand = Mathf.Min(cb.TryGetValue(HumanBodyBones.LeftHand, out var lh) ? lh.y : float.NaN, cb.TryGetValue(HumanBodyBones.RightHand, out var rh) ? rh.y : float.NaN);
                crM.Add($"{t:F2}s 골반 {hy:F3}({hy / Mathf.Max(1e-4f, ri.standHipY):P0})·무릎 {KneeIn(r):F0}°·숙임 {lean:F0}°·손 {hand:F3}");
            }
            // 가장 많이 미끄러진 디딘 발 — 시각별 디딘 자리 ↔ 실제(수평)·발목 높이·골반 ↔ 발목 / 선 다리(1 넘으면 다리가 못 닿음)
            var trace = new List<string>();
            if (slideC != null)
            {
                var ts = new List<float>();
                for (float t = slideC.t0; t < slideC.t1 - 1e-3f; t += 0.1f) ts.Add(t);
                foreach (float t in new[] { RTurnEnd, RReachBack, 0.5f * (RReachBack + RPreSit), RPreSit }) if (t > slideC.t0 && t <= slideC.t1 + 1e-4f) ts.Add(t);
                ts.Add(slideC.t1);
                foreach (float t in ts.Distinct().OrderBy(x => x))
                {
                    var sb = Sample(r, clip, t);
                    if (!sb.TryGetValue(slideC.tip, out var fx) || !sb.TryGetValue(HumanBodyBones.Hips, out var hp)) continue;
                    trace.Add($"{t:F2}s {Flat(fx - slideC.at).magnitude:F3}/{fx.y:F3}/{(hp - fx).magnitude / Mathf.Max(1e-4f, ri.leff):F2}");
                }
            }
            Object.DestroyImmediate(clip);

            string thr = $"문턱 {PassWarn * hs:F3}";
            log.AppendLine($"fall: {v.tag} 일어나기 — {place}");
            log.AppendLine($"fall: {v.tag} 일어나기 통과 — " + string.Join(" · ", Enumerable.Range(0, RiseSeg.Length).Select(i =>
                pass[i].what == "" ? $"{RiseSeg[i]} —" : $"{RiseSeg[i]} {pass[i].d:F3}({pass[i].what} @{pass[i].t:F2}s)")) +
                $" / {segT[1]:F2}·{segT[2]:F2}·{segT[3]:F2}·{segT[4]:F2}초에 나눔, 앉기는 발·좌석 뺌·{segT[5]:F2}초까지, 의자 {RiseChairNote(b)} 열쇠 시각 포함, {thr}");
            log.AppendLine($"fall: {v.tag} 일어나기 손 — " + string.Join(" · ", handNotes) + $" (손목 관절 ↔ 잡는 곳, 문턱 {GrabWarn * hs:F3})");
            log.AppendLine($"fall: {v.tag} 일어나기 발·앉기 — 디딘 발 수평 미끄러짐 최대 {slide.d:F3}" + (slide.what != "" ? $"({slide.what})" : "") + $"(문턱 {SlideWarn * hs:F3}) · " +
                (seat.d < float.MaxValue ? $"앉기 전 골반 ↔ 좌석 앞 모서리 윗면 최소 여유 {seat.d:F3} @{seat.t:F2}s(골반 높이 − 윗면 − 엉덩이 살 {HipFloor * hs:F3}, 문턱 {-FloorTol * hs:F3})" : "앉기 전 골반이 좌석 앞 모서리 위에 오지 않음") +
                (trace.Count > 0 ? $" · 그 발 자취(디딘 자리 ↔ 실제 수평/발목 높이/골반 ↔ 발목 ÷ 선 다리 {ri.leff:F3}) {string.Join(" · ", trace)}" : "") +
                $" · 서 있는 열쇠 목표 어긋남(> {0.5f * ReachWarn * hs:F3}) {(ri.standMiss.Count > 0 ? string.Join(" · ", ri.standMiss) : "없음")}" +
                $" · 닿은 점 고정 가장 큰 어긋남 {(ri.plantWorst != "" ? ri.plantWorst : "—")}");
            log.AppendLine($"fall: {v.tag} 일어나기 웅크림 실측 — " + string.Join(" · ", crM) + $" (선 골반 {ri.standHipY:F3}, 무릎 = 허벅지 ↔ 정강이 사이각 180 = 곧게, 숙임 = 골반 → 머리가 세로에서, 손 = 두 손목 중 낮은 높이)");
            log.AppendLine($"fall: {v.tag} 일어나기 팝업 — 엎드림 @{RProne:F2}s · 손 고정 미끄러짐 왼 {popHandS[0]:F3}·오른 {popHandS[1]:F3}" +
                $" · 공중 {RTakeoff:F2}~{RLand:F2}s(발 최고 왼 {airTop[0].y:F3} @{airTop[0].t:F2}s·오른 {airTop[1].y:F3} @{airTop[1].t:F2}s, 넘어진 쪽 {(k == 0 ? "왼" : "오른")})" +
                $" · 착지 두 발 높이 {landL:F3}/{landR:F3}(선 발목 {ri.ankleY:F3})" +
                $" · 웅크림 골반 최저 {sqLow.y:F3} @{sqLow.t:F2}s(충격 열쇠 계획 {ri.squatY:F3})" +
                $" · 착지 ~ 섬 발 미끄러짐 최대 {popFoot.d:F3}" + (popFoot.what != "" ? $"({popFoot.what})" : "") +
                $" / 미끄러짐 문턱 {SlideWarn * hs:F3} · 열쇠(닿은 점 목표 어긋남 최대) {ri.getUpKeys} · 사이 열쇠({GetUpStep:F2}초) 닿은 점 어긋남 최대 {ri.denseMiss:F3}" + (ri.denseAt != "" ? $"({ri.denseAt})" : "") +
                $" · 몸무게 받는 점(루트 고정: 두 손 가운데 → 두 발 가운데) 미끄러짐 최대 {anch.d:F3}" + (anch.what != "" ? $"({anch.what})" : "") + $"({ri.anchorNote})" +
                $" · 다른 닿은 점(발끝) 미끄러짐 최대 {touch.d:F3}" + (touch.what != "" ? $"({touch.what})" : "") + "(로그만)" +
                $" · 바닥 지킴(공중 뺌) 최대 {gu.d:F3}" + (gu.d > 0f ? $" @{gu.t:F2}s" : "") + $"(문턱 {GetUpLift * hs:F3}) / {ri.getUpPlan}");
            log.AppendLine($"fall: {v.tag} 일어나기 바닥 — {floor.Note} · {guard.Note} · {fix}");
            int w = 0;
            for (int i = 0; i < RiseSeg.Length; i++)
                if (pass[i].d < PassWarn * hs) { log.AppendLine($"fall: WARN {v.tag}: while {RiseSegEn[i]} the body passes {pass[i].d:F3} from the wheelchair ({pass[i].what} at {pass[i].t:F2}s)"); w++; }
            w += floor.Warn(r, v.tag, "while getting up ", log);
            w += guard.Warn(r, v.tag, "getting up", log);
            foreach (var x in warn) { log.AppendLine(x); w++; }
            if (slide.d > SlideWarn * hs) { log.AppendLine($"fall: WARN {v.tag}: a planted foot slides {slide.d:F3} ({slide.what})"); w++; }
            if (anch.d > SlideWarn * hs) { log.AppendLine($"fall: WARN {v.tag}: while getting up from the floor a weight-bearing contact slides {anch.d:F3} ({anch.what})"); w++; }
            if (gu.d > GetUpLift * hs) { log.AppendLine($"fall: WARN {v.tag}: while getting up from the floor the floor guard lifts the body {gu.d:F3} at {gu.t:F2}s"); w++; }
            if (seat.d < -FloorTol * hs) { log.AppendLine($"fall: WARN {v.tag}: before sitting the hips go {-seat.d:F3} into the seat front edge at {seat.t:F2}s"); w++; }
            return w;
        }
    }
}
#endif
