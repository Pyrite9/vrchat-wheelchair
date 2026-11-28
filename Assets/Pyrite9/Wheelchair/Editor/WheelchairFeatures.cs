// Pyrite9 Wheelchair — 끌 수 있는 기능 표(인스펙터 '기능' 체크 칸 = WheelchairRoot 필드) — 2026-11-28 검수 리팩터(docs/review-2026-11-28.md A11)
//   전엔 플러그인(메뉴 칸·파라미터·오브젝트 리터럴), 인스펙터(이름·열쇠), 빌드 기록에 따로 적혀 하나만 바꾸면 어긋났다 → 이 표 하나.
//   빌드: features 패스(Resolving, MA 전)가 꺼진 기능의 Menus 칸을 지우고 Locals를 로컬로, Resets를 기본값 0·저장 안 함으로.
//         leaveout 패스(Transforming 끝)가 Objects를 지운다. 뒷좌석 발판 접기·각 패스의 건너뛰기는 플러그인·패스가 따로.
//   순서 = 인스펙터 카드 순서 = 빌드 기록 '뺀 기능' 순서
#if UNITY_EDITOR
using System.Linq;

namespace Pyrite9.Wheelchair
{
    public sealed class WcFeature
    {
        public string Key;                     // WheelchairRoot 필드 이름(빌드 기록·경고 영역 열쇠)
        public string[] Names;                 // English · 日本語 · 한국어
        public System.Func<WheelchairRoot, bool> On;
        public string Needs;                   // 이 기능이 켜져 있어야 의미가 있는 기능(꺼져 있으면 이 기능은 '뺀 기능'에 따로 안 적음)
        public string[] Menus = new string[0];   // 지울 MA Menu Item 오브젝트 이름(= WcMenuLabels 열쇠)
        public string[] Locals = new string[0];  // 로컬로 돌릴 동기화 파라미터
        // 기본값 0·저장 안 함으로: 메뉴로 바꾸던 저장 파라미터. 메뉴 칸을 지워도 저장값은 VRChat에 남아 있어서
        //   (예전에 넘어지기를 켜 둔 사람은 FallArm=1로 되살아난다) 기본값만 0으로 하면 안 된다 — 검수 9-112
        public string[] Resets = new string[0];
        public string[] Objects = new string[0]; // 빌드 끝에 지울 오브젝트 이름(일습 안)
        // 이 기능이 들어갈 때 쓰는 동기화 비트(9-118) — 메뉴 칸이 선언하는 파라미터(FBT·Ground·RearSeat·BellOn) + Locals.
        //   인스펙터 예측(WcFeatures.SyncBits)용. 빌드의 bits 패스가 실제 Expression 파라미터를 세어 다르면 WARN — 이 숫자를 고치면 둘이 맞는지 덤프·점검으로
        public int Bits;
    }

    public static class WcFeatures
    {
        public const string RearStationName = "RearStep";   // WC_RearStep 밑 VRCStation 오브젝트

