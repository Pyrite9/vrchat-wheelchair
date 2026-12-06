// Pyrite9 Wheelchair — WheelchairRoot 인스펙터(UI Toolkit, 디자인 'Assay'), Kit의 KitInspector 위에 얹는다
//   (Editor/Kit/ — Kit 프로젝트에서 stamp.py가 찍은 사본: 머리·버전 상자·소개 틀·LAST BUILD 틀·CHANGELOG·공용 컨트롤·300 ms 폴링·USS).
//   소개 + 앉은 모습 미리보기(WcSitPreview) · 01 기본(메뉴 언어) · 02 기능(늘 들어가는 것 + 기능 카드 10개 — 체크 + 이름 · 설명 · 메뉴 자리,
//   끄면 빌드 때 빠짐(플러그인 features·leaveout 패스), 바닥 고정 카드에 조건 상자, 2026-11-28) · 03 메뉴(설치 위치 — Kit MenuInstall, 빌드 때
//   플러그인이 KitMenuBuild.Resolve + Place로 적용, 칸은 한 줄) · 04 미세 조정(Kit 게이지, ±0.10 m, 끌기·두 번 누르면 0) · 05 AFK(모션 자동/한쪽/V — 끔은 02 기능 ·
//   사라지기 디졸브/즉시) · 06 마지막 빌드(WcBuildRecord = KitBuildRecord<Entry>, 뺀 기능 칸, 동기화 비트 칸(9-118), 경고는 WcWarnText가 사용자 문장으로) · 07 변경 기록(README 3종).
//   접힘 상태는 EditorPrefs(Pyrite9WC. — Kit 이전과 같은 키). 문구는 메뉴 언어를 따라간다. 칸 툴팁 앞머리에 README가 쓰는 영어 이름.
//   다시 그리기: 메뉴 언어·빌드 기록·AFK 굽기 기록이 바뀌면 전체(Key), 버튼 묶음·게이지·기능 카드·AFK 설명·미리보기 막대는 제자리(live).
//   스타일: Kit/Core/KitInspector.uss(접두 wc-) 다음에 WheelchairInspector.uss(이 스크립트 옆, 휠체어에만 있는 것) — 못 찾아도 동작은 같다.
#if UNITY_EDITOR
using System.Collections.Generic;
using Pyrite9.Wheelchair.Kit;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.SDK3.Avatars.Components;

namespace Pyrite9.Wheelchair
{
    [CustomEditor(typeof(WheelchairRoot))]
    public class WheelchairRootEditor : KitInspector
    {
        const float GaugeRange = 0.10f;   // m — 자동 올림 상한(10 cm)과 같은 폭

        protected override int Lang => serializedObject.FindProperty("menuLanguage").intValue;

        protected override string StyleSheetName => "WheelchairInspector.uss";

        // 미세 조정 값은 게이지 폭(±0.10 m)을 넘겨 쳐도 그대로 둔다(Kit 이전과 같음 — 게이지는 끝에 붙어 보임)
        protected override bool ClampTypedDefault => false;

        // AFK 굽기 기록(afk_bakes.json)도 빌드 기록처럼 바뀌면 다시 그린다
        protected override string KeyExtra() => WcAfkBakeRecord.Stamp().ToString();

        protected override IEnumerable<VisualElement> Sections()
        {
            yield return BasicSection();
            yield return FeatureSection();   // 02 기능 — 체크 칸(끄면 빌드 때 빠짐)
            // 03 메뉴: 설치 위치(메뉴 에셋 또는 MA Menu Item — 한 줄, 고른 쪽 칸으로 바뀜, 2026-12-02 다섯 기믹 통일) + 아바타 메뉴 트리 + 빌드 전 경고 — Kit MenuInstall
            yield return MenuInstallSection("installTo", "installToItem",
                new[] { "the 'Wheelchair' submenu", "「車椅子」サブメニュー", "'휠체어' 하위 메뉴" }, oneRow: true);
            yield return OffsetSection();
            yield return AfkSection();
        }

        public override VisualElement CreateInspectorGUI()
        {
            var r = base.CreateInspectorGUI();
            // 미리보기가 켜지고 꺼지는 건 폴링(300 ms)을 기다리지 않고 바로
            System.Action onPreview = () => { if (r.panel != null) previewRefresh?.Invoke(); };
            WcSitPreview.Changed += onPreview;
            r.RegisterCallback<DetachFromPanelEvent>(_ => WcSitPreview.Changed -= onPreview);
            return r;
        }

        int Prop(string path) { var p = serializedObject.FindProperty(path); return p != null ? p.intValue : 0; }

        // ---------------------------------------------------------------- 머리·소개
        // 휠체어 선 그림(34×34): 바퀴 두 겹 · 앞바퀴 · 등받이에서 발판까지 한 줄 · 손잡이
        protected override void DrawGlyph(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            p.strokeColor = Gold;
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            void Circle(float x, float y, float r, float w)
            {
                p.lineWidth = w;
                p.BeginPath();
                p.Arc(new Vector2(x, y), r, Angle.Degrees(0f), Angle.Degrees(360f));
                p.ClosePath();
                p.Stroke();
            }
            Circle(14f, 22f, 9f, 1.5f);
            Circle(14f, 22f, 6.5f, 0.8f);
            Circle(27f, 29f, 2.5f, 1.5f);
            p.lineWidth = 1.5f;
            p.BeginPath();
            p.MoveTo(new Vector2(9f, 4f)); p.LineTo(new Vector2(11f, 14f)); p.LineTo(new Vector2(23f, 14f)); p.LineTo(new Vector2(27f, 26f));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(7f, 4f)); p.LineTo(new Vector2(11f, 4f));
            p.Stroke();
        }

        protected override string Intro() => T(lang, "Drop it into a humanoid avatar — it fits itself to that avatar when you build. Your scene is not changed.",
            "ヒューマノイドのアバターに入れるだけで、ビルド時にそのアバターに合わせます。シーンは変わりません。",
            "휴머노이드 아바타에 넣기만 하면 빌드할 때 그 아바타에 맞춰집니다. 씬은 바뀌지 않습니다.");

