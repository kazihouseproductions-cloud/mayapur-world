# Camera orbit and cloud reveal

Use executing-plans with a focused final review. Work in the existing interaction-prototype checkout; validate in the temporary Unity copy first. Preserve scene/gameplay edits and all GUIDs. No commit or push.

Reference observed: https://www.youtube.com/watch?v=VTmTrZn2gJg, opening 0–10 seconds. Soft overlapping white clouds surround the title, then part from a small central opening to expose an enlarging town map. Foreground cloud edges clear toward the outside. Use simple procedural puffs rather than imported art. Reverse this motion when entering the cloud menu.

Diagnosis: current camera position lerps along a straight line while its orientation slerps independently, so its optical axis swings away from the intended focus mid-transition. Endpoint tests cannot detect this.

- [x] Reproduce the sideways sweep by recording Player's viewport position throughout the transition, not just its endpoints.
- [x] Derive camera position from an interpolated focus point, rotation and distance. Preserve the exact close preset; retain the mild perspective map; use proportional zoom speed.
- [x] Replace the large world-space cloud spheres with a small CloudCurtain drawing helper and soft procedural puffs that close/open around the centre. Keep Continue/Settings and pause semantics.
- [x] Check intermediate framing, return direction, narrow aspect ratios, cloud coverage/state, existing camera input and gameplay. Inspect the actual animated preview.
- [x] Review and deliver the tested files; update the short developer guide and open the scene for the user.

Review focus: late frame projection jumps, moving/interrupted focus, clearing clouds completely after Continue, paused-time transitions, GUI draw order and scene wiring.

## Verification

- Baseline reproduction: 43 of 56 sampled transition frames left the expected player framing corridor. The final implementation passes six full movement traces (out/in at the initial position, portrait aspect, and away from the initial position), plus cloud lifecycle checks: 118 assertions. Tests permit a modest vertical arc while the pitch changes; they do not require a mathematically straight screen-space path.
- Existing camera suite: 84 checks passed. Gesture edge suite: 3/3 passed. Gameplay suite: 265 checks passed across collection, farming, stove load/cook/take, six residents, stairs, doors and reset.
- Recorded 105 actual Game-view frames in the live editor. Reviewed the close/map framing, intermediate cloud opening, opaque menu coverage, and return to the original close view. Recording: `Logs/CameraOrbit/camera-preview.mp4`.
- Removed the temporary recorder from Assets, recompiled, then used the live minus buttons to enter Map and Clouds and clicked Continue. The opening cleared completely and the original close shot returned. Left the actual project running in Play mode at stage 1.
- Delivered CameraFollow, CloudCurtain, metadata and scene SHA-256 hashes match the tested temporary project. Evidence and test-only helpers are archived under `Logs/CameraOrbit`; the runtime folder contains eight scripts.
- Focused review found no blocking issue in the normal zoom/menu flow. A pre-existing developer-only edge remains: manually disabling and re-enabling CameraFollow while in the menu restores time without clearing the stage. The normal controls never do this.
- Validation was in Windows Unity 6000.5.7f1, including simulated touch and portrait framing. Physical Android/iOS testing remains separate.
