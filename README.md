<p align="center">
  <img src="docs/images/01_thumbnail.jpg" width="720" alt="Pyrite9 Wheelchair v1.2.0 — 汎用車椅子ギミック — FREE">
</p>

<h1 align="center">Wheelchair</h1>

<p align="center">
  <b>汎用車椅子ギミック</b> · Wheelchair gimmick for VRChat · VRChat 범용 휠체어 기믹<br>
  <b>FREE / 無料 / 무료</b> — Modular Avatar · Desktop / VR / FBT
</p>

<p align="center">
  <a href="https://pyrite9.booth.pm/items/9004771"><b>BOOTH</b></a> ·
  <a href="../../releases/latest"><b>Download (Releases)</b></a> ·
  <a href="https://youtu.be/v-RpeBItf4c"><b>Video (YouTube)</b></a> ·
  <a href="Assets/Pyrite9/Wheelchair/README_jp.md">日本語</a> ·
  <a href="Assets/Pyrite9/Wheelchair/README_en.md">English</a> ·
  <a href="Assets/Pyrite9/Wheelchair/README_ko.md">한국어</a>
</p>

---

> **お知らせ / Notice / 공지**  
> VRChat の設定「フルボディトラッキングの移動アニメーション」をオンにしたまま、フルボディトラッキング＋車椅子の通常モード（メニューのフルトラッキングがオフ）でジョイスティック移動すると、体と車椅子が少しずつ浮いていきます。車椅子を使うときはこの設定をオフにしてください（メインメニューの設定、「フルボディトラッキングを許可」「キャリブレーション」「背骨のモード」のすぐ下）。  
> If VRChat's setting that plays the walking animation during full-body tracking is on, moving with the joystick in full-body tracking with the wheelchair in normal mode (Full Body Tracking menu off) makes your body and the chair slowly rise. Turn this setting off while you use the wheelchair (main Settings menu, right below the full-body tracking options; Japanese UI: 「フルボディトラッキングの移動アニメーション」).  
> VRChat 설정 「FBT 트래킹시 이동 애니메이션 사용」을 켠 채 풀 바디 트래킹 + 휠체어 일반 모드(메뉴 풀 트래킹 끔)에서 조이스틱으로 이동하면 몸과 휠체어가 조금씩 떠오릅니다. 휠체어를 쓸 때는 이 설정을 꺼 주세요(메인 메뉴 설정, 풀 바디 트래킹 허용·캘리브레이션·척추 모드 바로 밑).

---

## What's new in 1.2.1 / 1.2.1 の変更 / 1.2.1 변경

- **メニューの設置場所 / Menu install place / 메뉴 설치 위치** — 「インストール先」のメニューアセット欄と MA Menu Item 欄を 1 つに（選んだほうを表示） · MA Menu Item（Submenu Source: Menu Asset）を選ぶと、そのメニューに入ります · EditorOnly の下の項目は候補外・選んだ項目がなくなったらインスペクターと「最後のビルド」に警告 / Install to: the menu asset and MA Menu Item fields are now one (shows whichever you picked) · An MA Menu Item with Submenu Source: Menu Asset now gets the menu · Items under EditorOnly are not offered; a pick that is gone warns in the inspector and Last build / ‘설치 위치’의 메뉴 에셋 칸과 MA Menu Item 칸을 하나로(고른 쪽을 보여 줌) · Submenu Source가 Menu Asset인 MA Menu Item을 고르면 그 메뉴에 들어갑니다 · EditorOnly 밑 항목은 후보에서 뺌 · 고른 항목이 없어지면 인스펙터와 ‘마지막 빌드’에 경고
- **必要なもの / Requirements / 필요한 것** — VRChat SDK 3.10.5・Modular Avatar 1.17.1・NDMF 1.13.1 以上（実際に確認した最も古い版）。古いと Console にエラー 1 行が出て車椅子は調整されません / VRChat SDK 3.10.5, Modular Avatar 1.17.1, NDMF 1.13.1 or newer (the oldest versions actually tested); with an older one the Console shows one error and the wheelchair is not fitted / VRChat SDK 3.10.5·Modular Avatar 1.17.1·NDMF 1.13.1 이상(실제로 확인한 가장 낮은 버전). 낮으면 Console에 오류 한 줄이 나오고 휠체어가 맞춰지지 않음
- 1.2.0 からは上書きインポートで更新 / Update from 1.2.0 by importing over it / 1.2.0에서는 덮어 임포트로 업데이트