        // 늘 들어가는 것(끌 수 없는 휠체어 본체) — 끌 수 있는 기능은 02 기능 섹션의 체크 칸(FeatureList). 기능이 바뀌면 README와 같이 고친다
        static readonly string[][] features =
        {
            new[] { "You sit down on desktop and in VR alike — your fingers still follow your gestures",
                    "デスクトップでも VR でも座った姿勢になります。指はジェスチャーのまま",
                    "데스크톱에서도 VR에서도 앉은 자세가 됩니다. 손가락은 제스처대로" },
            new[] { "Lift yourself with Space Drag and the chair comes up with you, whatever your avatar's size (up to about 2.5 m)",
                    "Space Drag で持ち上げると車椅子も一緒に上がります（アバターの大きさに関係なく約 2.5 m まで）",
                    "Space Drag로 몸을 올리면 휠체어도 같이 올라옵니다(아바타 크기와 상관없이 약 2.5 m까지)" },
            new[] { "With full-body tracking, your seated legs follow your hip tracker",
                    "フルトラでは、座った脚が腰のトラッカーについてきます",
                    "풀 바디 트래킹에서는 앉은 다리가 골반 트래커를 따라옵니다" },
            new[] { "The wheels and casters roll as you move",
                    "動くと車輪とキャスターが回ります",
                    "움직이면 바퀴와 캐스터가 굴러갑니다" },
            new[] { "While you're seated, your avatar's own AFK and emote animations don't interrupt (back to normal when the wheelchair is off)",
                    "座っている間は、アバター自身の AFK・エモートが割り込みません（車椅子をオフにすると元どおり）",
                    "앉아 있는 동안은 아바타 자체 AFK·이모트가 끼어들지 않습니다(휠체어를 끄면 원래대로)" },
        };
        protected override string[][] Features => features;

        // 소개 + 미리보기 막대. 기능 목록은 02 기능 섹션으로 옮겼다(체크 칸 + 설명 — 관리자 2026-11-28 '모든 기능은 체크박스로')
        protected override VisualElement AboutSection()
        {
            var sec = Box("wc-section");
            sec.Add(Label(Intro(), "wc-intro"));
            sec.Add(PreviewBar());
            return sec;
        }

        // ---------------------------------------------------------------- 앉은 모습 미리보기
        System.Action previewRefresh;

        VisualElement PreviewBar()
        {
            var bar = Box("wc-preview");
            var wr = (WheelchairRoot)target;
            void Fill()
            {
                bar.Clear();
                if (wr == null) return;
                var desc = wr.GetComponentInParent<VRCAvatarDescriptor>(true);
                bool on = desc != null && WcSitPreview.IsActiveFor(desc.gameObject);
                bool stale = WcSitPreview.Stale(wr);
                var row = Box("wc-preview__row");
                string label = WcSitPreview.Busy ? T(lang, "Building…", "作成中…", "만드는 중…")
                    : on ? T(lang, "Sitting preview — on", "座った姿のプレビュー — オン", "앉은 모습 미리보기 — 켜짐")
                    : T(lang, "Preview sitting", "座った姿をプレビュー", "앉은 모습 미리보기");
                var btn = new Button(() =>
                {
                    if (on) WcSitPreview.Stop();
                    else WcSitPreview.Start(wr);
                }) { text = label };
                btn.AddToClassList("wc-preview__toggle");
                if (on) btn.AddToClassList("wc-preview__toggle--on");
                btn.SetEnabled(desc != null && !WcSitPreview.Busy && !EditorApplication.isPlaying);
                row.Add(btn);
                if (on && stale)
                {
                    var refresh = Button(T(lang, "Refresh", "更新", "새로 고침"), () => WcSitPreview.Start(wr), "wc-preview__refresh");
                    refresh.SetEnabled(!WcSitPreview.Busy && !EditorApplication.isPlaying);   // 만드는 중에 또 누르면 사본이 선 채 남았다(2026-11-28 A4)
                    row.Add(refresh);
                }
                bar.Add(row);
                string note = desc == null ? T(lang, "Available when the wheelchair is inside an avatar.", "アバターの中にあるときに使えます。", "아바타 안에 있을 때 쓸 수 있습니다.")
                    : WcSitPreview.LastError != null ? WcSitPreview.LastError
                    : on && stale ? T(lang, "Settings changed — refresh to see them.", "設定が変わりました。更新すると反映されます。", "설정이 바뀌었습니다. 새로 고침하면 반영됩니다.")
                    : on ? T(lang, "A built copy, seated (desktop pose). Scene view only, never saved. The avatar is hidden in the Scene view until you turn this off.",
                             "ビルドしたコピーを座らせて表示（デスクトップの姿勢）。Scene ビューのみ・保存されません。オフにするまでアバターは Scene ビューで隠れます。",
                             "빌드한 사본을 앉혀서 보여 줍니다(데스크톱 자세). Scene 뷰에서만 보이고 저장되지 않습니다. 끌 때까지 아바타는 Scene 뷰에서 숨겨집니다.")
                    : T(lang, "Builds a copy with your current settings and seats it in place (takes a few seconds).",
                          "今の設定でコピーをビルドして、その場に座らせます（数秒かかります）。",
                          "지금 설정으로 사본을 빌드해 그 자리에 앉혀 봅니다(몇 초 걸립니다).");
                var n = Label(note, "wc-note wc-preview__note");
                // 금색은 wc-note--gold(Kit 시트에서 .wc-note 뒤라 이긴다 — 옛 wc-fact__value--gold는 .wc-note 앞이라 회색으로 남았다)
                if (on && stale || WcSitPreview.LastError != null) n.AddToClassList("wc-note--gold");
                bar.Add(n);
            }
            // 제자리 갱신: 게이지를 끄는 도중 '설정이 바뀜'으로 넘어가도 인스펙터 전체를 다시 만들지 않게(끌기가 끊긴다)
            int State()
            {
                if (wr == null) return 0;
                var desc = wr.GetComponentInParent<VRCAvatarDescriptor>(true);
                bool on = desc != null && WcSitPreview.IsActiveFor(desc.gameObject);
                return unchecked((desc != null ? desc.GetInstanceID() : 0) * 31
                    + (on ? 1 : 0) + (WcSitPreview.Busy ? 2 : 0) + (WcSitPreview.Stale(wr) ? 4 : 0) + (EditorApplication.isPlaying ? 8 : 0)
                    + (WcSitPreview.LastError != null ? WcSitPreview.LastError.GetHashCode() * 16 : 0));
            }
            int shown = int.MinValue;
            previewRefresh = () => { int k = State(); if (k == shown) return; shown = k; Fill(); };
            live.Add(previewRefresh);
            return bar;
        }

