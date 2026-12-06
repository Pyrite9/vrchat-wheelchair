// Pyrite9 Wheelchair — 빌드 때 아바타마다 다른 부분을 채운다 (원본 에셋은 건드리지 않는다)
//   휠체어 찾기: WheelchairRoot 마커(이름·위치 자유). 마커가 없는 아바타는 아무것도 안 한다.
//   Resolving, MA 전
//     gesture : 'Anim Action Gesture'(MA Merge Animator, Action)에 그 아바타의 Gesture 컨트롤러(기본값이면 VRChat 기본 핸드 레이어)
//               — Action이 켜져도 손가락이 제스처를 따르게
//     features : 인스펙터 '기능'에서 끈 기능의 메뉴 칸을 지우고 그 기능만 쓰는 동기화 파라미터를 로컬로, 메뉴로 바꾸던 저장 파라미터는
//               기본값 0·저장 안 함으로, 뒷좌석을 끄면 발판 레이어를 빼고 발판 본을 접음(2026-11-28 — 기능 표는 WcFeatures)
//     labels  : 메뉴 라벨을 WheelchairRoot.menuLanguage로(WcMenuLabels)
//     menu    : 메뉴 설치 위치(인스펙터 MENU — WheelchairRoot.installTo·installToItem)로 MA Menu Installer를 옮김(Kit KitMenuBuild.Resolve + Place)
//     fitA    : 배율·위치·WC_HipRef·Seat·풀 트래킹 센서(WheelchairFit.FitBase)
//     paths   : 상대 경로 Merge Animator의 기준(relativePathRoot)을 휠체어 루트로
//   Transforming, MA 후·AAO 전
//     fbt·spin : 배율에 맞춘 풀 트래킹 뒤로 빼기 양·바퀴 회전 속도
//     follow  : WC_FollowHips를 골반 밑(Bone Proxy 결과)에서 아바타 루트 밑으로 — 휠체어가 수평을 유지하고 Y 회전만 하게
//     fitB    : 의상이 합쳐진 뒤 좌석 폭·발판 조절 본, 좌석 관통 측정(WheelchairFit.FitParts)
//     pose    : 앉은 자세 선택(9-74·9-85) — 자세 클립 1~2의 RootT/RootQ를 이 아바타에서 골반이 기본 자세와 같은 자리에 오게 고친 사본으로,
//               흔들기 레이어 Layer Control 인덱스를 빌드 Action 안 위치로(WcPose.KeepHips·FixSwingLayerControl).
//               seat·height가 그 사본을 올리고, height는 머리가 낮은 자세 잎을 RestLift로 맞춘다(9-82)
//     seat    : 엉덩이가 좌석을 뚫으면 몸 올림 — 앉기 클립 RootT.y·골반 추종 오프셋·센서(WheelchairFit.ApplySeatRaise)
//     fall    : 넘어지기 — 이 아바타 앉기 클립(몸 올림 반영)·맞춘 휠체어로 튀어나가 쓰러짐(앞뒤 × 좌우 4변형)·누움·일어남 몸·팔 클립과
//               WC_Root 기울기 클립을 굽는다(WcFall.Bake, 9-94). 팔 레이어 Layer Control 인덱스를 빌드 Action 안 위치로(WcFall.FixArmsLayerControl — 굽기와 따로)
//               굽기가 되면 FX 맨 끝에 넘어질 때·일어날 때 표정 레이어 'Wheelchair Fall Face'(WcFallFace, 9-104 — 기본 weight 0)
//     height  : VR 앉은 자세를 머리 높이만큼 올리는 Contact 3개 + Action 블렌드 트리 값(WheelchairFit.SetHeadHeight, 몸 올림 반영)
//     hip     : VRChat 풀 바디 트래킹 일반 모드 — Action 트래커 상태의 앉기를 골반 높이만큼 올리는 Contact 3개 + 블렌드 트리 값(WheelchairFit.SetHipHeight, 몸 올림 반영)
//     scale   : 아바타 크기와 상관없이 — 높이 Receiver Scaler 크기를 ScaleFactorInverse에 맞추는 FX 레이어(높이 트리는 height·hip이 ScaleFactorInverse 트리로 감쌈)
//     marks   : 드리프트 타이어 자국(Trail Renderer) 너비를 휠체어 배율·아바타 크기에 — 컴포넌트 값 + ScaleFactor FX 레이어(WcDriftMarks)
//     drift   : 드리프트 불꽃 FX 레이어('Wheelchair Drift …')·넘어지기 FX 두 레이어·종 레이어('Wheelchair Bell', 9-87)의 WD를 아바타 FX 다수결로(9-65 규칙, 9-70 — 넘어지기는 굽기 성공과 무관하게, 9-79)
//     bell    : 종(9-87) — MA·NDMF가 고친 FX Play Audio SourcePath가 빌드 아바타의 AudioSource에 닿는지, 종 오브젝트·Contact가 있는지 확인(못 닿으면 WARN — 종이 울리지 않음)
//     afk     : 앉아 있는 동안 AFK — 'Wheelchair Sit'에 모드별 'AFK Wait'(Hold 루프의 트래킹 재적용 멈춤)·'AFK Return'(풀리면 2.3초 뒤 'On <모드>' 재진입),
//               아바타 자체 AFK(Action·FX 레이어의 AFK 진입 전이)는 휠체어가 켜져 있으면 안 들어가게,
//               휠체어 Action 레이어의 빈 상태는 WD on(휠체어를 끄면 아바타 자체 AFK·이모트를 덮지 않게),
//               AFK 모션 모듈이 있으면 인스펙터 'AFK ▸ 사라지기(디졸브/즉시)'를 FX 파라미터 기본값으로(WheelchairAfk)
//     afkmotion : 앉은 채 AFK 모션(인스펙터 'AFK ▸ 모션', 기본 자동) — 이 아바타를 재서 일어나 기지개 켜고 걸어가 사라지는 클립을 굽고(WcAfkMotion,
//               표정 키는 Descriptor에서 WcAfkFaceMap) Action·FX에 레이어를 붙인다(WcAfkLayers). 끔이거나 이미 AFK 모듈이 있으면 건너뜀
//     leaveout : 끈 기능의 오브젝트(뒷좌석 Station·드리프트 파티클/Trail·종)를 지움 — 다른 패스가 다 쓴 뒤(LeaveOutObjects)
//     menucheck : 휠체어 하위 메뉴가 고른 곳에 한 번 들어갔나(Kit KitMenuBuild.CheckMenu) — Resolving의 menu 패스가 MA 전에 옮긴 결과
//     bits    : 실제 동기화 비트를 세어 빌드 기록에(인스펙터 예측 WcFeatures.SyncBits와 다르면 WARN, 9-118)
//     marker  : 마커 제거
//   패스 사이 값은 빌드마다 새로 만드는 WcBuildState(ctx.GetState)로 넘긴다(2026-11-28 — 전엔 static이라 빌드 시작·끝에 손으로 비웠다)
//   로그 Logs/Pyrite9_Wheelchair_build.txt — 프로젝트에 Logs/가 있을 때만. WARN 줄은 받는 사람 콘솔에도 경고로 뜨므로 영어로 쓴다(EXCEPTION은 LogException)
#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

