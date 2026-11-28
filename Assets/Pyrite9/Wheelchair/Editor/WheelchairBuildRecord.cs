// Pyrite9 Wheelchair — 아바타별 마지막 빌드 결과(인스펙터 '마지막 빌드' 칸)
//   저장은 Kit의 KitBuildRecord<Entry>(Library/Pyrite9Wheelchair/last_builds.json, 아바타 이름별 — Kit 이전과 같은 경로·최대 32개).
//   Library는 프로젝트마다 따로·git 밖이라 받는 사람 프로젝트에 흔적이 남지 않는다. 읽기 실패는 '기록 없음'으로.
//   WcBuildRecord의 공개 API(Dir·FilePath·Entry·CleanName·Get·Stamp·Put)는 Kit 이전과 같다 — 플러그인과 AFK 기록이 부른다.
//   Entry = Kit 공통 필드(avatar·time·version·built·warnings) + 휠체어 사실 칸. 휠체어 기록의 원래 필드는 'fitted'라서
//   Kit의 'built'는 fitted로 맞춘다(쓸 때와 읽을 때 둘 다 — 'built'가 없는 옛 기록도 그대로 읽힌다).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Pyrite9.Wheelchair.Kit;
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public static class WcBuildRecord
    {
        public const string Dir = "Library/Pyrite9Wheelchair";   // = KitBuildRecord.Dir (Library/Pyrite9 + kit.json id)
        public const string FilePath = Dir + "/last_builds.json";

        [System.Serializable]
        public class Entry : KitBuildEntry
        {
            // avatar · time(yyyy-MM-dd HH:mm:ss) · version · warnings 는 KitBuildEntry. built = fitted
            public bool fitted;        // 자동 맞춤이 돌았나(꺼짐·휴머노이드 아님이면 false)
            public float scale;        // 휠체어 배율
            public float raise;        // 몸 올림(m, 자동 + 수동)
            public bool heightScale;   // 크기 무관 높이 따라가기(scale 패스)가 붙었나
            public List<string> leftOut;   // 인스펙터 '기능'에서 꺼서 뺀 것(WheelchairRoot 필드 이름 — fbtMode·groundLock …·afkMotion). 옛 기록은 null
            public int syncBits;           // 실제로 동기화된 휠체어 파라미터 비트(9-118). 0 = 옛 기록·못 셈(Wheelchair/On이 늘 있어서 정상 빌드는 1 이상)
        }

        public static string CleanName(string n) => KitBuildRecord.CleanName(n);

        public static Entry Get(string avatar)
        {
            var e = KitBuildRecord<Entry>.Get(avatar);
            if (e != null) e.built = e.fitted;
            return e;
        }

        public static long Stamp() => KitBuildRecord.Stamp();

        public static void Put(Entry e)
        {
            e.built = e.fitted;
            KitBuildRecord<Entry>.Put(e);
        }
    }

    // AFK 모션 굽기 결과(AFK 모션 모듈이 쓴다) — 인스펙터 AFK 칸이 '마지막 굽기'와 설정이 바뀌었는지를 본다
    public static class WcAfkBakeRecord
    {
        public const string FilePath = WcBuildRecord.Dir + "/afk_bakes.json";

        [System.Serializable]
        public class Entry
        {
            public string avatar;
            public string time;
            public int setting;        // 구울 때 인스펙터 값(AfkMotion)
            public int motion;         // 실제로 구운 것(AfkMotion.OneArm·BothArms)
            public float oneArmGap;    // 한쪽 기지개를 구워 본 팔-머리 최소 간격(m, 안 구웠으면 NaN 대신 999)
            public float gap;          // 실제로 구운 것의 간격
        }

        [System.Serializable]
        class Store { public List<Entry> entries = new List<Entry>(); }

        static Store Load()
        {
            try { if (File.Exists(FilePath)) return JsonUtility.FromJson<Store>(File.ReadAllText(FilePath)) ?? new Store(); }
            catch { }
            return new Store();
        }

        public static Entry Get(string avatar)
        {
            var n = WcBuildRecord.CleanName(avatar);
            return Load().entries.FirstOrDefault(e => e.avatar == n);
        }

        public static long Stamp() { try { return File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath).Ticks : 0; } catch { return 0; } }

        public static void Put(Entry e)
        {
            try
            {
                e.avatar = WcBuildRecord.CleanName(e.avatar);
                var st = Load();
                st.entries.RemoveAll(x => x.avatar == e.avatar);
                st.entries.Insert(0, e);
                Directory.CreateDirectory(WcBuildRecord.Dir);
                File.WriteAllText(FilePath, JsonUtility.ToJson(st, true));
            }
            catch (System.Exception ex) { Debug.LogWarning("[Pyrite9 Wheelchair] AFK bake record not saved: " + ex.Message); }
        }
    }
}
#endif