        // ---------------------------------------------------------------- 01 기본
        VisualElement BasicSection()
        {
            var sec = Section(Num(), T(lang, "BASICS", "基本", "기본"), null);
            var grid = Rows();
            sec.Add(grid);
            Put(grid, Row(T(lang, "Menu language", "メニュー言語", "메뉴 언어"),
                "Menu Language — " + T(lang, "Expression Menu labels, applied at build.", "Expression Menu の表示。ビルド時に反映。", "Expression Menu 표시. 빌드 때 적용."), LanguageSeg()),
                T(lang, "The language for the menu and this inspector. The menu switches over when you build.",
                    "メニューとこのインスペクターの言語です。メニューはビルド時に切り替わります。",
                    "메뉴와 이 인스펙터에 쓰는 언어입니다. 메뉴는 빌드할 때 바뀝니다."));
            return sec;
        }

        // ---------------------------------------------------------------- 02 기능 (체크 칸 — 끄면 빌드 때 빠진다, 플러그인 features·leaveout 패스)
        // 기능 하나 = 카드: 체크 + 이름 · 설명 · 메뉴 자리(있으면). 꺼진 카드는 흐리게(제자리 갱신). 이름을 눌러도 켜고 끈다
        // 이름 표·열쇠·순서는 WcFeatures(플러그인 features·leaveout 패스, 빌드 기록 '뺀 기능'과 같은 표 — 2026-11-28)
        string FeatureName(string key) => WcFeatures.Name(key, lang);

        // 끌 수 있는 기능(체크 칸) — 자동 맞춤(빌드 설정이지만 끄고 켜는 것이라 여기)과 앉은 채 AFK 모션(afkMotion != Off) 포함
        static readonly string[] featureKeys = WcFeatures.Keys;

        // 기대는 기능(WcFeatures Needs) — 드리프트 불꽃 → 넘어지기 → 넘어질 때 표정(9-116)
        static string Needs(string key) => WcFeatures.Get(key)?.Needs;

        // 실제로 들어가는가(빌드의 WcFeatures.Active와 같게): 자기 체크 + 위 기능이 줄줄이 들어감
        bool FeatureActive(string key) => FeatureOn(key) && (Needs(key) == null || FeatureActive(Needs(key)));

        // 위로 올라가며 체크가 꺼진 첫 기능(없으면 null) — 카드에 'X 필요'로 적는다
        string OffAncestor(string key)
        {
            for (var k = Needs(key); k != null; k = Needs(k)) if (!FeatureOn(k)) return k;
            return null;
        }

        int Depth(string key) { int d = 0; for (var k = Needs(key); k != null; k = Needs(k)) d++; return d; }

        // 동기화 비트(9-118) — 빌드의 WcFeatures.SyncBits와 같은 규칙(Wheelchair/On 1 + 들어가는 기능의 Bits)을 지금 체크로
        int PlannedBits() { int b = WcFeatures.BaseBits; foreach (var k in featureKeys) if (FeatureActive(k)) b += WcFeatures.Get(k).Bits; return b; }
        string BitsText(int n) => T(lang, n == 1 ? "1 synced bit" : n + " synced bits", "同期 " + n + " ビット", "동기화 " + n + "비트");

        bool FeatureOn(string key)
        {
            if (key == "afkMotion") return Prop("afkMotion") != (int)AfkMotion.Off;
            var p = serializedObject.FindProperty(key);
            return p != null && p.boolValue;
        }

        void SetFeature(string key, bool on)
        {
            var p = serializedObject.FindProperty(key);
            if (p == null) return;
            if (key == "afkMotion")
            {
                if (on == (p.intValue != (int)AfkMotion.Off)) return;
                p.intValue = on ? (int)AfkMotion.Auto : (int)AfkMotion.Off;   // 다시 켜면 자동(기본값)
            }
            else
            {
                if (p.boolValue == on) return;
                p.boolValue = on;
            }
            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();
            RunLiveNow();
        }

        void RunLiveNow() { foreach (var a in live.ToArray()) a(); }

        // 체크 칸: Kit Check와 같은 모양(손으로 그린 체크)이지만 값은 FeatureOn/SetFeature로 — afkMotion(enum)도 같은 칸으로 다루려고
        VisualElement FeatureToggle(string key, out Toggle toggle)
        {
            var tg = new Toggle();
            tg.AddToClassList("wc-toggle");
            tg.SetValueWithoutNotify(FeatureOn(key));
            var mark = tg.Q(className: "unity-toggle__checkmark");
            if (mark != null)
                mark.generateVisualContent += mgc =>
                {
                    if (!tg.value) return;
                    var p = mgc.painter2D;
                    p.strokeColor = new Color32(0x15, 0x17, 0x1C, 0xFF);
                    p.lineWidth = 2f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    p.MoveTo(new Vector2(3.5f, 7.5f)); p.LineTo(new Vector2(6.5f, 10.5f)); p.LineTo(new Vector2(11.5f, 4.5f));
                    p.Stroke();
                };
            tg.RegisterValueChangedCallback(e => { SetFeature(key, e.newValue); mark?.MarkDirtyRepaint(); });
            toggle = tg;
            return tg;
        }