[assembly: ExportsPlugin(typeof(Pyrite9.Wheelchair.WheelchairPlugin))]

namespace Pyrite9.Wheelchair
{
    public class WheelchairPlugin : Plugin<WheelchairPlugin>
    {
        public override string QualifiedName => "pyrite9.wheelchair";
        public override string DisplayName => "Pyrite9 Wheelchair";

        const string LogPath = "Logs/Pyrite9_Wheelchair_build.txt";

        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Merge avatar Gesture into Action", ctx => Guard(ctx, "gesture", FillGesture))
                .Then.Run("Leave out turned-off features (menu, sync)", ctx => Guard(ctx, "features", LeaveOutMenus))
                .Then.Run("Menu labels", ctx => Guard(ctx, "labels", SetMenuLabels))
                .Then.Run("Menu install place", ctx => Guard(ctx, "menu", PlaceMenu))
                .Then.Run("Fit size, position and sensors", ctx => Guard(ctx, "fitA", p => WheelchairFit.FitBase(p.Root, p.Holder, p.St)))
                .Then.Run("Relative path roots", ctx => Guard(ctx, "paths", FillRelativeRoots));   // fitA가 루트를 옮긴 뒤
            InPhase(BuildPhase.Transforming)
                .AfterPlugin("nadena.dev.modular-avatar")
                // Light Limit Changer가 색을 텍스처에 굽고(NormalizeMaterials) 밝기 값을 쓴 뒤에 — AFK 페이드 사본이 그 머티리얼을 복사해야 색이 안 바뀐다(9-61)
                .AfterPlugin("io.github.azukimochi.light-limit-changer")
                .BeforePlugin("com.anatawa12.avatar-optimizer")
                .Run("Scale full-body push-back", ctx => Guard(ctx, "fbt", ScaleFbt, raw: true))
                .Then.Run("Wheel spin speed", ctx => Guard(ctx, "spin", SpinSpeed, raw: true))
                .Then.Run("Level hip follower", ctx => Guard(ctx, "follow", LevelFollowHips))
                .Then.Run("Fit seat width and footrests", ctx => Guard(ctx, "fitB", p => WheelchairFit.FitParts(p.Root, p.Holder, p.St), needs: new[] { "fitA" }))
                .Then.Run("Sit poses keep the hips", ctx => Guard(ctx, "pose", SitPoses, raw: true))
                .Then.Run("Raise the body above the seat", ctx => Guard(ctx, "seat", SeatRaise, raw: true, needs: new[] { "fitB" }))
                .Then.Run("Fall over sideways", ctx => Guard(ctx, "fall", FallOver, raw: true, needs: new[] { "seat" }))   // seat 뒤(몸 올림 반영)·height 앞(On VR이 아직 바닥 앉기)
                .Then.Run("VR sit height follows head", ctx => Guard(ctx, "height", HeadHeight, raw: true, needs: new[] { "seat" }))
                .Then.Run("Full-body sit height follows hips", ctx => Guard(ctx, "hip", HipHeight, raw: true, needs: new[] { "seat" }))
                .Then.Run("Height follow works at any avatar scale", ctx => Guard(ctx, "scale", HeightScale, raw: true))
                .Then.Run("Drift tire marks follow scale", ctx => Guard(ctx, "marks", DriftMarks, raw: true))
                .Then.Run("Drift and fall-over layers write defaults", ctx => Guard(ctx, "drift", DriftWriteDefaults, raw: true))
                .Then.Run("Bell sound path", ctx => Guard(ctx, "bell", BellCheck, raw: true))
                .Then.Run("AFK while seated", ctx => Guard(ctx, "afk", Afk, raw: true))
                .Then.Run("AFK motion", ctx => Guard(ctx, "afkmotion", AfkMotionPass, raw: true))
                .Then.Run("Leave out turned-off features (objects)", ctx => Guard(ctx, "leaveout", LeaveOutObjects))
                .Then.Run("Check where the menu went", ctx => Guard(ctx, "menucheck", CheckMenu))
                .Then.Run("Count synced bits", ctx => Guard(ctx, "bits", CountSyncBits))   // 마커가 지워지기 전(인스펙터 예측과 비교)
                .Then.Run("Remove marker", ctx => Guard(ctx, "marker", RemoveMarkers, last: true));
        }

        // ---------------------------------------------------------------- 패스 틀
        // 패스 하나가 쓰는 것: 빌드 상태·아바타 루트·휠체어 일습·마커 + 빌드 사본 컨트롤러·사본 만들기
        sealed class Pass
        {
            public BuildContext Ctx; public WcBuildState St; public Transform Root, Holder; public WheelchairRoot Mark;
            public StringBuilder Log => St.Log;
            public VRCAvatarDescriptor Desc => Ctx.AvatarRootObject.GetComponent<VRCAvatarDescriptor>();

            // 그 종류의 플레이어블 레이어 컨트롤러 — 빌드용 복제본일 때만(원본 에셋은 안 고친다), 아니면 null
            public AnimatorController Ctrl(VRCAvatarDescriptor.AnimLayerType type)
            {
                var ac = Desc.baseAnimationLayers.FirstOrDefault(l => l.type == type).animatorController as AnimatorController;
                return ac != null && Ctx.IsTemporaryAsset(ac) ? ac : null;
            }
            public AnimatorController Action => Ctrl(VRCAvatarDescriptor.AnimLayerType.Action);
            public AnimatorController Fx => Ctrl(VRCAvatarDescriptor.AnimLayerType.FX);

            // 원본 에셋 보호: 빌드 컨테이너 밖의 저장된 오브젝트(상태·전이·behaviour)는 고치지 않는다
            public bool Writable(Object o) => !EditorUtility.IsPersistent(o) || Ctx.IsTemporaryAsset(o);
            // 빌드 때 새로 만든 오브젝트(블렌드 트리·클립·상태 기계)를 빌드 컨테이너에 저장 — 이미 저장된 것은 그대로
            public void SaveNew(Object o) { if (o != null && !EditorUtility.IsPersistent(o)) Ctx.AssetSaver.SaveAsset(o); }
            // 고칠 클립: 이미 빌드 사본이면 그대로, 아니면 사본
            public AnimationClip EnsureTemp(AnimationClip clip) => Ctx.IsTemporaryAsset(clip) ? clip : NewCopy(clip);
            // 올린/내린 앉기 클립용: 원본이 임시든 아니든 항상 새 사본
            public AnimationClip NewCopy(AnimationClip clip)
            {
                var copy = Object.Instantiate(clip); copy.name = clip.name;
                Ctx.AssetSaver.SaveAsset(copy);
                return copy;
            }
        }

