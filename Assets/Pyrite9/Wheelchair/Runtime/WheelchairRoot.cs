// Pyrite9 Wheelchair — 휠체어 일습 루트 표시 + 메뉴 언어 + 수동 보정 값
//   NDMF 플러그인(Editor/WheelchairPlugin.cs)이 이 컴포넌트로 휠체어를 찾는다 — 오브젝트 이름·위치는 자유.
//   빌드 때 자동 맞춤(fitA 배율·위치·센서, fitB 좌석 폭·발판·좌석 관통 시 몸 올림) 뒤에 아래 보정 값을 더한다. 값은 아바타 기준 미터.
//   IEditorOnly — 업로드되는 아바타에는 남지 않는다(플러그인이 맞춤 뒤 지운다). 인스펙터 문구는 배포용이라 영어.
using UnityEngine;

namespace Pyrite9.Wheelchair
{
    public enum MenuLanguage { English = 0, Japanese = 1, Korean = 2 }
    public enum AfkMotion { Auto = 0, OneArm = 1, BothArms = 2, Off = 3 }
    public enum AfkVanish { Dissolve = 0, Instant = 1 }

    [DisallowMultipleComponent]
    [AddComponentMenu("Pyrite9/Wheelchair Root")]
    public class WheelchairRoot : MonoBehaviour, VRC.SDKBase.IEditorOnly
    {
        [Tooltip("Language of the Expression Menu labels (applied at build time).")]
        public MenuLanguage menuLanguage = MenuLanguage.English;

        [Tooltip("Sits the avatar down at build time and fits the chair to it. Off: the chair keeps the prefab's own size and position, and the fine tuning values below aren't used.")]
        public bool autoFit = true;

        [Tooltip("Seat width adjustment per side (m). + wider, - narrower.")]
        public float seatWidthOffset;

        [Tooltip("Sitting height adjustment (m), added to the automatic correction. + raises the body (use it if the hips still go through the seat), - lowers it.")]
        public float seatHeightOffset;

        [Tooltip("Footrest height adjustment (m). + up.")]
        public float footHeightOffset;

        [Tooltip("Footrest front/back adjustment (m). + forward (away from the body).")]
        public float footForwardOffset;

        [Tooltip("AFK motion: how the avatar disappears. Dissolve fades out gradually; Instant disappears at once when the eyes close and reappears at once (for avatars whose clothes show their inside while dissolving). Applied at build time.")]
        public AfkVanish afkVanish = AfkVanish.Dissolve;

        [Tooltip("AFK motion while seated (made at build time): Off keeps you seated; Auto tries the one-arm stretch and switches to both arms (V) if an arm would go through the head.")]
        public AfkMotion afkMotion = AfkMotion.Auto;

        // 넣을 기능(인스펙터 '기능' 섹션, 2026-11-28) — 끄면 빌드 때 그 기능의 메뉴 칸·오브젝트를 빼고 동기화 파라미터를 로컬로(플러그인 features·leaveout 패스).
        //   기본은 전부 켬(이 필드가 생기기 전과 같은 빌드). 앉은 채 AFK 모션은 afkMotion == Off가 '끔'
        [Tooltip("A menu switch for full-body tracking users: your legs follow your trackers and the chair follows your hips, rolling back a little if your back or shins bump into it. Off: the switch isn't added.")]
        public bool fbtMode = true;

        [Tooltip("A menu switch that keeps you seated on the floor in VR. Works as intended only when VRChat's full-body tracking (FBT) is not allowed, you're in VR, and the wheelchair's Full Body Tracking switch is off.")]
        public bool groundLock = true;

        [Tooltip("Lets you pick how you sit from the menu: default, legs crossed or swinging your legs. Off: you always sit in the default pose.")]
        public bool sitPoses = true;

        [Tooltip("A step at the back of the chair where a friend can hop on and ride along. Off: the step is folded away and the spot and its switch aren't added.")]
        public bool rearSeat = true;

        [Tooltip("Spin hard and skid, and sparks fly from the wheels while tire marks stay on the floor for a moment. Off: the sparks, the marks and their switch aren't added.")]
        public bool driftSparks = true;

        [Tooltip("With its menu switch on, drifting for about a second throws you out of the chair, then you get back up. Made to fit your avatar at build time.")]
        public bool fallOver = true;

        [Tooltip("Your face reacts while falling over and getting up (needs Fall Over).")]
        public bool fallFace = true;

        [Tooltip("A little bell on the side of the chair that rings when you or someone else presses it. Off: the bell and its switch aren't added.")]
        public bool bell = true;

        // 메뉴 설치 위치(Kit MenuInstall) — 둘 다 비우면 Expression Menu 루트(이 필드가 생기기 전과 같음). 빌드 때 플러그인이 KitMenuBuild.Place로 적용
        [Tooltip("Expression Menu the 'Wheelchair' submenu goes in. Empty (both): the Expression Menu root. Pick a menu in this avatar's Expression Menu.")]
        public VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu installTo;

        [Tooltip("Or an MA Menu Item submenu in this avatar (Submenu Source: Children) to put the 'Wheelchair' submenu in. Used before Install To when both are set.")]
        public Component installToItem;   // MA Menu Item — Component로 둔다(Runtime에 MA 참조 없음, 정본·Pulse Watch와 같음)
    }
}