        // 카드 하나. menu = 메뉴 자리(없으면 null). extra = 설명 밑에 붙일 것(바닥 고정 조건 상자 등).
        //   딸린 카드(WcFeatures Needs — 드리프트 불꽃 ▸ 넘어지기 ▸ 넘어질 때 표정, 9-116)는 깊이만큼 들여 쓰고, 위 기능이 꺼지면 흐리게·잠금·'X 필요'
        VisualElement FeatureCard(string key, string desc, string menu, VisualElement extra = null)
        {
            int depth = Depth(key);
            var card = Box("wc-feat" + (depth >= 2 ? " wc-feat--child2" : depth == 1 ? " wc-feat--child" : ""));
            var head = Box("wc-feat__head");
            head.Add(FeatureToggle(key, out var tg));
            var name = Label(FeatureName(key), "wc-feat__name");
            name.RegisterCallback<ClickEvent>(_ => { if (tg.enabledInHierarchy) tg.value = !tg.value; });
            head.Add(name);
            var state = Label("", "wc-feat__state");
            head.Add(state);
            card.Add(head);
            card.Add(Label(desc, "wc-feat__desc"));
            int bits = WcFeatures.Get(key)?.Bits ?? 0;   // 이 기능이 쓰는 동기화 비트(9-118) — 메뉴 줄 끝에
            if (menu != null) card.Add(Label(T(lang, "Menu: ", "メニュー：", "메뉴: ") + menu + (bits > 0 ? " · " + BitsText(bits) : ""), "wc-feat__menu"));
            if (extra != null) card.Add(extra);
            Live(() => (FeatureOn(key) ? 1 : 0) + (OffAncestor(key) ?? "").GetHashCode() * 2, () =>
            {
                bool on = FeatureOn(key);
                string off = OffAncestor(key);
                bool parentOn = off == null;
                tg.SetValueWithoutNotify(on);
                tg.Q(className: "unity-toggle__checkmark")?.MarkDirtyRepaint();
                card.EnableInClassList("wc-feat--off", !on || !parentOn);
                tg.SetEnabled(parentOn);
                state.text = !parentOn ? T(lang, "needs " + FeatureName(off), FeatureName(off) + " が必要", FeatureName(off) + " 필요")
                    : on ? T(lang, "included", "入れる", "넣음") : T(lang, "left out", "入れない", "안 넣음");
            });
            return card;
        }

        string MenuPath(params string[] parts)
        {
            string root = T(lang, "Wheelchair", "車椅子", "휠체어");
            return root + " ▸ " + string.Join(" ▸ ", parts);
        }