## What's new in 1.2.0 / 1.2.0 の新機能 / 1.2.0 새 기능

- **座り姿勢の選択 / Sitting poses / 앉은 자세 선택** — 標準・足組み・足ぶらぶら（メニュー › 姿勢） · Default, Legs Crossed, Swing Legs (menu › Pose) · 기본·다리 꼬기·다리 흔들기(메뉴 › 자세)
- **床に固定 / Ground Lock / 바닥 고정** — VR で床に座ったまま固定（VR・VRChat の FBT 許可オフ・メニューのフルトラッキングオフのとき） · keeps you seated on the floor in VR (in VR, with FBT not allowed in VRChat and the Full Body Tracking menu off) · VR에서 바닥에 앉은 채로 고정(VR·VRChat FBT 허용 끔·메뉴 풀 트래킹 끔일 때)
- **ドリフト火花・タイヤ跡 / Drift sparks & tire marks / 드리프트 불꽃·타이어 자국** — 勢いよく回って滑ると車輪から火花、床にしばらくタイヤ跡 · spin hard and skid: sparks from the wheels, tire marks on the floor for a moment · 세게 돌며 미끄러지면 바퀴에서 불꽃, 바닥에 잠시 타이어 자국
- **転倒 / Fall Over / 넘어지기**（初期オフ / off at first / 처음엔 꺼짐） — ドリフトすると投げ出されて転び、起き上がってまた座る（表情つき） · drift and you're thrown out of the chair, then get up and sit down again (with facial expressions) · 드리프트하면 튕겨 나가 넘어지고 일어나 다시 앉음(표정 포함)
- **呼び鈴 / Call bell / 호출벨**（初期は隠れています / hidden at first / 처음엔 숨김） — 自分でもほかの人でも押すと鳴ります · rings when you or anyone else presses it · 나든 다른 사람이든 누르면 울림
- **機能ごとのオン/オフ / Per-feature on/off / 기능별 켜고 끄기** — メニューを「姿勢」「ギミック」のサブメニューに整理。インスペクターで機能ごとにチェックを外せます（外した機能はメニュー項目・同期データもビルドから外れます。同期は最大 11 ビット） · The menu now has Pose and Gimmick submenus, and every feature can be unticked in the inspector (an unticked feature leaves its menu item and synced data out of the build; up to 11 synced bits) · 메뉴를 자세·기믹 하위 메뉴로 정리하고, 인스펙터에서 기능마다 체크를 끌 수 있습니다(끈 기능은 메뉴 칸·동기화 데이터도 빌드에서 빠짐, 동기화 최대 11비트)
- **そのほか / Also / 그 밖에** — VRChat SDK 3.10.4 以上が必要 · 不具合修正 · 1.1.x からは上書きインポートで更新 / Requires VRChat SDK 3.10.4 or newer · bug fixes · update from 1.1.x by importing over it / VRChat SDK 3.10.4 이상 필요 · 버그 수정 · 1.1.x에서는 덮어 임포트로 업데이트

<details>
<summary>1.1.0 – 1.1.2 / 1.1.0〜1.1.2 / 1.1.0~1.1.2</summary>

<p align="center"><img src="docs/images/09_afk.gif" width="480" alt="AFK motion while seated — Milfy (one-arm stretch) and Kipfel (both arms)"></p>

- **1.1.2：不具合修正 / Bug fixes / 버그 수정** — Write Defaults オンのアバターで衣装トグルが戻らない不具合、Light Limit Changer 使用時に AFK のあと白い破片が残る不具合、アルファマスク衣装で AFK 中に肌が透ける不具合、AFK の消える演出の途中で服から体が透ける不具合、座ったままエモートを使うと座りポーズが消える不具合、AFK 中に車椅子をオフにすると腰・足が固まる不具合を直しました。上のお知らせを README に追記しました  
  Fixed outfit toggles not turning back on (Write Defaults ON avatars), white fragments left after AFK with Light Limit Changer, skin showing through alpha-mask outfits during AFK, the body showing through clothes in the middle of the AFK fade, the seated pose disappearing after an emote, and hips and feet sticking after turning the chair off during AFK. Added the notice above to the README.  
  Write Defaults on 아바타 옷 토글이 안 돌아오던 것, Light Limit Changer 사용 시 AFK 뒤 흰 조각이 남던 것, 알파 마스크 의상 AFK 중 살 비침, AFK 페이드 도중 옷 사이로 몸이 비치던 것, 앉은 채 이모트 뒤 앉은 자세가 사라지던 것, AFK 중 휠체어를 끄면 골반·발이 굳던 것을 고쳤습니다. 위 공지를 README에 추가했습니다