        public static readonly WcFeature[] All =
        {
            new WcFeature { Key = nameof(WheelchairRoot.autoFit), Names = new[] { "Auto fit", "自動フィット", "자동 맞춤" }, On = m => m.autoFit },
            new WcFeature { Key = nameof(WheelchairRoot.fbtMode), Names = new[] { "Full Body Tracking mode", "フルトラッキングモード", "풀 트래킹 모드" }, On = m => m.fbtMode,
                Menus = new[] { "FBT" }, Bits = 1 },
            new WcFeature { Key = nameof(WheelchairRoot.groundLock), Names = new[] { "Ground Lock", "床に固定", "바닥 고정" }, On = m => m.groundLock,
                Menus = new[] { "Ground" }, Bits = 1 },
            new WcFeature { Key = nameof(WheelchairRoot.sitPoses), Names = new[] { "Sitting poses", "座り姿勢の選択", "앉은 자세 선택" }, On = m => m.sitPoses,
                Menus = new[] { "Pose" }, Locals = new[] { WcPose.BitParams[0], WcPose.BitParams[1] }, Resets = new[] { WcPose.MenuParam, WcPose.BitParams[0], WcPose.BitParams[1] }, Bits = 2 },
            new WcFeature { Key = nameof(WheelchairRoot.rearSeat), Names = new[] { "Rear seat", "後部座席", "뒷좌석" }, On = m => m.rearSeat,
                Menus = new[] { "RearSeat" }, Objects = new[] { RearStationName }, Bits = 1 },
            // Drift(동기화 1비트)는 불꽃 켜고 끄기에만 쓴다 — 넘어지기 판정(FX 'Wheelchair Fall Judge')은 속도를 따로 본다
            new WcFeature { Key = nameof(WheelchairRoot.driftSparks), Names = new[] { "Drift sparks & tire marks", "ドリフト火花・タイヤ跡", "드리프트 불꽃·타이어 자국" }, On = m => m.driftSparks,
                Menus = new[] { "DriftSparks" }, Locals = new[] { WcConst.DriftParam }, Resets = new[] { WcConst.DriftToggleParam },
                Objects = new[] { "WC_DriftSparks_L", "WC_DriftSparks_R", "WC_DriftGlow_L", "WC_DriftGlow_R", WcDriftMarks.MarkPrefix + "L", WcDriftMarks.MarkPrefix + "R" }, Bits = 1 },
            // 넘어지기는 드리프트 불꽃에 딸린다(9-116, 관리자 "넘어지기는 드리프트의 하위 개체로" — 불꽃을 끄면 같이 빠짐). 판정 자체는 불꽃과 따로지만 기능 묶음으로
            new WcFeature { Key = nameof(WheelchairRoot.fallOver), Names = new[] { "Fall over", "転倒", "넘어지기" }, On = m => m.fallOver,
                Needs = nameof(WheelchairRoot.driftSparks),
                Menus = new[] { "Fall" }, Locals = new[] { WcConst.FallParam, WcConst.FallDirParam, WcConst.FallBackParam }, Resets = new[] { WcConst.FallArmParam }, Bits = 3 },
            new WcFeature { Key = nameof(WheelchairRoot.fallFace), Names = new[] { "Fall-over expressions", "転倒時の表情", "넘어질 때 표정" }, On = m => m.fallFace,
                Needs = nameof(WheelchairRoot.fallOver) },
            new WcFeature { Key = nameof(WheelchairRoot.bell), Names = new[] { "Call bell", "呼び鈴", "호출벨" }, On = m => m.bell,
                Menus = new[] { "Bell" }, Locals = new[] { WcConst.BellOnParam }, Resets = new[] { WcConst.BellOnParam }, Objects = new[] { WcConst.BellName }, Bits = 1 },
            new WcFeature { Key = nameof(WheelchairRoot.afkMotion), Names = new[] { "AFK motion while seated", "座ったまま AFK モーション", "앉은 채 AFK 모션" }, On = m => m.afkMotion != AfkMotion.Off },
        };

        public static readonly string[] Keys = All.Select(f => f.Key).ToArray();

        public static WcFeature Get(string key) => All.FirstOrDefault(f => f.Key == key);

        public static string Name(string key, int lang)
        {
            var f = Get(key);
            return f != null ? f.Names[lang < 0 ? 0 : lang > 2 ? 2 : lang] : key;
        }

        // 마커 없음 = 전부 켬(이 필드가 생기기 전과 같은 빌드)
        public static bool IsOn(WheelchairRoot m, string key) { var f = Get(key); return m == null || f == null || f.On(m); }

        // 실제로 들어가는가: 자기가 켜졌고 기대는 기능(Needs)도 줄줄이 들어갈 때(드리프트 불꽃 → 넘어지기 → 넘어질 때 표정, 9-116).
        //   빌드는 이걸로 뺀다 — 체크가 켜져 있어도 위 기능이 빠지면 같이 빠진다
        public static bool Active(WheelchairRoot m, string key)
        {
            var f = Get(key);
            return m == null || f == null || (f.On(m) && (f.Needs == null || Active(m, f.Needs)));
        }

        // '뺀 기능'에 적을 것: 꺼졌고, 기대는 기능(Needs)은 들어가는 것 — 위 기능 때문에 같이 빠진 건 따로 안 적는다
        public static bool LeftOut(WheelchairRoot m, WcFeature f) => m != null && !f.On(m) && (f.Needs == null || Active(m, f.Needs));

        // 동기화 비트(9-118): 'Wheelchair/On'(늘 동기화, 끌 수 없음) + 들어가는 기능의 Bits. 전부 켬 = 11, 전부 끔 = 1
        public const int BaseBits = 1;
        public static int SyncBits(WheelchairRoot m) => BaseBits + All.Where(f => Active(m, f.Key)).Sum(f => f.Bits);
    }
}
#endif