        VisualElement FeatureSection()
        {
            var sec = Section(Num(), T(lang, "FEATURES", "機能", "기능"), null);
            var meta = Label("", "wc-section__meta");
            sec.Q(className: "wc-section__head").Add(meta);
            // 위 기능이 꺼져 같이 빠지는 것(드리프트 불꽃 끔 → 넘어지기·표정)은 켬으로 세지 않는다(카드도 흐림)
            int OnCount() { int c = 0; foreach (var k in featureKeys) if (FeatureActive(k)) c++; return c; }
            // 머리 오른쪽: 켠 개수 · 동기화 비트(지금 체크 기준 예측 — 빌드 뒤 실측은 '마지막 빌드', 9-118)
            Live(() => OnCount() * 100 + PlannedBits(), () =>
            {
                int n = OnCount();
                meta.text = T(lang, $"{n} / {featureKeys.Length} on", $"{n} / {featureKeys.Length} オン", $"{n} / {featureKeys.Length} 켬") + " · " + BitsText(PlannedBits());
            });
            sec.Add(Label(T(lang,
                "Untick anything you don't need. Its menu switch is left out of the avatar, along with the models and synced data only it uses. Takes effect from the next Play or upload; tick it again to bring it back.",
                "使わない機能はチェックを外してください。その機能のメニュースイッチと、その機能だけが使うモデルや同期データがアバターから外れます。次の Play・アップロードから反映され、チェックし直せば戻ります。",
                "필요 없는 기능은 체크를 끄세요. 그 기능의 메뉴 스위치와, 그 기능만 쓰는 모델·동기화 데이터가 아바타에서 빠집니다. 다음 Play·업로드부터 적용되고, 다시 체크하면 돌아옵니다."), "wc-desc"));

            // 늘 들어가는 것(휠체어 본체)
            var always = Box("wc-features wc-feat-always");
            always.Add(Label(T(lang, "ALWAYS INCLUDED", "常に入るもの", "늘 들어가는 것"), "wc-fold__title wc-feat-always__title"));
            foreach (var f in Features)
            {
                var row = Box("wc-feature");
                row.Add(Box("wc-feature__dot"));
                row.Add(Label(f[Mathf.Clamp(lang, 0, f.Length - 1)], "wc-feature__text"));
                always.Add(row);
            }
            sec.Add(always);

            sec.Add(FeatureCard("autoFit", T(lang,
                    "Sits the avatar down at build time and sizes the chair, seat and footrests to fit. Off: the chair keeps the size and position it has in the prefab, and only Fine tuning below is added to it. Following the hips and the height still work.",
                    "ビルド時にアバターを座らせてみて、車椅子の大きさや座面・足置きの位置を自動で合わせます。オフにすると、プレハブに置いたままの大きさ・位置に下の微調整だけを足します。腰への追従や高さ合わせはそのまま動きます。",
                    "빌드할 때 아바타를 앉혀 보고 휠체어 크기와 좌석·발판 위치를 알아서 맞춥니다. 끄면 프리팹에 놓인 크기·위치에 아래 미세 조정만 더합니다. 골반을 따라가는 것과 높이 맞춤은 그대로 동작합니다."), null));

            sec.Add(FeatureCard("fbtMode", T(lang,
                    "A menu switch for full-body tracking users (off at first). When it's on, your legs follow your trackers and the chair follows your hips, rolling back a little if your back or shins bump into it. Off: the switch isn't added — full-body users can still sit normally.",
                    "フルトラ向けのメニュースイッチです（最初はオフ）。オンにすると脚はトラッカーどおりに動き、車椅子は腰についてきます。背中やすねが当たると少し下がります。オフ：スイッチは入りません（フルトラでもふつうに座れます）。",
                    "풀 트래킹 사용자를 위한 메뉴 스위치입니다(처음엔 꺼짐). 켜면 다리는 트래커대로 움직이고 휠체어는 골반을 따라오며, 등이나 정강이가 닿으면 살짝 물러납니다. 끄면 스위치가 들어가지 않습니다(풀 트래킹이어도 평소처럼 앉을 수 있습니다)."),
                MenuPath(T(lang, "Full Body Tracking", "フルトラッキング", "풀 트래킹"))));

            sec.Add(FeatureCard("groundLock", T(lang,
                    "A menu switch that keeps you seated on the floor in VR (off at first). Even if you lift yourself with Space Drag, your view drops back to seated eye level about every half second. Off: the switch isn't added.",
                    "VR で床に座ったままにするメニュースイッチです（最初はオフ）。Space Drag で持ち上げても、約 0.5 秒ごとに視点が床に座った目の高さへ戻ります。オフ：スイッチは入りません。",
                    "VR에서 바닥에 앉은 채로 있게 해 주는 메뉴 스위치입니다(처음엔 꺼짐). Space Drag로 몸을 들어 올려도 약 0.5초마다 시점이 바닥에 앉은 눈높이로 돌아옵니다. 끄면 스위치가 들어가지 않습니다."),
                MenuPath(T(lang, "Ground Lock", "床に固定", "바닥 고정")), GroundLockConditions()));

            sec.Add(FeatureCard("sitPoses", T(lang,
                    "Lets you pick how you sit from the menu: default, legs crossed or swinging your legs. Off: you always sit in the default pose.",
                    "メニューから座り方を選べます：標準・足組み・足ぶらぶら。オフにすると、いつも標準の座り方になります。",
                    "메뉴에서 앉는 모습을 고를 수 있습니다: 기본 · 다리 꼬기 · 다리 흔들기. 끄면 늘 기본 자세로 앉습니다."),
                MenuPath(T(lang, "Pose", "姿勢", "자세"))));

            string gimmick = T(lang, "Gimmick", "ギミック", "기믹");
            sec.Add(FeatureCard("rearSeat", T(lang,
                    "A step at the back of the chair where a friend can hop on and ride along. Its switch is on from the start. Off: the step is folded away and neither the spot nor its switch is added.",
                    "車椅子の後ろに、友だちが乗って一緒に移動できるステップを付けます。スイッチは最初からオンです。オフ：ステップはたたまれ、乗る場所もスイッチも入りません。",
                    "휠체어 뒤에 친구가 올라타서 같이 다닐 수 있는 발판을 답니다. 스위치는 처음부터 켜져 있습니다. 끄면 발판은 접히고, 탈 자리도 스위치도 들어가지 않습니다."),
                MenuPath(gimmick, T(lang, "Rear Seat", "後部座席", "뒷좌석 탑승"))));

            sec.Add(FeatureCard("driftSparks", T(lang,
                    "Spin hard and skid, and sparks fly from the wheels while tire marks stay on the floor for a moment. Switch it on or off in the menu (on from the start). Off: the sparks and marks aren't added at all, and neither is Fall over below.",
                    "勢いよく回って滑ると、車輪から火花が散り、床にしばらくタイヤ跡が残ります。メニューで切り替えます（最初はオン）。オフ：火花も跡もまるごと入らず、下の「転倒」も入りません。",
                    "세게 돌며 미끄러지면 바퀴에서 불꽃이 튀고 바닥에 잠시 타이어 자국이 남습니다. 메뉴에서 켜고 끕니다(처음엔 켜짐). 끄면 불꽃도 자국도 아예 들어가지 않고, 아래 '넘어지기'도 같이 빠집니다."),
                MenuPath(gimmick, T(lang, "Drift Sparks", "ドリフト火花", "드리프트 불꽃"))));

            sec.Add(FeatureCard("fallOver", T(lang,
                    "With its switch on (off at first), drifting for about a second throws you out of the chair — then you get back up and sit down again. The motion is made to fit your avatar at build time, so building takes a bit longer. Off: neither the switch nor the motion is added.",
                    "スイッチをオンにしておくと（最初はオフ）、1 秒ほどドリフトしたとき車椅子から投げ出されて転び、起き上がってまた座ります。動きはビルド時にアバターに合わせて作るので、ビルドが少し長くなります。オフ：スイッチも動きも入りません。",
                    "스위치를 켜 두면(처음엔 꺼짐) 1초쯤 드리프트했을 때 휠체어에서 튕겨 나가 넘어지고, 다시 일어나 앉습니다. 동작은 빌드할 때 아바타에 맞춰 만들어서 빌드가 조금 길어집니다. 끄면 스위치도 동작도 들어가지 않습니다."),
                MenuPath(gimmick, T(lang, "Fall Over", "転倒", "넘어지기"))));
            sec.Add(FeatureCard("fallFace", T(lang,
                    "Your face reacts too — surprised and in pain when you fall, straining and then relieved as you get up. Any face your avatar has no blendshape for is simply skipped.",
                    "表情も変わります。転ぶときは驚いて痛がり、起き上がるときは力んでからほっとした顔に。アバターに合うシェイプキーがない表情は飛ばします。",
                    "표정도 따라 바뀝니다. 넘어질 때는 놀라고 아파하고, 일어날 때는 힘주다가 안도합니다. 아바타에 맞는 셰이프키가 없는 표정은 건너뜁니다."),
                null));

            sec.Add(FeatureCard("bell", T(lang,
                    "A little bell on the side of the chair. Bring it out from the menu (it's hidden at first); it rings when you — or someone else — presses it. Off: the bell isn't added.",
                    "車椅子の横に小さな呼び鈴を付けます。メニューで出して（最初は隠れています）、自分でも他の人でも押すと鳴ります。オフ：呼び鈴は入りません。",
                    "휠체어 옆에 작은 호출벨을 답니다. 메뉴에서 꺼내고(처음엔 숨겨져 있음), 나든 다른 사람이든 누르면 울립니다. 끄면 호출벨이 들어가지 않습니다."),
                MenuPath(gimmick, T(lang, "Bell", "ベル", "종"))));

            sec.Add(FeatureCard("afkMotion", T(lang,
                    "Go AFK while seated and you stand up, stretch, wander off and fade away — then come back and sit down when you return. Made to fit your avatar at build time; the stretch and the fade are set in the AFK section. Off: you just stay seated.",
                    "座ったまま AFK になると、立ち上がって伸びをし、歩いて消えていきます。戻ってくるとまた座ります。ビルド時にアバターに合わせて作り、伸び方と消え方は AFK 欄で選べます。オフ：座ったままになります。",
                    "앉은 채 AFK가 되면 일어나 기지개를 켜고 걸어가 사라지고, 돌아오면 다시 앉습니다. 빌드할 때 아바타에 맞춰 만들고, 기지개 모양과 사라지는 방식은 AFK 칸에서 고릅니다. 끄면 그냥 앉아 있습니다."),
                null));
            return sec;
        }