- **1.1.1：不具合修正 / Bug fix / 버그 수정** — 車椅子を入れるだけでアバターの表情が固まる（元に戻らない）不具合を直しました。1.1.0 で AFK Motion をオフにして回避していた方は、オンに戻して大丈夫です。Light Limit Changer を使っているアバターで、AFK の消える演出中に服の色が変わる不具合も直しました  
  Fixed the avatar's facial expressions getting stuck (not going back to neutral) just by adding the wheelchair in 1.1.0. If you turned AFK Motion off to work around it, you can turn it back on. Also fixed clothing colors changing during the AFK fade on avatars that use Light Limit Changer.  
  1.1.0에서 휠체어를 넣기만 해도 아바타 표정이 굳던(원래대로 안 돌아오던) 것을 고쳤습니다. 피하려고 AFK Motion을 꺼 두셨다면 다시 켜셔도 됩니다. Light Limit Changer를 쓰는 아바타에서 AFK로 사라지는 동안 옷 색이 바뀌던 것도 고쳤습니다
- **座ったまま AFK モーション** — AFK になると立ち上がって伸びをし、歩きながら消えます。戻ると現れて座り直します。ビルド時にアバターごとに自動で作成（設定不要）、表情はアバターのまぶた・リップシンクのシェイプキーを使います。フルトラッキングモードでも動きます  
  **AFK motion while seated** — when you go AFK you stand up, stretch, walk away and disappear; when you return you reappear and sit back down. Made for each avatar at build time (no setup); the face uses your avatar's eyelid and lip-sync blend shapes. Works in Full Body Tracking mode too.  
  **앉은 채 AFK 모션** — AFK가 되면 일어나 기지개를 켜고 걸어가며 사라지고, 돌아오면 다시 나타나 앉습니다. 빌드할 때 아바타마다 자동으로 만듭니다(설정 없음). 표정은 아바타의 눈꺼풀·립싱크 셰이프키를 씁니다. 풀 트래킹 모드에서도 동작합니다
- **AFK の設定（インスペクター）** — モーション：オフ・自動・片腕・両腕 / 消え方：ディゾルブ・即時  
  **AFK settings (inspector)** — Motion: Off / Auto / One-arm / Both arms · Vanish: Dissolve / Instant  
  **AFK 설정(인스펙터)** — 모션: 끔·자동·한쪽·양팔 / 사라지기: 디졸브·즉시
- **1.0.2 から / Since 1.0.2 / 1.0.2부터** — Space Drag の不具合修正（アバターの大きさに関係なく）· 新しいインスペクター（Unity 内で座った姿をプレビュー・最後のビルド・最新版のお知らせ）  
  Space Drag bug fix (works at any avatar scale) · new inspector (sitting preview in Unity, last build summary, update notice)  
  Space Drag 버그 수정(아바타 크기와 상관없이) · 새 인스펙터(Unity 안 앉은 모습 미리보기·마지막 빌드·최신 버전 알림)

</details>