        // 패스 하나를 감싼다: 휠체어가 없으면 건너뛰고, 예외는 로그·콘솔에 남기고 다음 패스로(빌드는 계속).
        //   raw = NDMF 애니메이터 서비스를 끄고 컨트롤러를 직접 고치는 패스. last = 마지막 패스(경고를 콘솔로 + 인스펙터 '마지막 빌드' 기록)
        //   needs = 이 패스가 기대는 앞 패스 — 그 패스가 예외로 멈췄으면 반쯤 된 결과 위에 쌓지 않고 건너뛴다(2026-11-28 A3)
        static void Guard(BuildContext ctx, string step, System.Action<Pass> body, bool raw = false, bool last = false, string[] needs = null)
        {
            var st = WcBuildState.Of(ctx);
            if (!st.Started)
            {
                st.Started = true;
                st.Log.AppendLine($"=== Pyrite9 Wheelchair {WcConst.Version} NDMF {System.DateTime.Now:HH:mm:ss} — {ctx.AvatarRootObject.name} ===");
            }
            bool found = false;
            try
            {
                var holder = st.Holder(ctx.AvatarRootTransform);
                if (holder == null) { st.Log.AppendLine(step + ": 휠체어 없음 — 건너뜀"); return; }
                found = true;
                if (st.Extras.Count > 0) DropExtraWheelchairs(ctx, st, holder);
                var failedNeed = needs?.FirstOrDefault(st.Failed.Contains);
                if (failedNeed != null)
                {
                    st.Failed.Add(step);
                    st.Log.AppendLine($"{step}: '{failedNeed}' 패스가 예외로 멈춰 건너뜀");
                    return;
                }
                if (raw) ctx.DeactivateExtensionContext<AnimatorServicesContext>();
                body(new Pass { Ctx = ctx, St = st, Root = ctx.AvatarRootTransform, Holder = holder, Mark = st.Mark });
            }
            catch (System.Exception e)
            {
                st.Failed.Add(step);
                st.Errors.Add($"EXCEPTION in the '{step}' step — {e.GetType().Name}: {e.Message}");
                st.Log.AppendLine(step + " EXCEPTION: " + e); Debug.LogException(e);
            }
            finally
            {
                if (last && found)   // 경고를 콘솔로(받는 쪽엔 로그 파일이 없을 수 있다) + 인스펙터 '마지막 빌드' 기록
                {
                    // 'WARN …' / '<패스>: WARN …' 줄만(넘어지기 요약 줄의 '/ WARN 12줄'은 경고가 아니다 — 9-112)
                    var warns = st.Log.ToString().Split('\n').Select(l => l.Trim()).Where(WcWarnText.IsWarning).ToList();
                    // 넘어지기 동작 품질 경고는 변형 4개 × 여러 줄이라 콘솔엔 한 줄로 묶는다(9-120 —인스펙터 'fallMotion'과 같게, 줄마다는 빌드 로그에)
                    int fallQ = warns.Count(WcWarnText.IsFallQuality);
                    foreach (var line in warns.Where(l => !WcWarnText.IsFallQuality(l))) Debug.LogWarning("[Pyrite9 Wheelchair] " + ctx.AvatarRootObject.name + ": " + line);
                    if (fallQ > 0)
                        Debug.LogWarning("[Pyrite9 Wheelchair] " + ctx.AvatarRootObject.name + ": fall: WARN fitting the fall-over motion to this avatar left " + fallQ +
                            " spots that may look a little off (hands or feet sliding or brushing the chair) — each one is in " + LogPath);
                    // 예외는 콘솔엔 이미 LogException으로 — 기록(인스펙터 '마지막 빌드')에도 남긴다(전엔 WARN만 걸러 EXCEPTION이 안 보였다, A3)
                    WriteRecord(ctx, st, warns.Concat(st.Errors).ToList());
                }
                if (Directory.Exists("Logs")) { try { File.WriteAllText(LogPath, st.Log.ToString(), new UTF8Encoding(false)); } catch { } }
            }
        }

        // 휠체어가 둘 이상(옛 프리팹을 안 지우고 새로 하나 더 넣은 경우 등)이면 쓰는 하나만 남기고 빌드 사본에서 지운다 — 첫 패스(gesture, MA 전)에서 불리니
        //   나머지 일습의 Merge Animator·메뉴·Bone Proxy가 MA에 합쳐지지 않는다(10-30 검토 1-8). 원본 Scene은 그대로
        static void DropExtraWheelchairs(BuildContext ctx, WcBuildState st, Transform keep)
        {
            var paths = new System.Collections.Generic.List<string>();
            foreach (var m in st.Extras)
            {
                if (m == null) continue;
                var go = m.gameObject;
                if (keep.IsChildOf(go.transform)) { Object.DestroyImmediate(m); continue; }   // 쓰는 일습을 품은 오브젝트는 마커만
                paths.Add(AnimationUtility.CalculateTransformPath(go.transform, ctx.AvatarRootTransform));
                Object.DestroyImmediate(go);
            }
            st.Log.AppendLine($"WARN {st.Extras.Count + 1} WheelchairRoot components found — only '{AnimationUtility.CalculateTransformPath(keep, ctx.AvatarRootTransform)}' is used, the others were left out of this build: " + string.Join(", ", paths));
            st.Extras.Clear();
        }

