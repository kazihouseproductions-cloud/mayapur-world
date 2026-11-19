# Player, world and camera stages

The existing primitive-only Unity prototype remains the basis. Work in the requested `interaction-prototype` branch and preserve its uncommitted project files.

- Rename the prototype avatar, label, material and controller from Sheela to Player. Preserve Unity metadata GUIDs and all scene references.
- Draw the floating joystick as a circular ring and circular thumb. Keep drag-anywhere movement and direct object taps.
- Expand the 34 x 28 ground to 120 x 108, retaining the playable houses, farm, residents and stove positions. Add simple roads, river, bridges, town blocks, trees and palace/boat/pond silhouettes. New landmarks are blockouts, not additional minigames or furnished houses.
- Close: retain the saved orthographic size 7.3, rotation and follow offset exactly.
- Map: orthographic, pitched roughly 30 degrees and facing the fronts of the houses. Frame the complete enlarged map. Reference: Official Mayapur Bible, Town Center slide `g21d4a7643c4_0_19`; this is a camera/layout interpretation, not a literal reconstruction.
- Clouds: the camera rises above a layer of primitive clouds and shows Continue and Settings only. Continue returns to the player without losing inventory or world state. Settings provides functional camera-motion and place-label toggles. No Restart menu item.
- Scroll/pinch or compact +/- controls move through the three stages. Touch pinch must not become a tap or leave a joystick moving after release. Keep two-finger movement-plus-interaction available when no pinch gesture is made.
- Camera motion uses unscaled time; gameplay input is blocked during transitions and the cloud menu. Pause world timers while in the cloud menu, then restore them. Respect device safe areas and both narrow and wide windows.

Implementation choice: keep three explicit presets in CameraFollow instead of adding Cinemachine or a general camera framework. Keep input in SimpleTouchControls and put menu layout/drawing in one small helper. All scene geometry remains editable native objects. These defaults follow the user's request for code a developer can read easily.

Verification: real Unity Play Mode, simulated mouse/keyboard/touch, three-stage screenshots, state retention, camera framing at multiple aspect ratios, gesture cancellation, and the existing farming/cooking/stair regression playthrough. Physical-device feel remains unverified.