        // 바닥 고정이 의도대로 묶이는 조건(own-model 9-108~9-111 — 시점 되돌리기는 3점 VR에서만, 관리자 11-28 '리드미에만 있으면 안 본다')
        VisualElement GroundLockConditions()
        {
            var box = Box("wc-feat__cond");
            box.Add(Label(T(lang, "To stay on the floor as intended, all three need to be true:",
                "意図どおり床に固定されるのは、次の 3 つがそろったときです：",
                "의도대로 바닥에 붙어 있으려면 세 가지가 모두 맞아야 합니다:"), "wc-feat__cond-title"));
            void Item(string en, string jp, string ko)
            {
                var row = Box("wc-feature");
                row.Add(Box("wc-feature__dot"));
                row.Add(Label(T(lang, en, jp, ko), "wc-feat__cond-text"));
                box.Add(row);
            }
            Item("In VRChat's settings, full-body tracking (FBT) is not allowed — just your headset and controllers",
                 "VRChat の設定でフルボディトラッキング（FBT）の許可がオフ — ヘッドセットとコントローラーだけ",
                 "VRChat 설정에서 풀 바디 트래킹(FBT) 허용이 꺼져 있음 — 헤드셋과 컨트롤러만 쓰는 상태");
            Item("You're in VR (on desktop you just sit as usual)",
                 "VR で使っている（デスクトップではいつもどおり座ります）",
                 "VR에서 쓰는 중(데스크톱에서는 평소처럼 앉습니다)");
            Item("The wheelchair's Full Body Tracking switch is off (turning it on lets go of the floor)",
                 "車椅子メニューの「フルトラッキング」がオフ（オンにすると床固定が外れます）",
                 "휠체어 메뉴의 '풀 트래킹'이 꺼져 있음(켜면 바닥 고정이 풀립니다)");
            box.Add(Label(T(lang,
                "If FBT is allowed in VRChat: your body and the chair still stay on the floor, but Space Drag moves only your camera (your view) — and it won't come back down to seated eye level.",
                "VRChat で FBT を許可していると：体と車椅子は床に残りますが、Space Drag をするとカメラ（視点）だけが動き、座った目の高さへは戻りません。",
                "VRChat에서 FBT 허용을 켜 두면: 몸과 휠체어는 바닥에 그대로 있지만, Space Drag를 하면 카메라(시점)만 움직이고 앉은 눈높이로 돌아오지 않습니다."), "wc-feat__cond-warn"));
            return box;
        }

        // ---------------------------------------------------------------- 03 미세 조정
        VisualElement OffsetSection()
        {
            var sec = Section(Num(), T(lang, "FINE TUNING", "微調整", "미세 조정"), "m");
            // 미세 조정은 자동 맞춤 결과에 더하는 값 — 자동 맞춤을 끄면 프리팹 위치에 더한다(9-113 3단계 1-3, 전엔 9-112처럼 흐리게·안 쓰임). 끔일 때 금색 한 줄로 기준만 알린다
            var offNote = Label(T(lang, "Auto fit is turned off above, so these are added to the chair's position in the prefab.",
                "「自動フィット」がオフなので、この欄の値はプレハブ上の車椅子の位置に足されます。",
                "'자동 맞춤'이 꺼져 있어서 아래 값은 프리팹에 놓인 휠체어 위치에 더해집니다."), "wc-note wc-note--gold wc-note--gap");
            sec.Add(offNote);
            var grid = Rows();
            sec.Add(grid);
            Live(() => FeatureOn("autoFit") ? 1 : 0, () => Display(offNote, !FeatureOn("autoFit")));
            grid.Add(Offset("seatWidthOffset", T(lang, "Seat width", "座面の幅", "좌석 폭"),
                "Seat Width Offset — " + T(lang, "per side. + wider", "片側。+ で広く", "한쪽. +는 넓게")));
            grid.Add(Offset("seatHeightOffset", T(lang, "Seat height", "座る高さ", "앉은 높이"),
                "Seat Height Offset — " + T(lang, "added to the automatic sitting height. + raises the body, - lowers it", "自動で決まる座る高さに足す。+ で上へ、- で下へ", "자동으로 정한 앉는 높이에 더함. +는 위로, -는 아래로")));
            grid.Add(Offset("footHeightOffset", T(lang, "Footrest height", "足置きの高さ", "발판 높이"),
                "Foot Height Offset — " + T(lang, "+ up", "+ で上へ", "+는 위로")));
            grid.Add(Offset("footForwardOffset", T(lang, "Footrest forward", "足置きの前後", "발판 앞뒤"),
                "Foot Forward Offset — " + T(lang, "+ forward", "+ で前へ", "+는 앞으로")));
            return sec;
        }

        // ±0.10 m 가운데 게이지, 1 mm 단위, 두 번 누르면 0
        VisualElement Offset(string path, string label, string tip) =>
            GaugeRow(path, label, tip, -GaugeRange, GaugeRange, 0f, 0f, 0.001f, "+0.000;-0.000;0.000");

        // ---------------------------------------------------------------- 04 AFK(앉은 채 AFK 모션 — 빌드 때 굽는다, 9-56)
        string MotionName(int m) => m == (int)AfkMotion.BothArms ? T(lang, "Both arms (V)", "両腕バンザイ（V）", "V자 만세")
            : m == (int)AfkMotion.OneArm ? T(lang, "One-arm", "片腕の伸び", "한쪽 기지개")
            : m == (int)AfkMotion.Off ? T(lang, "Off", "オフ", "끔") : T(lang, "Auto", "自動", "자동");

