# Pyrite9 Wheelchair

Version 1.2.1 (2026-12-06)

A wheelchair gimmick for VRChat avatars. Drop the prefab under any humanoid avatar — it fits itself to the avatar when you build.

日本語: `README_jp.md` / 한국어: `README_ko.md` / License: `LICENSE.txt`

## Requirements

| Package | Minimum | Tested |
|---|---|---|
| Unity | 2022.3 | 2022.3.22f1 |
| VRChat SDK – Avatars | 3.10.5 | 3.10.5 |
| Modular Avatar | 1.17.1 | 1.17.1 · 1.18.7 |
| NDMF (Non-Destructive Modular Framework) | 1.13.1 | 1.13.1 · 1.14.8 |
| lilToon | 2.3.4 | 2.3.4 · 2.4.1 |

The minimum is the oldest version actually tested. Older versions and preview versions (alpha / beta) are not tested.

**PC only.** NDMF is installed together with Modular Avatar.

If any of these is missing or too old, the Console shows one red error, `[Pyrite9 Wheelchair] The wheelchair build tools are turned off …`, and the wheelchair is not fitted to your avatar (the rest of your project keeps working). Add or update the package in VCC / ALCOM.

## Installation

1. **Add the required packages.** In VCC / ALCOM, open your avatar project with "Manage Project" and add **Modular Avatar** and **lilToon**.
   NDMF is installed automatically together with Modular Avatar. Use the stable (non-preview) versions.
2. **Import this package.** Double-click the `.unitypackage` file (or in Unity: `Assets > Import Package > Custom Package…`),
   leave everything checked and press **Import**. The files go to `Assets/Pyrite9/Wheelchair/`.
3. **Do not move or rename the `Assets/Pyrite9/Wheelchair/` folder.** If you import the next version over a moved folder, the new files land in the original place as a separate copy and the whole project can stop compiling.

## How to use

1. In the Project window, open `Assets/Pyrite9/Wheelchair/` and drag **`Wheelchair.prefab`** onto your avatar
   (the object with the VRC Avatar Descriptor) in the Hierarchy. It becomes a child of the avatar.
   - Any place inside the avatar is fine. **If it ends up outside the avatar (e.g. at the scene root), nothing happens.**
   - Do not unpack the prefab or rename the objects inside it. Use only one wheelchair per avatar.
2. (Optional) In the inspector of the **Wheelchair Root** component, untick features you don't need or change settings (see "Inspector" below).
3. Open `VRChat SDK > Show Control Panel > Builder`. Try **Build & Test** first, then **Build & Publish**.
4. Check the Console. Yellow messages that start with **`[Pyrite9 Wheelchair]`** are warnings — see "Troubleshooting". The inspector's **Last build** box shows the same warnings explained in your menu language. Details of the last build are written to `Logs/Pyrite9_Wheelchair_build.txt` in your project folder.
   No message means the wheelchair was fitted normally.

At build time the wheelchair measures your avatar in its sitting pose and adjusts:
size and position, seat width, sitting height (if the hips would go through the seat, the body is raised), footrests,
full-body-tracking sensors and wheel spin speed. The fall-over and AFK motions are also made for your avatar then (builds take a few seconds longer).
Nothing in your scene is changed — only the build copy.

## Expression Menu

