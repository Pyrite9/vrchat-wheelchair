// Pyrite9 Wheelchair — 빌드 경고 줄(로그·콘솔의 영어 원문)을 인스펙터 '마지막 빌드'에 보일 문장으로 바꾼다(2026-11-28, own-model 9-112)
//   문체는 PhysBone Audit 4절 규칙: 존댓말, 줄표 대신 문장, 내부 용어 대신 풀어 쓴 말, "사실 한 문장"(굵게) + "확인할 것 한 문장"(밑줄 hint).
//   로그 파일과 콘솔은 영어 원문 그대로 둔다(받는 사람이 보고할 때 그대로 붙여 넣게) — 여기는 보여 주는 것만 바꾼다.
//   같은 종류는 한 장으로 묶는다(넘어지기 동작 품질 n군데, 앉은 자세 n개, 부품 못 찾음 → 영향받는 기능 목록). key = 확인(접기) 기억용,
//   숫자·언어와 무관하게 고정. 모르는 줄은 원문 + '빌드 로그 확인'.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Pyrite9.Wheelchair
{
    public static class WcWarnText
    {
        public struct Item { public string key, text, hint; }

        static string L(int lang, string en, string jp, string ko) => lang == 1 ? jp : lang == 2 ? ko : en;

        // 경고 줄인가: 'WARN …' 또는 '<패스>: WARN …'. 넘어지기 요약 줄의 '… / WARN 12줄'은 경고가 아니다
        public static bool IsWarning(string line) => Regex.IsMatch(line.Trim(), @"^(?:[A-Za-z]+: )?WARN ");

        // 넘어지기 동작 품질 경고(변형별 미끄러짐·닿음·표정 겹침) — 인스펙터는 'fallMotion' 한 줄로, 콘솔도 한 줄로 묶는다(9-120).
        //   빌드 로그에는 줄마다 그대로 남는다(개발 점검용)
        public static bool IsFallQuality(string line)
        {
            line = line.Trim();
            return Regex.IsMatch(line, @"^fall: WARN (앞|뒤) (왼|오른): ") || line.Contains("fall-over expressions overlap") || line.Contains("rising expression ends at");
        }

        static string Tag(string line)
        {
            var m = Regex.Match(line, @"^([A-Za-z]+): WARN ");
            if (m.Success) return m.Groups[1].Value;
            return line.StartsWith("WARN Bell") ? "bell" : "";
        }

        // 패스 이름 → 사용자에게 보이는 기능 이름(featureName = 인스펙터 기능 카드 이름)
        static string Area(string tag, int lang, System.Func<string, string> featureName)
        {
            switch (tag)
            {
                case "fitA": case "fitB": case "seat": return featureName("autoFit");
                case "fbt": return featureName("fbtMode");
                case "fall": return featureName("fallOver");
                case "afkmotion": return featureName("afkMotion");
                case "pose": return featureName("sitPoses");
                case "bell": return featureName("bell");
                case "spin": return L(lang, "rolling wheels", "車輪の回転", "바퀴 회전");
                case "height": case "hip": return L(lang, "sitting height in VR", "VR での座る高さ", "VR 앉은 높이");
                case "scale": return L(lang, "Space Drag height", "Space Drag の高さ", "Space Drag 높이");
                case "gesture": return L(lang, "finger gestures", "指のジェスチャー", "손가락 제스처");
                default: return L(lang, "other", "その他", "기타");
            }
        }

        static string Join(IEnumerable<string> names, int lang) => string.Join(lang == 0 ? ", " : lang == 1 ? "、" : ", ", names.Distinct());

        static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        public static List<Item> Friendly(IEnumerable<string> raw, int lang, System.Func<string, string> featureName)
        {
            var list = new List<Item>();
            var humanoid = new List<string>();
            var parts = new List<string>();
            int fallMotion = 0;
            var poseFit = new HashSet<string>();
            var once = new HashSet<string>();
            string checkLog = L(lang, "Check the build log for the cause.", "ビルドログで原因を確認してください。", "빌드 로그에서 원인을 확인해 보세요.");

            void Add(string key, string text, string hint)
            {
                if (!once.Add(key)) return;
                list.Add(new Item { key = key, text = text, hint = hint });
            }

            foreach (var r in raw)
            {
                var line = r.Trim();
                if (!IsWarning(line)) continue;
                string tag = Tag(line);
                Match m;

                if ((m = Regex.Match(line, @"(\d+) WheelchairRoot components found")).Success)
                {
                    string n = m.Groups[1].Value;
                    Add("twoRoots", L(lang, $"There are {n} wheelchairs in this avatar, so only one was used and the others were left out of the upload.",
                            $"このアバターに車椅子が {n} 個あるため、1 つだけを使い、残りはアップロードから外しました。",
                            $"아바타 안에 휠체어가 {n}개 있어서 하나만 쓰고 나머지는 업로드에서 뺐습니다."),
                        L(lang, "Check whether you added the wheelchair prefab twice.",
                            "車椅子のプレハブを二重に入れていないか確認してください。",
                            "휠체어 프리팹을 두 번 넣지 않았는지 확인해 보세요."));
                }
                else if (line.Contains("not humanoid")) humanoid.Add(Area(tag, lang, featureName));
                else if ((m = Regex.Match(line, @"chair scale ([0-9.]+) is far")).Success)
                {
                    string s = m.Groups[1].Value;
                    Add("scale", L(lang, $"To fit this avatar, the chair was scaled to {s}× its usual size.",
                            $"このアバターに合わせるため、車椅子を基準の {s} 倍の大きさにしました。",
                            $"이 아바타에 맞추느라 휠체어를 기준 크기의 {s}배로 바꿨습니다."),
                        L(lang, "Use Preview sitting to check that the seat and footrests fit the body.",
                            "「座った姿をプレビュー」で、座面と足置きが体に合っているか確認してください。",
                            "앉은 모습 미리보기로 좌석과 발판이 몸에 맞는지 확인해 보세요."));
                }
                else if ((m = Regex.Match(line, @"the hips go ([0-9.]+) m into the seat .* raised only ([0-9.]+) m")).Success)
                {
                    string x = (Num(m.Groups[1].Value) * 100f).ToString("0.#", CultureInfo.InvariantCulture);
                    string y = (Num(m.Groups[2].Value) * 100f).ToString("0.#", CultureInfo.InvariantCulture);
                    Add("seatDeep", L(lang, $"The hips sink {x} cm into the seat, but the body is only raised up to {y} cm automatically.",
                            $"お尻が座面に {x} cm めり込んでいますが、自動では {y} cm までしか上げません。",
                            $"엉덩이가 좌석에 {x} cm 파묻히는데, 자동으로는 {y} cm까지만 올립니다."),
                        L(lang, "Use Preview sitting to see whether the hips poke through the seat, and if they do, raise Seat height under Fine tuning.",
                            "「座った姿をプレビュー」でお尻が座面を突き抜けていないか確認し、突き抜けていれば微調整の「座る高さ」を上げてください。",
                            "앉은 모습 미리보기로 엉덩이가 좌석을 뚫는지 확인해 보고, 뚫으면 미세 조정의 '앉은 높이'를 올려 주세요."));
                }
                else if ((m = Regex.Match(line, @"AFK stretch arm goes ([0-9.]+) cm into the head")).Success)
                {
                    string x = m.Groups[1].Value;
                    Add("afkHead", L(lang, $"During the AFK stretch, an arm sinks {x} cm into the head.",
                            $"AFK の伸びで、腕が頭に {x} cm めり込みます。",
                            $"AFK 기지개를 켤 때 팔이 머리에 {x} cm 파묻힙니다."),
                        L(lang, "Try switching Motion to Auto or Both arms (V) in the AFK section.",
                            "AFK 欄でモーションを「自動」か「両腕バンザイ（V）」に変えてみてください。",
                            "AFK 칸에서 모션을 '자동'이나 'V자 만세'로 바꿔 보세요."));
                }
                else if (line.Contains("AFK motion could not be made"))
                    Add("afkFail", L(lang, "Something went wrong while making the AFK motion, so you'll just stay seated while AFK.",
                            "座ったまま AFK モーションを作る途中で問題が起きたため、AFK の間は座ったままにしました。",
                            "앉은 채 AFK 모션을 만들다가 문제가 생겨서, AFK 동안에는 그냥 앉아 있게 했습니다."), checkLog);
                else if (line.Contains("fall-over expressions could not be made"))
                    Add("faceFail", L(lang, "Something went wrong while making the fall-over expressions, so you'll fall over without them.",
                            "転倒時の表情を作る途中で問題が起きたため、表情なしで転びます。",
                            "넘어질 때 표정을 만들다가 문제가 생겨서, 표정 없이 넘어집니다."), checkLog);
                else if (line.Contains("no face mesh in the avatar descriptor"))
                    Add("noFace", L(lang, "No face mesh is set in the avatar descriptor, so the fall-over expressions were left out.",
                            "アバターディスクリプターに顔のメッシュが設定されていないため、転倒時の表情を入れられませんでした。",
                            "아바타 디스크립터에 얼굴 메시가 지정돼 있지 않아서, 넘어질 때 표정을 넣지 못했습니다."),
                        L(lang, "Check that the face mesh is set under Lip Sync or Eye Look in the VRC Avatar Descriptor.",
                            "VRC Avatar Descriptor の Lip Sync か Eye Look に顔のメッシュが入っているか確認してください。",
                            "VRC Avatar Descriptor의 Lip Sync나 Eye Look에 얼굴 메시가 들어 있는지 확인해 보세요."));
                else if ((m = Regex.Match(line, @"no expression shape keys found on the face mesh '([^']*)'")).Success)
                {
                    string face = m.Groups[1].Value;
                    int slash = face.LastIndexOf('/');
                    if (slash >= 0) face = face.Substring(slash + 1);
                    Add("noFaceKeys", L(lang, $"No usable expression blendshapes were found on the face mesh '{face}', so the fall-over expressions were left out.",
                            $"顔のメッシュ「{face}」に使える表情のシェイプキーが見つからなかったため、転倒時の表情を入れられませんでした。",
                            $"얼굴 메시 '{face}'에서 쓸 수 있는 표정 셰이프키를 찾지 못해서, 넘어질 때 표정을 넣지 못했습니다."),
                        L(lang, "If you don't need them, untick Fall-over expressions under Features and this warning goes away.",
                            "表情が要らなければ、機能欄の「転倒時の表情」のチェックを外すとこの警告は出なくなります。",
                            "표정이 필요 없다면 기능 칸에서 '넘어질 때 표정'을 끄면 이 경고가 나오지 않습니다."));
                }
                else if (IsFallQuality(line))
                    fallMotion++;
                else if ((m = Regex.Match(line, @"^pose: WARN sit pose '([^']*)' (could not keep the hips|puts the head)")).Success)
                    poseFit.Add(m.Groups[1].Value);
                else if (line.Contains("Gesture controller not found"))
                    Add("noGesture", L(lang, "Neither the avatar's Gesture layer nor VRChat's default hand layer was found, so your fingers may not follow gestures while seated.",
                            "アバターの Gesture レイヤーも VRChat 標準の手のレイヤーも見つからなかったため、座っている間は指がジェスチャーに従わないかもしれません。",
                            "아바타의 Gesture 레이어도 VRChat 기본 손 레이어도 찾지 못해서, 앉아 있는 동안 손가락이 제스처를 따르지 않을 수 있습니다."),
                        L(lang, "Check that the VRChat SDK is installed properly.",
                            "VRChat SDK が正しくインストールされているか確認してください。",
                            "VRChat SDK가 제대로 설치돼 있는지 확인해 보세요."));
                else if (line.Contains("no hand mask found"))
                    Add("noHandMask", L(lang, "The Gesture layers have no hands-only mask, so a gesture may override the sitting pose.",
                            "Gesture レイヤーに手だけを動かすマスクがないため、ジェスチャーが座り姿勢を上書きするかもしれません。",
                            "Gesture 레이어에 손만 움직이는 마스크가 없어서, 제스처가 앉은 자세를 덮을 수 있습니다."),
                        L(lang, "Check that the layers in the avatar's Gesture controller use a hands-only Avatar Mask.",
                            "アバターの Gesture コントローラーのレイヤーに、手だけの Avatar Mask が入っているか確認してください。",
                            "아바타 Gesture 컨트롤러의 레이어에 손 전용 Avatar Mask가 들어 있는지 확인해 보세요."));
                else if (line.Contains("is not in the built Expression Menu"))
                    Add("menuMissing", L(lang, "The wheelchair menu didn't end up in the avatar's menu.",
                            "車椅子のメニューがアバターのメニューに入りませんでした。",
                            "휠체어 메뉴가 아바타 메뉴에 들어가지 않았습니다."),
                        L(lang, "Check that the install place in the Menu section is a menu of this avatar.",
                            "メニュー欄の設置場所が、このアバターのメニューか確認してください。",
                            "메뉴 칸의 설치 위치가 이 아바타의 메뉴인지 확인해 보세요."));
                else if ((m = Regex.Match(line, @"in the built Expression Menu (\d+) times")).Success)
                {
                    string n = m.Groups[1].Value;
                    Add("menuTwice", L(lang, $"The wheelchair menu ended up in the avatar's menu {n} times.",
                            $"車椅子のメニューがアバターのメニューに {n} 回入りました。",
                            $"휠체어 메뉴가 아바타 메뉴에 {n}번 들어갔습니다."),
                        L(lang, "Check whether the install place is set in two places.",
                            "設置場所が二か所で設定されていないか確認してください。",
                            "설치 위치가 두 군데에 정해져 있지 않은지 확인해 보세요."));
                }
                else if (line.Contains("Install to"))
                    Add("menuPlace", L(lang, "The menu install place couldn't be used as set, so the wheelchair menu was put somewhere else.",
                            "メニューの設置場所を設定どおりに使えなかったため、車椅子のメニューを別の場所に入れました。",
                            "메뉴 설치 위치를 설정대로 쓸 수 없어서, 휠체어 메뉴를 다른 곳에 넣었습니다."),
                        L(lang, "Check that the install place in the Menu section is where you meant.",
                            "メニュー欄の設置場所が意図どおりか確認してください。",
                            "메뉴 칸의 설치 위치가 의도한 곳인지 확인해 보세요."));
                else if (line.Contains("but the inspector showed"))
                    Add("syncBits", L(lang, "The number of synced bits after the build differs from what the Features section showed.",
                            "ビルド後の同期ビット数が、機能欄の表示と違います。",
                            "빌드 뒤 동기화 비트 수가 기능 칸에 보이던 수와 다릅니다."),
                        L(lang, "Check the Expression Parameters of the built avatar, and the build log line starting with 'bits:'.",
                            "ビルドしたアバターの Expression Parameters と、ビルドログの「bits:」の行を確認してください。",
                            "빌드한 아바타의 Expression Parameters와 빌드 로그의 'bits:' 줄을 확인해 보세요."));
                else if (Regex.IsMatch(line, @"not found|missing|unexpected|could not be re-indexed|not build copies|unknown muscle|has no RootT|no RootT|rerun generator|no push-back curve|do not match|does not reach|no Contact Receiver|no VRC Parent Constraint"))
                    parts.Add(Area(tag, lang, featureName));
                else
                {
                    string text = Regex.Replace(line, @"^(?:[A-Za-z]+: )?WARN ", "");
                    Add("raw:" + line, text, L(lang, "Check the lines around it in the build log.", "ビルドログで前後の行を確認してください。", "빌드 로그에서 앞뒤 줄을 확인해 보세요."));
                }
            }

            // 묶음은 맨 앞(아바타에 맞추지 못한 것) · 뒤(동작 품질) 순서로
            var head = new List<Item>();
            if (humanoid.Count > 0)
                head.Add(new Item { key = "humanoid",
                    text = L(lang, $"The avatar isn't humanoid, so these were skipped: {Join(humanoid, lang)}.",
                        $"ヒューマノイドのアバターではないため、次を飛ばしました：{Join(humanoid, lang)}。",
                        $"휴머노이드 아바타가 아니라서 다음을 건너뛰었습니다: {Join(humanoid, lang)}."),
                    hint = L(lang, "Check that Animation Type is set to Humanoid in the Rig settings of the avatar's FBX.",
                        "アバター FBX の Rig 設定で Animation Type が Humanoid になっているか確認してください。",
                        "아바타 FBX의 Rig 설정에서 Animation Type이 Humanoid인지 확인해 보세요.") });
            if (parts.Count > 0)
                head.Add(new Item { key = "parts",
                    text = L(lang, $"Some parts inside the wheelchair weren't found, so these may not work properly: {Join(parts, lang)}.",
                        $"車椅子の中の部品が一部見つからなかったため、次が正しく動かないかもしれません：{Join(parts, lang)}。",
                        $"휠체어 안의 부품을 일부 찾지 못해서, 다음이 제대로 동작하지 않을 수 있습니다: {Join(parts, lang)}."),
                    hint = L(lang, "Check that you haven't edited the inside of the wheelchair prefab, and try importing the package again.",
                        "車椅子プレハブの中を直接変更していないか確認して、パッケージをインポートし直してください。",
                        "휠체어 프리팹 안을 직접 고치지 않았는지 확인하고, 패키지를 다시 임포트해 보세요.") });
            list.InsertRange(0, head);
            if (poseFit.Count > 0)
                list.Add(new Item { key = "poseFit",
                    text = L(lang, $"{poseFit.Count} of the sitting poses you can pick may sit a little off on this avatar.",
                        $"選べる座り姿勢のうち {poseFit.Count} つが、このアバターでは少しずれるかもしれません。",
                        $"고를 수 있는 앉은 자세 중 {poseFit.Count}개가 이 아바타에서는 조금 어긋날 수 있습니다."),
                    hint = L(lang, "In Play, switch poses and check that the hips and sitting height look right.",
                        "Play で姿勢を切り替えて、お尻の位置や座る高さが不自然でないか確認してください。",
                        "Play에서 자세를 바꿔 보고 엉덩이 위치나 앉은 높이가 어색하지 않은지 확인해 보세요.") });
            if (fallMotion > 0)
                list.Add(new Item { key = "fallMotion",
                    text = L(lang, $"Fitting the fall-over motion to this avatar left {fallMotion} spots that may look a little off.",
                        $"転倒の動きをこのアバターに合わせた結果、不自然に見えるかもしれない箇所が {fallMotion} か所あります。",
                        $"넘어지는 동작을 이 아바타에 맞추다 보니 어색해 보일 수 있는 곳이 {fallMotion}군데 생겼습니다."),
                    hint = L(lang, "In Play, turn on Fall Over, drift until you fall, and check whether hands or feet go through the floor or the chair, or slide.",
                        "Play で「転倒」をオンにしてドリフトで転んでみて、手足が床や車椅子を突き抜けたり滑ったりしていないか確認してください。",
                        "Play에서 '넘어지기'를 켜고 드리프트로 넘어져 보고, 손발이 바닥이나 휠체어를 뚫거나 미끄러지지 않는지 확인해 보세요.") });
            return list;
        }
    }
}
#endif
