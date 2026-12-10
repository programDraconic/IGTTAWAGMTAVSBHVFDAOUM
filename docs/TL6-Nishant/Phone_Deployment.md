# Phone browser deployment

Game address: https://devnishantpatel.github.io/vampire-shrimp-play/

Previous QR address (kept online for existing printed codes): https://married-to-a-vampire-shrimp.toughlatch2.chatgpt.site/

The QR code opens the browser build of the team's Unity game. It does not require an app installation. Use a current Safari or Chrome browser and turn the phone sideways.

## Controls

- Left stick: move.
- Right stick: drag to aim and keep shooting in that direction.
- Jump: appears only in the side-scrolling section.
- Weapon bar: tap a weapon to select it, or tap Reload.
- Menus, dialogue choices and Pause: tap the game's existing buttons.

On Android Chrome, the first tap after loading requests fullscreen and landscape orientation. Browsers that do not support orientation locking still need manual rotation.

Keyboard and mouse controls also work. For a desktop check of the phone controls, add `?touch=1` to the game address. The page uses Unity's standard loading logo and progress bar, then shows the game without an extra title, toolbar or instruction panel.

## What changed

`PhoneInput.cs` receives movement, aim and jump messages from the browser controls. The existing movement, aiming and shooting scripts read those values as well as keyboard and mouse input. Changing scenes, pausing or leaving the page clears held phone input.

`Assets/WebGLTemplates/ShrimpPhone` contains the loading page and touch controls. The build limits display resolution to reduce the amount a phone has to draw. Gzip with decompression fallback lets the files load from GitHub Pages without custom server compression headers.

The hosted repository contains the playable build and supplies its large Unity assets to the public game-name page. The team repository contains the editable Unity source. The current QR opens GitHub directly. Older printed QR codes still open the previous game-name page while it remains online.

## Make another build

1. Open the Unity project with Web Build Support installed.
2. Select the Web platform in Build Profiles.
3. Choose TL6 > Build Phone Browser Game. The output is in `Builds/Phone`.
4. Publish the entire output folder to the game-hosting repository, including its Build folder.
5. Keep the same game address so the printed QR code continues to work.

Team source: https://github.com/programDraconic/IGTTAWAGMTAVSBHVFDAOUM  
Hosted build: https://github.com/devnishantpatel/vampire-shrimp-play

Unity references: [Web browser compatibility](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-browsercompatibility.html) and [Web deployment](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-deploying.html).

## Verification

December 9, 2026: Unity 6000.5.10f1 completed the WebGL build. In Brave, the built game showed Unity's standard loading screen and the team's original main menu. The on-screen sticks moved the player and fired the pistol. At an 844 by 390 browser size, the controls cleared the weapon bar and Pause button; pausing hid the phone controls. The QR image decoded to the game address above.

This is a browser check, not a physical Android or iPhone test. A physical Android Chrome check is the next step. The game logged an unsupported optional FSR post-processing shader warning; the menu and tutorial still rendered.

After the control update, the public game-name page loaded the original menu and tutorial with no browser errors. Both sticks appeared in the tutorial and the Jump button was hidden. Android fullscreen and rotation still need a physical-device check.

December 10, 2026: Replaced the poster and presentation QR with the direct GitHub address. Both updated images decoded to that address. The previous site remains available for existing printed QR codes; gameplay and the poster design were unchanged.