A single submenu **Wheelchair** is added (you can choose where in the inspector's **Menu** box — by default, the top of the Expression Menu).

| Menu | Item | Default | Synced |
|---|---|---|---|
| Wheelchair | On/Off | off | 1 bit |
| Wheelchair | Full Body Tracking | off | 1 bit |
| Wheelchair | Ground Lock | off | 1 bit |
| Wheelchair ▸ Pose | Default / Legs Crossed / Swing Legs | Default | 2 bits |
| Wheelchair ▸ Gimmick | Bell | off (hidden) | 1 bit |
| Wheelchair ▸ Gimmick | Rear Seat | on | 1 bit |
| Wheelchair ▸ Gimmick | Drift Sparks | on | 1 bit |
| Wheelchair ▸ Gimmick | Fall Over | off | 3 bits |

Synced parameter cost: **up to 11 bits** (1.1.2 used 3). Features you untick under **Features** in the inspector leave out their menu item and their bits (all unticked = 1 bit for On/Off). The head of the Features box shows how many bits your current ticks will use, and **Last build** shows the actual number. Parameters are named `Wheelchair/…`; some internal ones are renamed automatically by Modular Avatar.

## Features

Always included:

- You sit down on desktop and in VR alike — your fingers still follow your gestures
- VR (headset + controllers): if you raise yourself with a playspace mover (e.g. OVR Advanced Settings "Space Drag"), your whole seated body and the chair rise together — up to about 2.5 m above the normal seated height.
  It also follows down (up to 1 m) when your real head goes lower than the seated height; the chair then sinks into the floor, so raise yourself back with the playspace mover.
  Works at any VRChat avatar scale (changing your height in the Quick Menu)
- VR with VRChat full-body tracking on, Full Body Tracking menu off: your hips follow your hip tracker and the seated legs and feet follow your hips (up to about 2.5 m up, 1 m down); the chair follows your hips, so a playspace mover raises everything together. The seated height is where your real hip tracker is, so standing up in real life lifts you and the chair
- Wheels and casters spin with your movement
- While you're seated, your avatar's own AFK and emote animations don't interrupt (back to normal when the wheelchair is off)

Can be turned off (inspector **Features** — unticked features leave their menu item, models and synced data out of the build):

- **Auto fit**: sits the avatar down at build time and sizes the chair, seat and footrests to fit. Off: the chair keeps the size and position it has in the prefab, plus Fine tuning only (following the hips and the height still work)
- **Full Body Tracking mode** (menu switch, off at first): your legs follow your trackers and the chair follows your hips, rolling back a little if your back or shins bump into it
- **Ground Lock** (menu switch, off at first): keeps you seated on the floor in VR. See "Ground Lock" below
- **Sitting poses** (menu ▸ Pose): Default · Legs Crossed · Swing Legs. Off: you always sit in the default pose
- **Rear seat** (menu ▸ Gimmick, on at first): a step at the back of the chair where a friend can hop on and ride along. Off: the step is folded away and neither the spot nor its switch is added
- **Drift sparks & tire marks** (menu ▸ Gimmick, on at first): spin hard and skid, and sparks fly from the wheels while tire marks stay on the floor for a moment
  - **Fall over** (menu ▸ Gimmick, off at first): with its switch on, drifting for about a second throws you out of the chair (front/back × left/right); a few seconds later you get up, set the chair upright and sit down again. The motion is made for your avatar at build time. Left out together with Drift sparks
    - **Fall-over expressions**: surprised and in pain when you fall, straining and then relieved as you get up. Any face your avatar has no blendshape for is skipped
- **Call bell** (menu ▸ Gimmick ▸ Bell, hidden at first): a little bell on the side of the chair. Bring it out from the menu; it rings when you — or someone else — presses it
- **AFK motion while seated**: when you go AFK in the chair, you stand up, stretch (one-arm stretch or both arms up, chosen to fit the avatar), walk away and disappear; when you return you reappear and sit back down. It is made at build time from your avatar's body, and the face (closing eyes, yawn, smile) uses the eyelid and lip-sync blend shapes of the VRC Avatar Descriptor plus common blend shape names. Off: you just stay seated while AFK. With the wheelchair off, your avatar's own AFK plays as usual

## Ground Lock

With **Ground Lock** on, your body and the chair stay seated on the floor while your head and hands keep tracking. To work as intended, all three need to be true:

- In VRChat's settings, full-body tracking (FBT) is **not allowed** — just your headset and controllers
- You're in VR (on desktop you just sit as usual)
- The wheelchair's **Full Body Tracking** switch is **off** (turning it on lets go of the floor)

Then, even if you lift yourself with Space Drag or stand up in real life, your view drops back to seated eye level about every half second.
**If FBT is allowed in VRChat**, your body and the chair still stay on the floor, but Space Drag moves only your camera (your view) and it won't come back down to seated eye level (this is VRChat's own behavior and an avatar can't prevent it). The Ground Lock card in the inspector says the same.

## Inspector (Wheelchair Root component on the prefab root)

Its text follows **Menu language**.

| Box | What's in it |
|---|---|
| Basics | **Menu language**: English / 日本語 / 한국어 (the Expression Menu labels switch over when you build) |
| Features | The ticks for "Can be turned off" above. The head shows how many are on and the synced bit count. Takes effect from the next Play or upload |
| Menu | Where the 'Wheelchair' submenu goes — one **Install to** row: a menu inside this avatar's Expression Menu, or an MA Menu Item submenu you pick in the menu tree below (Submenu Source: Children; an item with Submenu Source: Menu Asset uses its menu). Picking an MA Menu Item shows it in the row; clear it to go back. Empty: the top of the Expression Menu. Shows the avatar's menu tree with slot counts (n/8) and warns before the build if a menu is full |
| Fine tuning | Meters. **Seat width** (per side, + wider) · **Seat height** (added to the automatic sitting height, + raises the body) · **Footrest height** (+ up) · **Footrest forward** (+ forward) |
| AFK | **Motion**: Off / **Auto** (default) / One-arm / Both arms (V) — Auto tries the one-arm stretch and switches to both arms if an arm would go through the head. **Vanish**: **Dissolve** (default, gradual) / Instant (disappears at once the moment the eyes close and reappears at once — for avatars whose clothes show their inside while dissolving) |
| Preview sitting | Builds a copy of the avatar with the current settings and seats it in place (takes a few seconds). Scene view only, never saved to the scene; turning it off puts everything back. Press **Refresh** after changing values |
| Last build | The chair scale, body raise, synced bits, left-out features and warnings (explained, with what to do) from the last Play or upload, with buttons for the build log and the README |
| Version | Once a day it asks GitHub for the latest version and tells you when a newer one is out (see Notes) |

## Troubleshooting

Look at the inspector's **Last build** box first — each warning is explained there in your menu language, with what to do.

| Console message (`[Pyrite9 Wheelchair] …`) or symptom | What to do |
|---|---|
| `The wheelchair build tools are turned off because these packages are missing or too old` (red error) | Add or update the packages listed in the message in VCC / ALCOM (see "Requirements"). |
| `the avatar is not humanoid` | Only humanoid avatars are supported (Rig: Humanoid). |
| `sitting animation not found`, `wheelchair bone WC_Side_L not found`, `wheelchair model object not found`, `WC_HipRef/Seat not found`, `wheel spin state not found` | Parts of the prefab are missing or renamed. Delete the wheelchair from the avatar and drag `Wheelchair.prefab` in again. If that does not help, import the package again. |
| `the hips go … m into the seat — raised only …` | The automatic raise hit its limit (10 cm). Raise the body more with Fine tuning **Seat height**. |
| `chair scale … is far from the reference` | Your avatar is much smaller or larger than usual. Check it with Preview sitting or Build & Test and use Fine tuning if needed. |
| `full-body sensor …`, `knee or foot bone …`, `contact sender or its bone …` not found | Full Body Tracking push-back may not work. Check the avatar's humanoid bone mapping (chest, legs, feet). |
| `WC_FBTOffset not found under Seat` | Full Body Tracking push-back keeps a fixed distance. The prefab was probably unpacked or edited — delete the `Wheelchair` object and drag the prefab in again. |
| `… bone or 'Wheelchair Sit Height …' blend tree not found`, `unexpected 'Wheelchair Sit Height …' blend tree`, `sitting animation has no RootT.y curve` | VR height follow (by the head, or by the hips with full-body tracking) is skipped; everything else works. Import the package again. |
| `FX controller not found — height follow may break when the avatar is resized` | VR height following may stop working when the avatar is resized. Assign an FX layer controller to the avatar (an empty one is fine). |
| `AFK motion could not be made — …` | You just stay seated while AFK (everything else works). Check the reason in parentheses and that the avatar's FBX (Rig: Humanoid) is in the project. |
| `the AFK stretch arm goes … into the head` | The stretching arm sinks into the head. Pick another AFK **Motion** in the inspector (e.g. Both arms). |
| `fall: WARN fitting the fall-over motion to this avatar left N spots that may look a little off` | Small leftovers from fitting the fall-over motion to your avatar (a hand or foot sliding a little, or brushing the chair). Usually fine as is. In Play, turn on Fall Over and drift until you fall; if it bothers you, untick Fall over under Features. Each spot is listed in the build log. |
| `sit pose '…' could not keep the hips …`, `sit pose '…' puts the head …` | Some of the poses you can pick may sit a little off on this avatar. Switch poses in Play and check. |
| `no face mesh in the avatar descriptor`, `no expression shape keys found on the face mesh …` | Only the fall-over expressions are left out. If you don't need them, untick Fall-over expressions under Features and the warning goes away. |
| `the wheelchair root has no VRC Parent Constraint` | The chair may follow your body while AFK. Drag the prefab in again. |
| `Gesture controller not found` | Fingers may stop following gestures while seated. Set a Gesture layer on the avatar descriptor (or leave it as default). |
| `no hand mask found for the gesture layers` | A Gesture layer of your avatar may override the sitting pose while seated (e.g. when crouching). Give the layers of the avatar's Gesture controller a hands-only Avatar Mask. |
| `… WheelchairRoot components found` | There is more than one wheelchair in the avatar, so only one was used and the others were left out of the upload. Remove the extra ones. |
| `… is not in the built Expression Menu`, `… in the built Expression Menu N times`, `Install to …` | The wheelchair menu didn't end up where you set it, or ended up twice. Check that the install place in the inspector's **Menu** box is a menu of this avatar and isn't set in two places. |
| `… but the inspector showed …` | The synced bit count after the build differs from what the Features box showed. Check the built avatar's Expression Parameters and the build log line starting with `bits:`. |
| The Wheelchair menu does not appear | The prefab is not inside the avatar. Move it under the avatar object. If you changed the menu install place, look inside that menu. |
| The sitting pose is broken or overridden | Another gimmick is using the Action layer at the same time. Turn it off while seated. |
| Feet are off the footrests / the seat is too narrow | Adjust Fine tuning **Footrest height** / **Footrest forward** / **Seat width**. |
| The hips still go through the seat, or the body floats above it | Adjust Fine tuning **Seat height** (+ up / - down) by 0.01 m at a time and check with Preview sitting or Build & Test. The footrests follow automatically. |
| With Ground Lock on, Space Drag raises your view and it doesn't come back | FBT is allowed in VRChat, or the wheelchair's Full Body Tracking switch is on (see "Ground Lock"). |
| With full-body tracking, the body and the chair slowly rise while moving with the joystick | Turn off VRChat's setting that plays the walking animation during full-body tracking (see **Notes — Known limitation**). |
| Synced parameters go over 256 bits and the upload is blocked | Untick features you don't use under Features in the inspector (the wheelchair's share drops from up to 11 bits). |