        VisualElement AfkSection()
        {
            var sec = Section(Num(), "AFK", null);
            var grid = Rows();
            sec.Add(grid);

            // 앉은 채 AFK 모션을 02 기능에서 껐으면(afkMotion == Off) 이 칸 전체를 흐리게 + 한 줄
            var offNote = Label(T(lang, "AFK motion while seated is turned off above, so these settings aren't used.",
                "「座ったまま AFK モーション」がオフなので、この欄の設定は使われません。",
                "'앉은 채 AFK 모션'이 꺼져 있어서 아래 설정은 쓰이지 않습니다."), "wc-note wc-note--gold wc-note--gap");
            grid.Add(offNote);
            var body = Rows();
            grid.Add(body);
            Live(() => Prop("afkMotion") == (int)AfkMotion.Off ? 1 : 0, () =>
            {
                bool off = Prop("afkMotion") == (int)AfkMotion.Off;
                Display(offNote, off);
                body.SetEnabled(!off);
            });
            grid = body;

            // 모션: 자동 / 한쪽 기지개 / V자 만세(끔은 02 기능의 체크 칸) — 밑의 설명은 값에 따라 제자리 갱신
            int[] order = { (int)AfkMotion.Auto, (int)AfkMotion.OneArm, (int)AfkMotion.BothArms };
            var names = new string[order.Length];
            for (int i = 0; i < order.Length; i++) names[i] = MotionName(order[i]);
            grid.Add(Row(T(lang, "Motion", "モーション", "모션"),
                "AFK Motion — " + T(lang, "While seated and AFK: stand up, stretch, walk away and disappear; sit back down when you return. Made at build time.",
                    "座ったまま AFK になると、立ち上がって伸びをし、歩いて消えます。戻ると座り直します。ビルド時に作ります。",
                    "앉은 채 AFK가 되면 일어나 기지개를 켜고 걸어가 사라지고, 돌아오면 다시 앉습니다. 빌드 때 만듭니다."), Seg("afkMotion", order, names)));
            var motionNote = Label("", "wc-note wc-note--gap");
            grid.Add(motionNote);
            Live(() => Prop("afkMotion"), () =>
            {
                int cur = Prop("afkMotion");
                motionNote.text = cur == (int)AfkMotion.Auto ? T(lang,
                    "Auto: tries the one-arm stretch first, and switches to both arms (V) if an arm would sink into the head. Avatars with a big head or short arms usually end up with V.",
                    "自動：まず片腕の伸びを試し、腕が頭にめり込むなら両腕バンザイ（V）にします。頭が大きい・腕が短いアバターはたいてい V になります。",
                    "자동: 먼저 한쪽 기지개를 해 보고, 팔이 머리에 파묻히면 V자 만세로 바꿉니다. 머리가 크거나 팔이 짧은 아바타는 대개 V자 만세가 됩니다.")
                    : "";
                Display(motionNote, motionNote.text.Length > 0);
            });

            // 마지막 빌드에서 만든 것(WcAfkBakeRecord — 빌드의 afkmotion 패스가 쓴다). 설정이 바뀌었으면 금색 + 한 줄
            var avatar = AvatarObject();
            var rec = avatar != null ? WcAfkBakeRecord.Get(avatar.name) : null;
            if (rec != null)
            {
                string baked = MotionName(rec.motion);
                if (rec.setting == (int)AfkMotion.Auto && rec.motion == (int)AfkMotion.BothArms && rec.oneArmGap < 100f)
                    baked += T(lang, $"  (auto · one-arm {rec.oneArmGap * 100f:+0.0;-0.0} cm)", $"（自動・片腕 {rec.oneArmGap * 100f:+0.0;-0.0} cm）", $"  (자동 · 한쪽 {rec.oneArmGap * 100f:+0.0;-0.0} cm)");
                else if (rec.setting == (int)AfkMotion.Auto) baked += T(lang, "  (auto)", "（自動）", "  (자동)");
                baked += " · " + ShortTime(rec.time);
                var fact = Fact(T(lang, "Last build", "前回のビルド", "마지막 빌드"), baked, null);
                var factValue = fact.Q<Label>(className: "wc-fact__value");
                grid.Add(fact);
                var changedNote = Label(T(lang, "Changed — applied at the next Play or upload.", "変更しました。次の Play・アップロードで反映されます。", "바뀌었습니다. 다음 Play·업로드 때 반영됩니다."), "wc-note wc-note--gap");
                grid.Add(changedNote);
                Live(() => Prop("afkMotion"), () =>
                {
                    int cur = Prop("afkMotion");
                    bool changed = rec.setting != cur && cur != (int)AfkMotion.Off;
                    factValue?.EnableInClassList("wc-fact__value--gold", changed);
                    Display(changedNote, changed);
                });
            }

            // 사라지기: 디졸브 / 즉시
            grid.Add(Row(T(lang, "Vanish", "消え方", "사라지기"),
                "AFK Vanish — " + T(lang, "Applied at build. Dissolve by default.", "ビルド時に反映。既定はディゾルブ。", "빌드 때 적용. 기본은 디졸브."),
                Seg("afkVanish", new[] { (int)AfkVanish.Dissolve, (int)AfkVanish.Instant }, new[] { T(lang, "Dissolve", "ディゾルブ", "디졸브"), T(lang, "Instant", "即時", "즉시") })));
            var vanishNote = Label("", "wc-note");
            grid.Add(vanishNote);
            Live(() => Prop("afkVanish"), () =>
            {
                vanishNote.text = Prop("afkVanish") == (int)AfkVanish.Instant
                    ? T(lang, "Instant: disappears at once the moment the eyes close, and reappears at once (eyes open 0.3 s later). For avatars whose clothes show their inside while dissolving.",
                        "即時：目を閉じた瞬間に一度に消え、戻るときも一度に現れます（0.3秒後に目を開ける）。ディゾルブ中に服の内側が透けて見えるアバター向け。",
                        "즉시: 눈을 감는 순간 한 번에 사라지고, 돌아올 때도 한 번에 나타납니다(0.3초 뒤 눈 뜸). 디졸브 동안 옷 안쪽이 비쳐 보이는 아바타용.")
                    : T(lang, "Dissolve: fades out gradually while walking away. If the inside of the clothes shows through, use Instant.",
                        "ディゾルブ：歩き去りながら少しずつ消えます。服の内側が透けて見えるなら「即時」に。",
                        "디졸브: 걸어가면서 서서히 사라집니다. 옷 안쪽이 비쳐 보이면 '즉시'로.");
            });
            return sec;
        }

        // ---------------------------------------------------------------- 05 마지막 빌드 (틀은 Kit — 여기는 휠체어의 사실 칸)
        // 지금 그리는 기록(NotBuiltFact가 Space Drag 칸을 쓰려고)
        WcBuildRecord.Entry shownRec;

        // 경고: 빌드 로그의 영어 원문 → 메뉴 언어의 '사실 한 문장'(굵게) + '확인할 것 한 문장'(hint)으로, 같은 종류는 한 장(WcWarnText, 9-112).
        // 확인(접기) 기억은 종류 열쇠로 — 숫자·언어가 바뀌어도 접힌 채. 캐시된 기록은 건드리지 않게 사본으로
        readonly Dictionary<string, WcWarnText.Item> warnItems = new Dictionary<string, WcWarnText.Item>();