Full changelog: [日本語](Assets/Pyrite9/Wheelchair/README_jp.md) · [English](Assets/Pyrite9/Wheelchair/README_en.md#changelog) · [한국어](Assets/Pyrite9/Wheelchair/README_ko.md)

---

`02 / 12` · **NEW 1.2.0**

## Sit poses.

座り姿勢を選べる — 標準・足組み・足ぶらぶら、メニューからいつでも切り替え  
Default, Legs Crossed and Swing Legs — switch any time from the menu.  
앉은 자세 선택 — 기본·다리 꼬기·다리 흔들기, 메뉴에서 언제든 전환

<p align="center"><img src="docs/images/02_poses.jpg" width="720" alt="Sit poses — Default, Legs Crossed, Swing Legs"></p>

---

`03 / 12` · **NEW 1.2.0**

## Drift & fall.

ドリフト火花・転倒 — 回ると火花とタイヤ跡。転倒をオンにすると投げ出されて、起き上がってまた座ります  
Sparks and tire marks when you spin. Turn on Fall Over to get thrown off, get up and sit back down.  
드리프트 불꽃·넘어지기 — 돌면 불꽃과 타이어 자국. 넘어지기를 켜면 튕겨 나갔다가 일어나 다시 앉습니다

<p align="center"><img src="docs/images/03_drift_fall.jpg" width="720" alt="Drift sparks and Fall Over"></p>

---

`04 / 12` · **NEW 1.2.0**

## Bell & ground.

呼び鈴・床に固定 — 呼び鈴は誰でも鳴らせます。床に固定は VR で床に座ったまま  
A call bell anyone can ring, and Ground Lock keeps you seated on the floor in VR.  
호출벨·바닥 고정 — 호출벨은 누구나 울릴 수 있고, 바닥 고정은 VR에서 바닥에 앉은 채로

<p align="center"><img src="docs/images/04_bell_ground.jpg" width="720" alt="Call bell and Ground Lock"></p>

---

`05 / 12`

## Fits any body.

どんな体型にも自動フィット — 大きさ・座面の幅・座る高さ・足置きをビルド時に調整  
Fits itself to any humanoid avatar at build time — size, seat width, sitting height and footrests.  
어떤 체형에도 자동으로 맞춤 — 크기·좌석 폭·앉는 높이·발판을 빌드할 때 조정

<p align="center"><img src="docs/images/05_fit.jpg" width="720" alt="Fits any body"></p>

---

`06 / 12`

## Rear seat.

後部座席 — ほかのプレイヤーが車椅子の後ろに立てます  
Other players can stand on the back step.  
뒷좌석 — 다른 플레이어가 휠체어 뒤 발판에 설 수 있습니다

<p align="center"><img src="docs/images/06_rear_seat.jpg" width="720" alt="Rear seat"></p>

---

`07 / 12`

## Full tracking mode.

フルトラッキングモード — 脚はトラッカーに従い、車椅子は腰に付いてきます  
Your legs follow your trackers. The chair follows your hips.  
풀 트래킹 모드 — 다리는 트래커를 따르고, 휠체어는 골반을 따라옵니다

<p align="center"><img src="docs/images/07_full_tracking.jpg" width="720" alt="Full tracking mode"></p>

---

`08 / 12`

## Menu.

メニュー — 姿勢・ギミックのサブメニュー、日本語 / English / 한국어。インスペクターで外した機能はメニューからも外れます（同期は最大 11 ビット）  
Pose and Gimmick submenus in 日本語 / English / 한국어. Features you turn off in the inspector leave the menu too (up to 11 synced bits).  
메뉴 — 자세·기믹 하위 메뉴, 日本語 / English / 한국어. 인스펙터에서 끈 기능은 메뉴에서도 빠집니다(동기화 최대 11비트)

<p align="center"><img src="docs/images/08_menu.jpg" width="720" alt="Menu"></p>

---

`09 / 12`

## Features.

| | 日本語 | English | 한국어 |
|---|---|---|---|
| 01 | 座りポーズ（指はジェスチャーに追従） | Sitting pose for desktop and VR (fingers follow gestures) | 데스크톱·VR 앉기 자세(손가락은 제스처를 따라감) |
| 02 | VR の高さ調整（Space Drag などで体と車椅子が一緒に上下・アバターの大きさに関係なく） | VR height: a playspace mover (e.g. Space Drag) moves body and chair together, at any avatar scale | VR 높이: Space Drag 등으로 몸과 휠체어가 함께 위아래로(아바타 크기와 상관없이) |
| 03 | フルボディトラッキング（腰はトラッカー、座った脚は腰に追従） | Full-body tracking: hips follow the tracker, seated legs follow the hips | 풀바디 트래킹: 골반은 트래커, 앉은 다리는 골반을 따라감 |
| 04 | 移動に合わせて後輪・キャスターが回転 | Rear wheels and casters spin as you move | 이동에 맞춰 뒷바퀴·캐스터가 회전 |
| 05 | 座り姿勢の選択（標準・足組み・足ぶらぶら）【1.2.0】 | Sitting poses: Default, Legs Crossed, Swing Legs [1.2.0] | 앉은 자세 선택(기본·다리 꼬기·다리 흔들기)【1.2.0】 |
| 06 | 床に固定（VR）【1.2.0】 | Ground Lock (VR) [1.2.0] | 바닥 고정(VR)【1.2.0】 |
| 07 | ドリフト火花・タイヤ跡【1.2.0】 | Drift sparks & tire marks [1.2.0] | 드리프트 불꽃·타이어 자국【1.2.0】 |
| 08 | 転倒（初期オフ・表情つき）【1.2.0】 | Fall Over (off at first, with facial expressions) [1.2.0] | 넘어지기(처음엔 꺼짐·표정 포함)【1.2.0】 |
| 09 | 呼び鈴（初期は隠れています）【1.2.0】 | Call bell (hidden at first) [1.2.0] | 호출벨(처음엔 숨김)【1.2.0】 |
| 10 | フルトラッキングモード（背中・すねが当たると車椅子が下がる） | Full Body Tracking mode: the chair moves back when your back or shins push it | 풀 트래킹 모드: 등·정강이가 닿으면 휠체어가 뒤로 물러남 |
| 11 | 後部座席 | Rear Seat for other players | 뒷좌석 |
| 12 | 座ったまま AFK モーション（立ち上がって伸び・歩いて消える、戻ると座り直す — ビルド時にアバターごとに作成、オフ・自動・片腕・両腕 / ディゾルブ・即時） | AFK motion while seated: stand up, stretch, walk away and disappear; sit back down when you return (made for each avatar at build time; Off / Auto / One-arm / Both arms, Dissolve / Instant) | 앉은 채 AFK 모션: 일어나 기지개 켜고 걸어가 사라짐, 돌아오면 다시 앉음(빌드 때 아바타마다 만듦, 끔·자동·한쪽·양팔 / 디졸브·즉시) |
| 13 | インスペクター（機能ごとのチェック・メニューの設置場所・同期ビット数・座った姿のプレビュー・最後のビルド・新バージョンのお知らせ） | Inspector: a tick for every feature, menu install place, synced bit count, sitting preview, last build summary, update notice | 인스펙터: 기능마다 체크 칸·메뉴 설치 위치·동기화 비트 수·앉은 모습 미리보기·마지막 빌드·새 버전 알림 |

<p align="center"><img src="docs/images/09_features.jpg" width="720" alt="Features"></p>

---

`10 – 12 / 12`

## Gallery.

<p align="center">
  <img src="docs/images/10_gallery.jpg" width="32%" alt="Legs crossed — Kaguya and Salt">
  <img src="docs/images/11_gallery.jpg" width="32%" alt="Swing legs — Milfy and Lapwing">
  <img src="docs/images/12_gallery.jpg" width="32%" alt="Any avatar — Kaguya, Kipfel, Lapwing, Salt, Milfy">
</p>

---

## Install. / 導入 / 설치

1. VCC / ALCOM で **Modular Avatar** と **lilToon** を追加 · Add Modular Avatar and lilToon · Modular Avatar와 lilToon 추가
2. `Pyrite9_Wheelchair_v*.unitypackage` をインポート · Import the unitypackage · unitypackage 임포트
   (or copy `Assets/Pyrite9/Wheelchair/` from this repository with the `.meta` files)
3. `Assets/Pyrite9/Wheelchair/Wheelchair.prefab` をアバターへドラッグ · Drag the prefab onto your avatar · 프리팹을 아바타 위로 드래그
4. Build & Test → Build & Publish

1.1.x からの更新は上書きインポートだけ · To update from 1.1.x, just import over it · 1.1.x에서 업데이트는 덮어 임포트만 하면 됩니다

## Requirements. / 動作環境 / 필요한 것

PC only · Unity 2022.3 · VRChat SDK Avatars 3.10.5 or newer · Modular Avatar 1.17.1 or newer (NDMF 1.13.1 or newer) · lilToon 2.3.4 or newer · humanoid avatar  
Tested: Unity 2022.3.22f1 / VRChat SDK 3.10.5 / Modular Avatar 1.17.1, 1.18.7 / NDMF 1.13.1, 1.14.8 / lilToon 2.3.4, 2.4.1  
The inspector checks GitHub (`api.github.com`) for the latest version once a day; nothing is sent. · インスペクターは 1 日 1 回 GitHub で最新版を確認します（送信する情報はありません）· 인스펙터는 하루 한 번 GitHub에서 최신 버전을 확인합니다(보내는 정보 없음)

## License. / 利用規約 / 라이선스

Free — not an open-source license. See [LICENSE.txt](LICENSE.txt) (English / 日本語 / 한국어).  
Avatars using it (public or private) and monetized videos / streams are fine. Viewing and forking on GitHub are fine; redistributing the files elsewhere is not.  
無料。アバターへの使用・収益化を含む動画/配信 OK。GitHub での閲覧・フォーク可、それ以外での再配布は不可。  
무료. 아바타 사용·수익 창출 포함 영상/방송 OK. GitHub에서 보기·포크 가능, 그 밖의 재배포는 불가.

<sub>使用アバター（画像）: Lapwing ©久 / ミルフィ ©有坂みと / キプフェル ©もち山金魚 / ソルト ©komado / 輝夜 ©Paryi</sub>

<p align="center"><sub>© Pyrite9</sub></p>
