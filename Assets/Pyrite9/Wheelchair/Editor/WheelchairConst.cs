// Pyrite9 Wheelchair — 이름 상수 + 메뉴 라벨(한·일·영)
#if UNITY_EDITOR
using System.Collections.Generic;

namespace Pyrite9.Wheelchair
{
    public static class WcConst
    {
        public const string Version = "1.2.0";   // README 3종 맨 위·빌드 로그 머리줄과 같이 올린다
        public const string ModelName = "WheelChair";
        public const string HipRefName = "WC_HipRef";
        public const string FollowName = "WC_FollowHips";
        public const string SeatName = "Seat";
        public const string FbtOffsetName = "WC_FBTOffset";   // Seat 밑 — 휠체어 Parent Constraint 소스. 풀 트래킹 밀림 클립이 이 오브젝트의 localPosition.z를 움직인다
        public const string GestureNodeName = "Anim Action Gesture";
        // VR 머리 높이(9-26 D안): 루트 위 Proximity Receiver ↔ Head 뼈 Sender → 블렌드 트리(바닥 앉기 ↔ 올린 앉기). 파라미터는 MA에 선언하지 않는 로컬 이름
        public const string HeadHeightParam = "Pyrite9WC_HeadHeight";
        public const string HeadHeightTree = "Wheelchair Sit Height (Head)";
        public const string HeadHeightTag = "Pyrite9WC_Head";
        // 아래로 따라가기: 앉은 머리 R 아래에 둔 두 번째 Receiver(값 = 앉은 높이에서 내려간 만큼, 앉은 높이 이상이면 0) → 바깥 1D 트리 [위 트리 @0, 내린 앉기 @1m]
        public const string HeadDownParam = "Pyrite9WC_HeadDown";
        public const string HeadDownTree = "Wheelchair Sit Height (Head Down)";
        // VRChat 풀 바디 트래킹 일반 모드(9-41): Action 트래커 상태의 앉기를 골반 높이만큼 올림. 골반 = 트래커라 되먹임 없음
        public const string HipHeightParam = "Pyrite9WC_HipHeight";
        public const string HipHeightTree = "Wheelchair Sit Height (Hip)";
        public const string HipHeightTag = "Pyrite9WC_Hip";
        public const string HipDownParam = "Pyrite9WC_HipDown";
        public const string HipDownTree = "Wheelchair Sit Height (Hip Down)";
        // 드리프트 A — 불꽃(own-model 9-70). 프리팹 파티클·FX 레이어·클립은 개발 도구(Assets/_DistCheck 메뉴 D)가 만든다
        public const string DriftParam = "Wheelchair/Drift";               // 동기화 Bool 1비트 — 본인 쪽 판정 결과, 불꽃 표시는 모두 이것으로
        public const string DriftToggleParam = "Wheelchair/DriftSparks";   // 로컬 저장 Bool — 메뉴 끄는 토글(기본 켬)
        public const string DriftLayerPrefix = "Wheelchair Drift";         // FX 레이어 'Wheelchair Drift Judge'·'Wheelchair Drift Sparks'(불꽃·글로우·타이어 자국)·빌드 때 'Wheelchair Drift Marks Scale'
        // 바닥 고정(own-model 9-73): 동기화 저장 Bool. 켜면 VR 일반 모드가 높이 따라가기 대신 바닥 앉기 + Hold마다 Pose Space('… VR Ground' 상태),
        //   휠체어는 골반을 안 따라감. 상태·전이는 개발 도구(Assets/_DistCheck 메뉴 G)가 배포판 컨트롤러에 넣는다
        public const string GroundParam = "Wheelchair/Ground";
        // 옆으로 넘어지기(own-model 9-70 드리프트 B): 메뉴 토글(로컬 저장)을 켜 두면 드리프트 판정 때 넘어진다.
        //   FX 'Wheelchair Fall Judge'(본인만)가 동기화 Bool을 켜고 몇 초 뒤 끈다 → Action·FX·FBT·뒷좌석이 이 Bool을 본다(WcFall)
        public const string FallParam = "Wheelchair/Fall";                 // 동기화 Bool 1비트, 저장 안 함
        public const string FallArmParam = "Wheelchair/FallArm";           // 로컬 저장 Bool — 메뉴 '넘어지기'(기본 끔)
        public const string FallBackParam = "Wheelchair/FallBack";         // 동기화 Bool 1비트(애니메이터에선 Float — 바깥 1D 트리), 저장 안 함. 0 = 앞으로 가다, 1 = 뒤로 가다 넘어짐(9-94)
        public const string FallDirParam = "Wheelchair/FallDir";           // 동기화 Bool 1비트(애니메이터에선 Float — 1D 트리), 저장 안 함. 0 = 왼쪽, 1 = 오른쪽으로 넘어짐(9-81)
        // 호출벨(own-model 9-87): 오른쪽 팔걸이 앞끝, 손이 닿으면 버튼이 들어가고 종소리. 모델 본 WC_Side_R 밑 오브젝트·FX 레이어·클립·머티리얼은
        //   개발 도구(Assets/_DistCheck 메뉴 B)가 만든다. 빌드 패스 'drift'가 레이어 WD를 아바타에 맞추고, 'bell'이 Play Audio 경로를 확인한다
        public const string BellOnParam = "Wheelchair/BellOn";             // 동기화 저장 Bool 1비트 — 메뉴 '종'(기본 끔). FX가 종 오브젝트를 켜고 끈다
        public const string BellParam = "Wheelchair/Bell";                 // Contact Receiver(Constant) — 애니메이터 Bool. 표현 파라미터에 넣지 않는다(0비트, 클라이언트마다 직접 계산)
        public const string BellLayer = "Wheelchair Bell";                 // FX 레이어 Hide ⇄ Idle ⇄ Ding(Play Audio)
        public const string BellName = "WheelchairBell";                   // 종 오브젝트(SkinnedMeshRenderer, 셰이프키 Press) — 밑에 BellContact·BellSound
        public const string BellSoundName = "BellSound";
        // 메뉴 'Menu' 밑 하위 메뉴(own-model 9-87) — 종·뒷좌석 탑승·드리프트 불꽃·넘어지기. 동기화 파라미터 이름은 그대로(받는 사람 저장값)
        public const string GimmickMenu = "Gimmick";
    }