## Updating / removing

- **Update:** import the new package over the old one (leave everything checked and press Import). From 1.1.x to 1.2.0 too, just import over it. The wheelchair in your avatar and its settings stay as they are, and the new features come in turned on (untick any you don't need under Features).
- **Going back to an older version:** don't import over it — delete the `Assets/Pyrite9/Wheelchair/` folder first, then import the old package (files added in 1.2.0 would stay behind and cause compile errors).
- **Remove from an avatar:** delete the `Wheelchair` object from the avatar.
- **Remove from the project:** delete the `Assets/Pyrite9/Wheelchair/` folder (remove it from your avatars first).

## Changelog

- **1.2.1** (2026-12-06): Better handling of MA Menu Item submenus as the menu install place — an item with Submenu Source: Menu Asset now puts the wheelchair menu in that menu (before, the root), items under an EditorOnly object are no longer offered, and an item that was picked and then deleted (or left out as EditorOnly) now shows a warning in Last build instead of quietly using the root. Install to is now a single row (picking an MA Menu Item in the tree shows it there). Your current setting is kept. Requirements are now a table, with each minimum set to the oldest version actually tested (VRChat SDK 3.10.5, Modular Avatar 1.17.1, NDMF 1.13.1, lilToon 2.3.4). The package check now uses the same minimums (VRChat SDK 3.10.5, Modular Avatar 1.17.1, NDMF 1.13.1): with an older version, the Console shows one error and the wheelchair is not fitted to your avatar.
- **1.2.0** (2026-11-28): New — sitting poses (Default, Legs Crossed, Swing Legs), Ground Lock, drift sparks & tire marks, Fall Over (drift and you're thrown out of the chair, then get up and sit down again, with facial expressions) and a call bell on the side of the chair. The menu now has Pose and Gimmick submenus. The inspector gained feature ticks (an unticked feature leaves its menu item, models and synced data out of the build), a menu install place (a menu or an MA Menu Item) and the synced bit count. Synced parameters: up to 11 bits (1.1.2 used 3). A missing or outdated required package no longer stops the whole project from compiling — you get one Console error instead (VRChat SDK 3.10.4 or newer is now required). Fixed VR height follow, hip follow and the full-body sensors turning off together with Auto Fit. Fixed Parameter Drivers and sounds in the avatar's Gesture layers running twice while seated. With two wheelchairs in one avatar, only one is used now (before, both were merged). If part of the build fails, the rest is still fitted and the failure shows in Last build. Fixed a half-made AFK motion leaving you standing for the whole AFK when making it failed. The AFK motion is now made for avatars without finger, neck or chest bones too.
- **1.1.2** (2026-11-02): Added a known limitation to Notes: with VRChat's full-body tracking walking-animation setting on, the body slowly rises while moving with the joystick in normal mode — turn that setting off while using the wheelchair. Fixed outfit toggles whose "on" side is an empty clip (common on Write Defaults ON avatars) not turning back on once turned off. Fixed white fragments staying visible after the AFK fade on avatars that use Light Limit Changer. Fixed skin showing through clothes during AFK on outfits that hide the body with an alpha mask (others saw it too), and the dissolve now keeps that mask. Fixed the body showing through the clothes in the middle of the AFK fade out and back in (since 1.1.0). Fixed the seated pose disappearing after using an emote while seated. Fixed the hips and feet staying stuck after turning the wheelchair off during AFK or right after coming back.
- **1.1.1** (2026-10-22): Fixed the avatar's facial expressions getting stuck (not going back to neutral) just by adding the wheelchair — the AFK motion layers now do nothing until you go AFK. If you turned AFK Motion off to work around it, you can turn it back on. Also fixed clothing colors changing during the AFK fade on avatars that use Light Limit Changer.
- **1.1.0** (2026-10-20): AFK motion while seated — stand up, stretch, walk away and disappear; sit back down when you return (made for each avatar at build time; inspector: Off / Auto / One-arm / Both arms, vanish Dissolve / Instant). Works in Full Body Tracking mode too.
- **1.0.2** (2026-10-19): VR height following (Space Drag) now works at any VRChat avatar scale (before, scaling the avatar up straightened the legs). AFK while seated keeps you seated and sits you back down when you return. Fixed your avatar's own AFK and emotes being covered while the wheelchair is off. New inspector (sitting preview, last build, update notice).
- **1.0.1** (2026-10-18): Full Body Tracking push-back now scales with VRChat avatar scaling (changing your height in the Quick Menu). Before, a smaller avatar pushed the chair the same distance and it moved too far.
- **1.0.0** (2026-10-17): First release.

## Notes

- **Known limitation — the body slowly rises while moving (full-body tracking):** if VRChat's setting that plays the walking animation during full-body tracking is **on**, and you use full-body tracking with the menu **Full Body Tracking off** (normal mode), your body and the wheelchair slowly rise while you move with the joystick. While you move, VRChat moves your hips with the walking animation, and the height follow then measures that raised height. **Turn this VRChat setting off while you use the wheelchair.** It is in the main Settings menu, right below the full-body tracking options (allow full-body tracking, calibration, spine mode). Japanese UI: 「フルボディトラッキングの移動アニメーション」, Korean UI: 「FBT 트래킹시 이동 애니메이션 사용」.
- **Known limitation — Ground Lock with FBT allowed:** if FBT is allowed in VRChat, a view raised with Space Drag during Ground Lock does not come back down (see "Ground Lock").
- Humanoid avatars only. Very unusual proportions may need Fine tuning.
- Uses the **Action** layer for the sitting pose, falling over and AFK. Other gimmicks that also use the Action layer may conflict.
- While seated, your avatar's Gesture layers are copied into the Action layer (without behaviours such as Parameter Drivers and sounds) so the fingers keep following your gestures. Like in the Gesture layer, they only move the hands.
- If GoGo Loco is installed, `Go/Action` is set while seated.
- The fall-over and AFK motions are made for your avatar at build time (builds take a few seconds longer). Dissolve works on lilToon materials; other shaders disappear at once partway through. If no face blend shapes are found, only the body moves.
- When you open the wheelchair inspector in the Unity Editor, it asks GitHub (`api.github.com`) for this package's latest version once a day. Nothing is sent; click the version text to check again right away.
- Performance (all features on; adds to your avatar's own counts): 2 Skinned Meshes (chair, bell), 13,204 triangles, 4 materials (2 lilToon, 2 particle), 4 Particle Systems (140 max particles), 2 Trail Renderers, 1 Audio Source, 0 PhysBones, 12 Contacts (6 are added at build time to measure head and hip height in VR), 1 Station, 13 menu icons (256×256). Animator layers: up to 6 Action layers plus copies of the avatar's Gesture layers, up to 17 FX layers (including 1 Modular Avatar object toggle; fewer with features unticked), and copies of materials used only while disappearing during AFK (made at build time). Unticking Drift sparks removes the particles and trails; unticking Call bell removes the bell mesh and the Audio Source.

## License (summary — the full text is in `LICENSE.txt`)

- Free. You may use and modify it, and upload avatars that use it (public or private).
- You may use those avatars in videos, streams and screenshots, including monetized ones.
- You may install it on someone else's avatar (e.g. commissions) only if that person downloaded this package themselves.
- You may not redistribute, share or sell the files.
- Credit is not required, but appreciated.
- The package is also on GitHub: https://github.com/Pyrite9/vrchat-wheelchair (viewing and forking there are fine).

© Pyrite9