        protected override KitBuildEntry Record(string avatar)
        {
            var e = WcBuildRecord.Get(avatar);
            if (e == null) return shownRec = null;
            var c = JsonUtility.FromJson<WcBuildRecord.Entry>(JsonUtility.ToJson(e));
            c.built = c.fitted;
            warnItems.Clear();
            var shown = new List<string>();
            foreach (var it in WcWarnText.Friendly(c.warnings ?? new List<string>(), Mathf.Clamp(lang, 0, 2), FeatureName))
            {
                warnItems[it.text] = it;
                shown.Add(it.text);
            }
            c.warnings = shown;
            return shownRec = c;
        }

        protected override string WarnOkKey(string warning) => warnItems.TryGetValue(warning, out var it) ? it.key : warning;
        protected override string WarnHint(string warning) => warnItems.TryGetValue(warning, out var it) ? it.hint : null;

        // built = 자동 맞춤이 돌았다(fitted)
        protected override void AddBuiltFacts(VisualElement grid, KitBuildEntry entry)
        {
            var rec = (WcBuildRecord.Entry)entry;
            bool far = rec.scale < 0.75f || rec.scale > 1.35f;   // WheelchairFit.FitBase의 WARN 범위와 같음
            grid.Add(Fact(T(lang, "Chair scale", "車椅子の倍率", "휠체어 배율"),
                rec.scale.ToString("0.00") + (far ? T(lang, " — far from the reference", " — 基準から遠い", " — 기준과 멂") : ""), far ? "wc-fact__value--gold" : null));
            grid.Add(Fact(T(lang, "Body raise", "体の持ち上げ", "몸 올림"),
                Mathf.Abs(rec.raise) < 1e-4f ? "0 m" : rec.raise.ToString("+0.000;-0.000") + " m", null));
            grid.Add(SpaceDragFact(rec));
            grid.Add(LeftOutFact(rec));
            grid.Add(SyncBitsFact(rec));
        }

        // 동기화 비트(9-118) — 빌드 때 실제로 센 값. 지금 체크로 예측한 값과 다르면 금색 + '다음 빌드 N'. 옛 기록(0)은 이 칸 없음
        VisualElement SyncBitsFact(WcBuildRecord.Entry rec)
        {
            if (rec.syncBits <= 0) return new VisualElement();
            var fact = Fact(T(lang, "Synced bits", "同期ビット", "동기화 비트"), "", null);
            var value = fact.Q<Label>(className: "wc-fact__value");
            Live(PlannedBits, () =>
            {
                int plan = PlannedBits();
                bool same = plan == rec.syncBits;
                value.EnableInClassList("wc-fact__value--gold", !same);
                value.text = BitsText(rec.syncBits) + (same ? "" : T(lang, $" — next build: {plan}", $" — 次のビルド：{plan}", $" — 다음 빌드: {plan}"));
            });
            return fact;
        }

        // 뺀 기능(02 기능에서 끈 것) — 지금 체크와 다르면 금색 + '다음 빌드에 반영'(제자리 갱신). 옛 기록(leftOut 없음)은 이 칸 없음
        VisualElement LeftOutFact(WcBuildRecord.Entry rec)
        {
            if (rec.leftOut == null) return new VisualElement();
            var built = new List<string>(rec.leftOut);
            // 자동 맞춤 꺼짐은 바로 위 칸(NotBuiltFact)이 이미 말한다 — 여기선 보일 목록에서만 뺀다(비교는 built 전체로)
            var shownNames = built.FindAll(k => rec.fitted || k != "autoFit");
            string text = built.Count == 0 ? T(lang, "none — every feature included", "なし — すべての機能を入れた", "없음 — 모든 기능 넣음")
                : shownNames.Count == 0 ? T(lang, "nothing else", "ほかにはなし", "그 밖엔 없음")
                : string.Join(", ", shownNames.ConvertAll(FeatureName));
            var fact = Fact(T(lang, "Left out", "外した機能", "뺀 기능"), text, null);
            var value = fact.Q<Label>(className: "wc-fact__value");
            Live(() =>
            {
                int h = 0;
                foreach (var k in featureKeys) h = h * 2 + (FeatureOn(k) ? 1 : 0);
                return h;
            }, () =>
            {
                bool same = true;
                foreach (var k in featureKeys)
                {
                    if (Needs(k) != null && !FeatureActive(Needs(k))) continue;   // 위 기능이 빠지면 딸린 것은 기록에 안 남는다(플러그인 WcFeatures.LeftOut과 같게)
                    if (FeatureOn(k) == built.Contains(k)) { same = false; break; }
                }
                value.EnableInClassList("wc-fact__value--gold", !same);
                value.text = text + (same ? "" : T(lang, " — changed, applied at the next build", " — 変更あり、次のビルドで反映", " — 바뀜, 다음 빌드 때 반영"));
            });
            return fact;
        }

        // 자동 맞춤 꺼짐(또는 휴머노이드 아님) — 프리팹 크기 그대로 + Space Drag
        protected override VisualElement NotBuiltFact()
        {
            var box = Box("wc-facts");
            box.Add(Fact(T(lang, "Auto fit", "自動フィット", "자동 맞춤"), T(lang, "off — prefab size", "オフ — プレハブのまま", "꺼짐 — 프리팹 그대로"), null));
            if (shownRec != null) { box.Add(SpaceDragFact(shownRec)); box.Add(LeftOutFact(shownRec)); box.Add(SyncBitsFact(shownRec)); }
            return box;
        }

        VisualElement SpaceDragFact(WcBuildRecord.Entry rec) => Fact("Space Drag", rec.heightScale
                ? T(lang, "any avatar size · up to 2.55 m", "アバターの大きさに関係なく · 最大 2.55 m", "크기 무관 · 최대 2.55 m")
                : T(lang, "fixed to the build size", "ビルド時の大きさのみ", "빌드 때 크기에서만"), rec.heightScale ? null : "wc-fact__value--gold");

        // Kit 기본 영어 문구는 "Put this inside…" — 휠체어는 늘 "the wheelchair"였다(일·한은 같음)
        protected override string OutsideAvatarNote() => T(lang, "Put the wheelchair inside an avatar (under the object with the VRC Avatar Descriptor).",
            "アバターの中（VRC Avatar Descriptor のオブジェクトの下）に入れてください。",
            "아바타 안(VRC Avatar Descriptor가 있는 오브젝트 밑)에 넣어 주세요.");
    }
}
#endif