    // 배포판 메뉴 라벨 — 키 = 프리팹 안 Menu Item 오브젝트 이름. 빌드 때 WheelchairRoot.menuLanguage로 고른다(기본 English)
    public static class WcMenuLabels
    {
        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            //                    English               日本語               한국어
            { "Menu",     new[] { "Wheelchair",         "車椅子",             "휠체어" } },
            { "OnOff",    new[] { "On/Off",             "オン/オフ",          "On/Off" } },
            { "FBT",      new[] { "Full Body Tracking", "フルトラッキング",   "풀 트래킹" } },
            { "Ground",   new[] { "Ground Lock",        "床に固定",           "바닥 고정" } },
            // 하위 메뉴 'Gimmick'(9-87) — 종·뒷좌석 탑승·드리프트 불꽃·넘어지기
            { "Gimmick",  new[] { "Gimmick",            "ギミック",           "기믹" } },
            { "Bell",     new[] { "Bell",               "ベル",               "종" } },
            { "RearSeat", new[] { "Rear Seat",          "後部座席",           "뒷좌석 탑승" } },
            { "DriftSparks", new[] { "Drift Sparks",    "ドリフト火花",       "드리프트 불꽃" } },
            { "Fall",     new[] { "Fall Over",          "転倒",               "넘어지기" } },
            // 앉은 자세 선택(own-model 9-74·9-85) — 하위 메뉴 'Pose'와 라디오 토글 Pose0~2. 파라미터 이름은 WcPose(WheelchairPose.cs).
            //   옛 무릎 세우기(9-82)·기대 앉기(9-85)는 삭제, 번호를 당겼다(키 = 메뉴 오브젝트 이름 = 자세 번호)
            { "Pose",     new[] { "Pose",               "姿勢",               "자세" } },
            { "Pose0",    new[] { "Default",            "標準",               "기본" } },
            { "Pose1",    new[] { "Legs Crossed",       "足組み",             "다리 꼬기" } },
            { "Pose2",    new[] { "Swing Legs",         "足ぶらぶら",         "다리 흔들기" } },
        };

        public static string Get(string goName, MenuLanguage lang)
        {
            if (!Table.TryGetValue(goName, out var row)) return null;
            int i = (int)lang;
            return i >= 0 && i < row.Length ? row[i] : row[0];
        }
    }
}
#endif