        static void WriteRecord(BuildContext ctx, WcBuildState st, System.Collections.Generic.List<string> warns)
        {
            WcBuildRecord.Put(new WcBuildRecord.Entry
            {
                avatar = ctx.AvatarRootObject.name, time = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), version = WcConst.Version,
                fitted = st.Scale.HasValue, scale = st.Scale ?? 0f, raise = st.Raise ?? 0f, heightScale = st.HeightScaled, warnings = warns,
                leftOut = new System.Collections.Generic.List<string>(st.LeftOut), syncBits = st.SyncBits,
            });
        }

        // ---------------------------------------------------------------- 메뉴
        // 메뉴 라벨: 프리팹 안 Menu Item 오브젝트 이름 → WcMenuLabels 표에서 마커 언어로
        static void SetMenuLabels(Pass p)
        {
            if (p.Mark == null) { p.Log.AppendLine("labels: 마커 없음 — 그대로"); return; }
            int n = 0;
            foreach (var item in p.Holder.GetComponentsInChildren<ModularAvatarMenuItem>(true))
            {
                var label = WcMenuLabels.Get(item.gameObject.name, p.Mark.menuLanguage);
                if (label == null) continue;
                item.label = label;
                n++;
            }
            p.Log.AppendLine($"labels: {p.Mark.menuLanguage} — {n}개");
        }

        // 메뉴 설치 위치(Kit MenuInstall): 프리팹 'Menu'의 MA Menu Installer를 인스펙터가 고른 곳으로 — MA Menu Item(installToItem)이면 그 밑에
        //   MA Menu Install Target을 새로 만들어 이 인스톨러를 가리키게(MA는 Install Target이 가리키는 인스톨러를 루트에 다시 넣지 않는다 — 한 번만 들어감),
        //   메뉴 에셋(installTo)이면 이 인스톨러의 installTargetMenu를 그 메뉴로(빌드 사본에서만), 둘 다 비면 그대로(루트 — 사용자가 인스톨러에 직접 넣은 값도 그대로).
        //   KitMenuBuild.Resolve(어디로 — 쓸 수 없으면 WARN + 메뉴 에셋 또는 루트) → Place(놓기) 두 단계(Kit 0.4.0~). Resolve에 IsMissing을 넘겨
        //   골랐다가 지워진 MA Menu Item(삭제·EditorOnly 밑이라 빌드 때 사라짐)도 WARN으로 알린다(한 줄 Place는 그걸 못 본다). 놓은 곳은 menucheck가 MA 뒤에 확인한다.
        //   MenuTarget = null이면 menu 패스가 끝나지 않은 것(예외 — EXCEPTION 줄이 로그에) → menucheck는 어디를 봐야 할지 몰라 건너뛴다(9-79)
        static void PlaceMenu(Pass p)
        {
            p.St.MenuTarget = null;
            var installers = p.Holder.GetComponentsInChildren<ModularAvatarMenuInstaller>(true);
            if (p.Mark == null || installers.Length == 0) { p.St.MenuTarget = ""; p.Log.AppendLine("menu: MA Menu Installer 없음 — 그대로"); return; }
            if (installers.Length > 1) p.Log.AppendLine($"menu: 인스톨러 {installers.Length}개 — 첫 번째('{installers[0].name}')만 옮김");
            var inst = installers[0];
            var dest = Kit.KitMenuBuild.Resolve(p.Root, p.Holder, p.Mark.installTo, p.Mark.installToItem,
                Kit.KitMenuBuild.IsMissing(p.Mark, "installToItem"));
            var placed = Kit.KitMenuBuild.Place(dest, inst.transform, inst, "Wheelchair", null, p.Log) ?? "";
            p.St.MenuTarget = placed;   // 예외면 여기까지 안 와서 null로 남는다
            p.Log.AppendLine("menu: install to " + (placed.Length == 0 ? "the root" : placed));
        }

        // MA 뒤: 만들어진 Expression Menu에서 휠체어 하위 메뉴(Wheelchair/On 토글이 든 메뉴)가 어디 들어갔나 — 없거나 두 번이면 WARN(→ 콘솔·마지막 빌드)
        static void CheckMenu(Pass p)
        {
            var desc = p.Desc;
            if (p.St.MenuTarget == null) { p.Log.AppendLine("menucheck: menu 패스가 끝나지 않음(위 menu EXCEPTION) — 놓인 곳을 모르므로 건너뜀"); return; }
            if (desc == null || desc.expressionsMenu == null) { p.Log.AppendLine("menucheck: Expression Menu 없음 — 건너뜀"); return; }
            Kit.KitMenuBuild.CheckMenu(desc.expressionsMenu, Kit.KitMenuBuild.ControlsParameter("Wheelchair/On"), p.St.MenuTarget, "the 'Wheelchair' submenu", p.Log);
        }

        // MA 뒤: 실제로 동기화되는 휠체어 파라미터('Wheelchair/' 이름, networkSynced) 비트를 센다 → 빌드 기록 '마지막 빌드'(9-118).
        //   인스펙터 예측(WcFeatures.SyncBits — 기능 표 Bits)과 다르면 WARN: 표의 Bits가 실제 메뉴·파라미터와 어긋났거나 다른 도구가 이름을 바꾼 것
        static void CountSyncBits(Pass p)
        {
            p.St.SyncBits = 0;
            var ep = p.Desc != null ? p.Desc.expressionParameters : null;
            if (ep == null || ep.parameters == null) { p.Log.AppendLine("bits: Expression 파라미터 없음 — 건너뜀"); return; }
            var mine = ep.parameters.Where(x => x != null && x.networkSynced && x.name != null && x.name.StartsWith("Wheelchair/")).ToList();
            int bits = mine.Sum(x => VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.TypeCost(x.valueType));
            int plan = WcFeatures.SyncBits(p.Mark);
            p.St.SyncBits = bits;
            p.Log.AppendLine($"bits: 동기화 {bits}비트(인스펙터 예측 {plan}) — {string.Join(", ", mine.Select(x => x.name))} · 아바타 전체 {ep.CalcTotalCost()}/{VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.MAX_PARAMETER_COST}");
            if (bits != plan) p.Log.AppendLine($"bits: WARN the wheelchair syncs {bits} bits but the inspector showed {plan}");
        }

        // ---------------------------------------------------------------- 넣을 기능 (인스펙터 '기능' 섹션, 2026-11-28 — 표는 WcFeatures)
        //   features(Resolving, MA 전): 꺼진 기능의 메뉴 칸(MA Menu Item)을 빌드 사본에서 지우고, 그 기능만 쓰는 동기화 파라미터를 로컬로(MA Parameters localOnly)
        //     → 메뉴로 켤 수 없으니 파라미터는 기본값(꺼짐) 그대로, 레이어·상태는 남아도 들어가지 않는다. 기본 전부 켬 = 이 패스가 생기기 전과 같은 빌드
        //   leaveout(Transforming 끝, menucheck 전): 꺼진 기능의 오브젝트(Station·파티클·Trail·종)를 지운다 — 다른 패스가 다 쓴 뒤라 맞춤·굽기에 영향 없음.
        //     그 오브젝트를 가리키는 애니메이션 커브는 대상 없이 남는다(아무것도 안 함)
        //   fall·marks·bell 패스는 꺼졌으면 건너뛴다. 앉은 채 AFK 모션은 afkMotion == Off(afkmotion 패스가 건너뜀)
        static void LeaveOutMenus(Pass p)
        {
            p.St.LeftOut.Clear();
            var mark = p.Mark;
            if (mark == null) { p.Log.AppendLine("features: 마커 없음 — 전부 넣음"); return; }
            var menus = new System.Collections.Generic.List<string>();   // 지울 메뉴 칸(오브젝트 이름 = WcMenuLabels 열쇠)
            var locals = new System.Collections.Generic.List<string>();  // 로컬로 돌릴 동기화 파라미터
            var reset = new System.Collections.Generic.List<string>();   // 기본값 0 + 저장 안 함(WcFeature.Resets 설명)
            var along = new System.Collections.Generic.List<string>();   // 체크는 켜졌지만 위 기능(Needs)이 빠져 같이 빠진 것(9-116 — 드리프트 불꽃 끔 → 넘어지기)
            foreach (var f in WcFeatures.All)
            {
                if (WcFeatures.Active(mark, f.Key)) continue;
                if (WcFeatures.LeftOut(mark, f)) p.St.LeftOut.Add(f.Key);   // autoFit·fallFace·afkMotion은 기록용 — 건너뛰는 건 해당 패스가 한다
                else if (f.On(mark)) along.Add(f.Key);
                menus.AddRange(f.Menus); locals.AddRange(f.Locals); reset.AddRange(f.Resets);
            }
            if (along.Count > 0) p.Log.AppendLine("features: 위 기능이 빠져 같이 뺌 " + string.Join(", ", along));
            var leftOut = p.St.LeftOut;
            int stepN = 0;
            if (!mark.rearSeat) stepN = LeaveOutRearStep(p.Holder);
            if (menus.Count == 0 && locals.Count == 0)
            {
                p.Log.AppendLine("features: 전부 넣음" + (leftOut.Count > 0 ? " (" + string.Join(", ", leftOut) + " 끔 — 해당 패스가 건너뜀)" : ""));
                return;
            }

            int removed = 0;
            foreach (var item in p.Holder.GetComponentsInChildren<ModularAvatarMenuItem>(true).ToList())
                if (item != null && menus.Contains(item.gameObject.name)) { Object.DestroyImmediate(item.gameObject); removed++; }
            // 칸이 다 빠진 하위 메뉴(기믹)는 같이 지운다 — 빈 하위 메뉴가 남지 않게
            foreach (var item in p.Holder.GetComponentsInChildren<ModularAvatarMenuItem>(true).ToList())
            {
                if (item == null || item.gameObject.name != WcConst.GimmickMenu) continue;
                bool any = false;
                foreach (Transform c in item.transform) if (c.GetComponent<ModularAvatarMenuItem>() != null) any = true;
                if (!any) { Object.DestroyImmediate(item.gameObject); removed++; }
            }
            int localN = 0, resetN = 0;
            foreach (var comp in p.Holder.GetComponentsInChildren<ModularAvatarParameters>(true))
            {
                var ps = comp.parameters;
                for (int i = 0; i < ps.Count; i++)
                {
                    var pc = ps[i];
                    if (locals.Contains(pc.nameOrPrefix) && !pc.localOnly) { pc.localOnly = true; localN++; }
                    if (reset.Contains(pc.nameOrPrefix))
                    {
                        pc.defaultValue = 0f;
                        pc.hasExplicitDefaultValue = true;
                        pc.saved = false;
                        resetN++;
                    }
                    ps[i] = pc;
                }
            }
            p.Log.AppendLine($"features: 뺌 {string.Join(", ", leftOut)} — 메뉴 칸 {removed}개 지움({string.Join(", ", menus)}), 로컬로 {localN}개, 기본값 0·저장 안 함 {resetN}개"
                + (mark.rearSeat ? "" : $", 발판 {stepN}개 접음"));
        }

        // 뒷좌석을 끄면: 발판 레이어(Merge Animator 'Anim Step' → Wheelchair_RearSeat)를 빼고 발판 본을 접는다.
        // 메뉴 칸만 지우면 Wheelchair/RearSeat가 애니메이터 기본값(true)으로 남아 발판이 늘 펼쳐져 보였다(검수 9-112).
        // Station(RearStep)은 다른 패스가 다 쓴 뒤 leaveout이 지운다. 넘어지기 굽기는 'Wheelchair Rear Step' 레이어가 없으면 건너뛴다(WcFall)
        const string RearStepBone = "WC_RearStep", RearStepAnim = "Anim Step";
        static int LeaveOutRearStep(Transform holder)
        {
            int n = 0;
            var step = holder.Find(RearStepAnim);
            if (step != null && step.GetComponent<ModularAvatarMergeAnimator>() != null) { Object.DestroyImmediate(step.gameObject); n++; }
            foreach (var t in holder.GetComponentsInChildren<Transform>(true))
                if (t.name == RearStepBone) { t.localScale = Vector3.zero; n++; }
            return n;
        }

        static void LeaveOutObjects(Pass p)
        {
            if (p.Mark == null) return;
            var names = WcFeatures.All.Where(f => !WcFeatures.Active(p.Mark, f.Key)).SelectMany(f => f.Objects).ToList();
            if (names.Count == 0) { p.Log.AppendLine("leaveout: 지울 오브젝트 없음"); return; }
            var found = p.Holder.GetComponentsInChildren<Transform>(true).Where(t => t != p.Holder && names.Contains(t.name)).ToList();
            var gone = new System.Collections.Generic.List<string>();
            foreach (var t in found)
            {
                if (t == null) continue;   // 앞에서 지운 오브젝트의 자식
                gone.Add(t.name);
                Object.DestroyImmediate(t.gameObject);
            }
            var missing = names.Where(n => !gone.Contains(n)).ToList();
            p.Log.AppendLine($"leaveout: 오브젝트 {gone.Count}개 지움({string.Join(", ", gone)})" + (missing.Count > 0 ? " · 없음 " + string.Join(", ", missing) : ""));
        }

        // ---------------------------------------------------------------- gesture
        static void FillGesture(Pass p)
        {
            var node = p.Holder.Find(WcConst.GestureNodeName);
            var comp = node != null ? node.GetComponent<ModularAvatarMergeAnimator>() : null;
            if (comp == null) { p.Log.AppendLine("gesture: 'Anim Action Gesture' 없음 — 건너뜀"); return; }

            var g = p.Desc.baseAnimationLayers.FirstOrDefault(l => l.type == VRCAvatarDescriptor.AnimLayerType.Gesture);
            RuntimeAnimatorController ctrl = (!g.isDefault && g.animatorController != null) ? g.animatorController : null;
            string from = ctrl != null ? "아바타 Gesture" : "VRChat 기본 핸드 레이어";
            if (ctrl == null)
            {
                var guid = AssetDatabase.FindAssets("vrc_AvatarV3HandsLayer t:AnimatorController").FirstOrDefault();
                if (guid != null) ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
            }
            var cur = comp.animator;
            if (ctrl == null)
            {
                p.Log.AppendLine("gesture: WARN Gesture controller not found — fingers may stop following gestures while seated");
                Object.DestroyImmediate(comp);
                return;
            }
            comp.animator = MaskLikeGesturePlayable(p, ctrl, g);
            p.Log.AppendLine($"gesture: {(cur ? cur.name : "(비어 있음)")} → {ctrl.name} ({from})");
        }

        // Gesture 레이어에선 VRChat이 레이어 전체에 마스크(설명자 Gesture 마스크 = 보통 첫 레이어의 손 마스크)를 씌우지만,
        //   Action으로 합치면 그 보호가 없어져 마스크 없는 레이어(예: 웅크림·엎드림 손 레이어)가 앉은 다리까지 덮는다(9-42 발견).
        //   → 빌드용 사본을 만들어 레이어마다 '레이어 마스크 ∩ 전체 마스크'(마스크 없으면 전체 마스크)를 씌운다. 원본은 안 건드림
        //   사본은 상태 기계까지 깊게, behaviour는 빼고(WcGestureCopy — 10-30 검토 1-6). Override 컨트롤러도 바탕을 복사해 같은 보정
        static RuntimeAnimatorController MaskLikeGesturePlayable(Pass p, RuntimeAnimatorController ctrl, VRCAvatarDescriptor.CustomAnimLayer g)
        {
            var copy = WcGestureCopy.Copy(ctrl, o => p.Ctx.AssetSaver.SaveAsset(o), out var info);
            if (copy == null) { p.Log.AppendLine("gesture: WARN the Gesture controller has no base controller — gesture layer behaviours may run twice while seated"); return ctrl; }
            p.Log.AppendLine($"gesture: 빌드 사본 — 상태 기계까지 복사, behaviour {info.Behaviours}개 뺌" + (info.WasOverride ? " (Override 컨트롤러 → 바탕 + 덮어쓴 클립)" : ""));
            var ls = copy.layers;
            AvatarMask play = !g.isDefault && g.mask != null ? g.mask : (ls.Length > 0 ? ls[0].avatarMask : null);
            if (play == null)
            {
                var id = AssetDatabase.FindAssets("vrc_HandsOnly t:AvatarMask").FirstOrDefault();
                if (id != null) play = AssetDatabase.LoadAssetAtPath<AvatarMask>(AssetDatabase.GUIDToAssetPath(id));
            }
            if (play == null) { p.Log.AppendLine("gesture: WARN no hand mask found for the gesture layers — a gesture layer may override the sitting pose"); return copy; }

            int setN = 0, cutN = 0;
            for (int i = 0; i < ls.Length; i++)
            {
                var m = ls[i].avatarMask;
                if (m == null) { ls[i].avatarMask = play; setN++; continue; }
                bool extra = false;
                for (int b = 0; b < (int)AvatarMaskBodyPart.LastBodyPart; b++)
                    if (m.GetHumanoidBodyPartActive((AvatarMaskBodyPart)b) && !play.GetHumanoidBodyPartActive((AvatarMaskBodyPart)b)) extra = true;
                if (!extra) continue;
                var cut = new AvatarMask { name = m.name + " & " + play.name };
                for (int b = 0; b < (int)AvatarMaskBodyPart.LastBodyPart; b++)
                    cut.SetHumanoidBodyPartActive((AvatarMaskBodyPart)b, m.GetHumanoidBodyPartActive((AvatarMaskBodyPart)b) && play.GetHumanoidBodyPartActive((AvatarMaskBodyPart)b));
                cut.transformCount = m.transformCount;
                for (int t = 0; t < m.transformCount; t++) { cut.SetTransformPath(t, m.GetTransformPath(t)); cut.SetTransformActive(t, m.GetTransformActive(t)); }
                p.Ctx.AssetSaver.SaveAsset(cut);
                ls[i].avatarMask = cut; cutN++;
            }
            if (setN == 0 && cutN == 0) { p.Log.AppendLine($"gesture: 레이어 마스크 그대로({play.name} 안)"); return copy; }
            copy.layers = ls;
            p.Log.AppendLine($"gesture: 레이어 마스크 보정 — 없음→{play.name} {setN}개, 겹치는 부위만 {cutN}개 (빌드 사본)");
            return copy;
        }

        // ---------------------------------------------------------------- 상대 경로 기준
        // MA AvatarObjectReference는 referencePath가 비면 targetObject도 안 본다 → 받는 쪽에서 어디에 두든 실제 경로로 채운다.
        //   targetObject는 MA 밖에서 못 쓰는 필드라 SerializedObject로
        static void FillRelativeRoots(Pass p)
        {
            string path = AnimationUtility.CalculateTransformPath(p.Holder, p.Root);
            int n = 0;
            foreach (var comp in p.Holder.GetComponentsInChildren<ModularAvatarMergeAnimator>(true))
            {
                if (comp.pathMode != MergeAnimatorPathMode.Relative) continue;
                var so = new SerializedObject(comp);
                so.FindProperty("relativePathRoot.referencePath").stringValue = path;
                so.FindProperty("relativePathRoot.targetObject").objectReferenceValue = p.Holder.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            p.Log.AppendLine($"paths: 상대 경로 Merge Animator {n}개 기준 → '{path}'");
        }

        static void RemoveMarkers(Pass p)
        {
            var marks = p.Root.GetComponentsInChildren<WheelchairRoot>(true);
            foreach (var m in marks) Object.DestroyImmediate(m);
            p.Log.AppendLine($"marker: WheelchairRoot {marks.Length}개 제거");
        }

        // ---------------------------------------------------------------- 풀 트래킹 오프셋 배율·바퀴 (WheelchairFit)
        static void ScaleFbt(Pass p)
        {
            var fx = p.Fx;
            if (fx == null) { p.Log.AppendLine("fbt: FX 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            int n = WheelchairFit.ScaleFbtOffsets(fx, p.Root, p.Holder, p.EnsureTemp, p.Log);
            p.Log.AppendLine($"fbt: 커브 {n}개");
        }

        static void SpinSpeed(Pass p)
        {
            var fx = p.Fx;
            if (fx == null) { p.Log.AppendLine("spin: FX 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WheelchairFit.SetSpinSpeed(fx, p.Root, p.Holder, p.Log);
        }

        // 앉은 자세 선택(9-74): 빌드 사본 Action의 자세 트리 — 자세 클립 골반을 기본 자세에 맞춘 사본으로 + 흔들기 레이어 Layer Control 인덱스 (WcPose)
        static void SitPoses(Pass p)
        {
            var act = p.Action;
            if (act == null) { p.Log.AppendLine("pose: Action 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WcPose.KeepHips(act, p.Root, p.NewCopy, p.Writable, p.St.HeadDrop, p.Log);
            WcPose.FixSwingLayerControl(act, p.Writable, p.Log);
        }

        // 좌석 관통 시 몸 올림(fitB가 잰 값): 빌드 사본 Action의 앉기 클립·골반 추종 오프셋·센서 (WheelchairFit.ApplySeatRaise)
        static void SeatRaise(Pass p)
        {
            var act = p.Action;
            if (act == null) { p.Log.AppendLine("seat: Action 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WheelchairFit.ApplySeatRaise(act, p.Root, p.Holder, p.EnsureTemp, p.St);
        }

        // 옆으로 넘어지기(9-70 드리프트 B): 빌드 사본 Action 'Wheelchair Sit'의 Fall 상태 몸 클립 + FX 'Wheelchair Fall'의 WC_Root 클립 (WcFall.Bake)
        static void FallOver(Pass p)
        {
            var act = p.Action;
            var fx = p.Fx;
            if (act == null) { p.Log.AppendLine("fall: Action 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WcFall.FixArmsLayerControl(act, p.Writable, p.Log);   // 굽기가 빠져도 인덱스는 맞춘다(틀린 레이어 weight를 올리지 않게)
            if (!WcFeatures.Active(p.Mark, nameof(WheelchairRoot.fallOver)))
            {
                p.Log.AppendLine("fall: " + (p.Mark.fallOver ? "드리프트 불꽃 끔(인스펙터) — 넘어지기도 같이 빠짐" : "넘어지기 끔(인스펙터)") + " — 굽기 건너뜀(메뉴 칸은 features 패스가 뺌)");
                return;
            }
            if (!WcFall.Bake(act, fx, p.Root, p.Holder, p.Writable, p.SaveNew, p.Log, out p.St.FallContact) || fx == null) return;
            // 넘어질 때·일어날 때 표정(9-104) — 굽기가 된 때만. 실패해도 넘어지기는 그대로(WARN)
            if (!WcFeatures.Active(p.Mark, nameof(WheelchairRoot.fallFace))) { p.Log.AppendLine("fall: 넘어질 때 표정 끔(인스펙터) — 표정 레이어 건너뜀"); return; }
            try { WcFallFace.Add(fx, p.Desc, p.Root, p.St.FallContact, p.SaveNew, p.Log); }
            catch (System.Exception e)
            {
                p.Log.AppendLine("fall: WARN fall-over expressions could not be made — falling works without them (" + e.Message + ")");
                p.Log.AppendLine("fall: " + e);
            }
        }

        // VR 앉은 자세를 머리 높이만큼(9-26): Contact 2개 추가 + 빌드 사본 Action의 블렌드 트리 문턱값·올린 클립 (WheelchairFit.SetHeadHeight)
        static void HeadHeight(Pass p)
        {
            var act = p.Action;
            if (act == null) { p.Log.AppendLine("height: Action 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WheelchairFit.SetHeadHeight(act, p.Root, p.Holder, p.NewCopy, p.SaveNew, p.St);
        }

        // VRChat 풀 바디 트래킹 일반 모드(9-41): Contact 3개 추가 + 빌드 사본 Action 트래커 상태의 블렌드 트리 문턱값·올린/내린 클립 (WheelchairFit.SetHipHeight)
        static void HipHeight(Pass p)
        {
            var act = p.Action;
            if (act == null) { p.Log.AppendLine("hip: Action 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WheelchairFit.SetHipHeight(act, p.Root, p.Holder, p.NewCopy, p.SaveNew, p.St);
        }

        // 앉아 있는 동안 AFK(WheelchairAfk): 빌드 사본 Action의 Hold 루프 멈춤·복귀, Action·FX의 아바타 자체 AFK 막기
        static void Afk(Pass p)
        {
            var act = p.Action;
            var fx = p.Fx;
            if (act == null) { p.Log.AppendLine("afk: Action 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WheelchairAfk.PauseHoldLoop(act, p.Writable, p.Log);
            WheelchairAfk.PassThroughEmptyStates(act, p.Writable, p.Log);
            WheelchairAfk.BlockAvatarAfk(act, "Action", p.Writable, p.Log);
            if (fx != null)
            {
                WheelchairAfk.BlockAvatarAfk(fx, "FX", p.Writable, p.Log);
                WheelchairAfk.SetVanish(fx, p.Mark != null && p.Mark.afkVanish == AfkVanish.Instant, p.Log);
            }
            else p.Log.AppendLine("afk: FX 없음 또는 빌드용 복제본 아님 — FX 쪽 AFK 막기 건너뜀");
        }

        // 앉은 채 AFK 모션(9-56): 굽기 → Action·FX 레이어. 실패해도 빌드는 계속(WARN)
        static void AfkMotionPass(Pass p)
        {
            var setting = p.Mark != null ? p.Mark.afkMotion : AfkMotion.Auto;
            if (setting == AfkMotion.Off) { p.Log.AppendLine("afkmotion: 끔(인스펙터) — 건너뜀"); return; }
            var desc = p.Desc;
            var act = p.Action;
            var fx = p.Fx;
            if (act == null || fx == null) { p.Log.AppendLine("afkmotion: WARN Action/FX controller not found — AFK motion skipped"); return; }
            if (WcAfkLayers.HasOtherAfk(act)) { p.Log.AppendLine("afkmotion: 아바타에 AFK 모션 모듈이 이미 있음(Wheelchair AFK·WheelchairPlus AFK 레이어) — 건너뜀"); return; }
            var anim = p.Root.GetComponent<Animator>();
            if (anim == null || !anim.isHuman) { p.Log.AppendLine("afkmotion: WARN the avatar is not humanoid — AFK motion skipped"); return; }
            var t0 = System.DateTime.Now;
            // 실패하면 붙이다 만 레이어·파라미터를 되돌린다(2026-11-28 A2 — 전엔 Action 레이어만 붙고 FX가 실패하면 일어나 걸어간 뒤 사라지지 않고 서 있었다).
            //   AFK 모션이 아바타에 남기는 건 두 컨트롤러의 레이어·파라미터뿐(새 클립·머티리얼은 빌드 컨테이너에 남아도 아무도 안 가리킴)
            var actLayers = act.layers; var actParams = act.parameters;
            var fxLayers = fx.layers; var fxParams = fx.parameters;
            try
            {
                // 굽기 전에 외부 의존(lilToon 유틸 리플렉션·셰이더)을 확인 — 굽고 나서 FX에서 실패하지 않게(A2). 성공이면 아무것도 안 쓴다
                var why = WcAfkLayers.Preflight(p.Root, p.Holder);
                if (why != null) { p.Log.AppendLine("afkmotion: WARN AFK motion could not be made — the avatar just stays seated while AFK (" + why + ")"); return; }
                var faces = WcAfkFaceMap.From(desc, p.Root, p.Log);
                var res = WcAfkMotion.Bake(p.Root, setting, faces, p.SaveNew, p.Log);
                WcAfkLayers.AddAction(act, res, res.Face != null, p.SaveNew, p.Log);
                WcAfkLayers.AddFx(fx, p.Root, p.Holder, res, p.Mark != null ? p.Mark.afkVanish : AfkVanish.Dissolve, p.SaveNew, p.Log);
                WcAfkBakeRecord.Put(new WcAfkBakeRecord.Entry
                {
                    avatar = p.Ctx.AvatarRootObject.name, time = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    setting = (int)setting, motion = (int)res.Motion, oneArmGap = res.OneArmGap, gap = res.HeadGap,
                });
                p.Log.AppendLine($"afkmotion: 끝 — {(System.DateTime.Now - t0).TotalSeconds:F1}초");
            }
            catch (System.Exception e)
            {
                act.layers = actLayers; act.parameters = actParams;
                fx.layers = fxLayers; fx.parameters = fxParams;
                p.Log.AppendLine("afkmotion: WARN AFK motion could not be made — the avatar just stays seated while AFK (" + e.Message + ")");
                p.Log.AppendLine("afkmotion: " + e);
                p.Log.AppendLine("afkmotion: Action·FX 레이어·파라미터를 굽기 전으로 되돌림");
            }
        }

        // 크기 무관(9-53): FX 레이어가 높이 Receiver의 Scaler 크기를 ScaleFactorInverse에 맞춘다 (WheelchairFit.AddHeightScaleLayer)
        static void HeightScale(Pass p)
        {
            var fx = p.Fx;
            if (fx == null) { p.Log.AppendLine("scale: WARN FX controller not found — height follow may break when the avatar is resized"); return; }
            p.St.HeightScaled = WheelchairFit.AddHeightScaleLayer(fx, p.Root, p.SaveNew, p.Log);
        }

        // 드리프트 타이어 자국(9-70 드리프트 A 2차): Trail Renderer 너비는 월드 단위라 배율을 안 따른다 → 빌드 때 맞추고 ScaleFactor 레이어(WcDriftMarks)
        static void DriftMarks(Pass p)
        {
            var fx = p.Fx;
            if (p.Mark != null && !p.Mark.driftSparks) { p.Log.AppendLine("marks: 드리프트 불꽃 끔(인스펙터) — 건너뜀"); return; }
            if (fx == null) { p.Log.AppendLine("marks: FX 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            WcDriftMarks.Apply(fx, p.Root, p.Holder, p.SaveNew, p.Log);
        }

        // 드리프트 불꽃(9-70) FX 레이어 'Wheelchair Drift …'와 넘어지기 두 레이어('Wheelchair Fall'·'Wheelchair Fall Judge', 9-79)의 WD를
        //   아바타 FX 다수결로(9-65 규칙). MA matchAvatarWriteDefaults는 아바타가 한쪽(전부 on/전부 off)일 때만 맞추고 섞여 있으면 원본(off) 그대로라,
        //   Height Scale 레이어와 같은 기준으로 맞춘다. 넘어지기는 굽기(fall 패스)가 중간에 빠져도 여기서 맞춘다
        static void DriftWriteDefaults(Pass p)
        {
            var fx = p.Fx;
            if (fx == null) { p.Log.AppendLine("drift: FX 없음 또는 빌드용 복제본 아님 — 건너뜀"); return; }
            var layers = fx.layers.Where(l => l.name.StartsWith(WcConst.DriftLayerPrefix) || l.name == WcFall.FxLayer || l.name == WcFall.JudgeLayer || l.name == WcConst.BellLayer).ToArray();
            if (layers.Length == 0) { p.Log.AppendLine("drift: 드리프트·넘어지기·종 레이어 없음 — 건너뜀"); return; }
            bool wd = WheelchairFit.AvatarWriteDefaults(fx, out int wdOn, out int wdOff);
            int n = 0, skipped = 0;
            foreach (var l in layers)
                foreach (var cs in l.stateMachine.states)
                {
                    if (cs.state.writeDefaultValues == wd) continue;
                    if (!p.Writable(cs.state)) { skipped++; continue; }   // 원본 에셋은 안 고친다
                    cs.state.writeDefaultValues = wd; n++;
                }
            p.Log.AppendLine($"drift: {string.Join(", ", layers.Select(l => l.name))} — WD {(wd ? "on" : "off")}(아바타 FX 상태 on {wdOn} / off {wdOff}), 바꾼 상태 {n}" + (skipped > 0 ? $", 원본이라 건너뜀 {skipped}" : ""));
        }

        // ---------------------------------------------------------------- bell (9-87)
        // 종 FX 레이어의 VRC Animator Play Audio SourcePath는 프리팹 루트 기준 상대 경로 — MA(Relative Merge Animator)·NDMF가 아바타 루트 기준으로 고친다.
        //   그 결과가 빌드 아바타의 AudioSource에 닿는지만 확인한다(고치지 않음). AAO는 이 뒤에 돌고 자기가 옮긴 경로를 스스로 고친다(Pyrite wheelchair-plus 4-2 확인)
        static void BellCheck(Pass p)
        {
            if (p.Mark != null && !p.Mark.bell) { p.Log.AppendLine("bell: 종 끔(인스펙터) — 확인 건너뜀(종 오브젝트는 leaveout 패스가 지움)"); return; }
            var bell = p.Holder.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == WcConst.BellName);
            var fxAny = p.Desc.baseAnimationLayers.FirstOrDefault(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController as AnimatorController;
            var layer = fxAny != null ? fxAny.layers.FirstOrDefault(l => l.name == WcConst.BellLayer) : null;
            if (bell == null && layer == null) { p.Log.AppendLine("bell: 종 없음 — 건너뜀"); return; }
            if (bell == null || layer == null || layer.stateMachine == null)
            {
                p.Log.AppendLine($"WARN Bell: the bell object ({(bell != null ? "found" : "missing")}) and its FX layer '{WcConst.BellLayer}' ({(layer != null ? "found" : "missing")}) do not match — the bell may not show or ring. Re-import the package.");
                return;
            }
            var audios = layer.stateMachine.states.SelectMany(s => s.state.behaviours).OfType<VRCAnimatorPlayAudio>().ToList();
            int bad = 0;
            foreach (var pa in audios)
            {
                var t = string.IsNullOrEmpty(pa.SourcePath) ? null : p.Root.Find(pa.SourcePath);
                if (t != null && t.GetComponent<AudioSource>() != null) continue;
                bad++;
                p.Log.AppendLine($"WARN Bell: the sound source path '{pa.SourcePath}' does not reach an AudioSource — the bell will be silent.");
            }
            var contacts = bell.GetComponentsInChildren<VRC.SDK3.Dynamics.Contact.Components.VRCContactReceiver>(true);
            if (contacts.Length == 0) p.Log.AppendLine("WARN Bell: no Contact Receiver under the bell — it cannot be pressed.");
            p.Log.AppendLine($"bell: '{AnimationUtility.CalculateTransformPath(bell, p.Root)}' · Play Audio {audios.Count}개" +
                (audios.Count > 0 ? $" → '{audios[0].SourcePath}'" : "") + $"{(bad == 0 ? " OK" : $" — 못 닿음 {bad}")} · Contact Receiver {contacts.Length}개 · 배율 {bell.lossyScale.x:F3}");
        }

        // ---------------------------------------------------------------- follow
        // VRC constraint의 끈 축(회전 X·Z)은 부모 기준 local 값으로 채워진다. Bone Proxy가 WC_HipRef를 골반 밑으로 옮기면
        // 그 자식 WC_FollowHips가 골반 기울기를 물려받아 '회전은 Y만'이 안 먹는다(2026-10-17 Play 실측) → 수평인 아바타 루트 밑으로.
        static void LevelFollowHips(Pass p)
        {
            var root = p.Root;
            var follow = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == WcConst.FollowName);
            if (follow == null) { p.Log.AppendLine("follow: WC_FollowHips 없음 — 건너뜀"); return; }
            string before = AnimationUtility.CalculateTransformPath(follow, root);
            if (follow.parent == root) { p.Log.AppendLine("follow: 이미 루트 밑 — " + before); return; }
            follow.SetParent(root, true);
            string after = AnimationUtility.CalculateTransformPath(follow, root);
            // 밑에 있는 WC_FBTOffset(풀 트래킹 밀림, 1.0.1~)을 움직이는 커브도 따라 옮긴다 — 안 하면 경로가 끊겨 밀림이 안 된다
            int n = 0;
            var desc = p.Desc;
            foreach (var l in desc.baseAnimationLayers.Concat(desc.specialAnimationLayers))
            {
                var ac = l.animatorController as AnimatorController;
                if (ac == null || !p.Ctx.IsTemporaryAsset(ac)) continue;
                n += WheelchairFit.RemapPaths(ac, before, after, p.EnsureTemp);
            }
            p.Log.AppendLine($"follow: {before} → {after} (local rot {follow.localEulerAngles}), 애니메이션 경로 {n}개 따라 옮김");
        }
    }
}
#endif
