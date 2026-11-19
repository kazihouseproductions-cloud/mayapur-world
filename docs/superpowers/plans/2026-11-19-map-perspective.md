# Map perspective implementation plan

> Use superpowers:executing-plans for this small revision.

Goal: give stage 2 a gentle perspective taper like the supplied screenshot, retaining stage 1 and all interactions.

Architecture: CameraFollow keeps its three presets. Stage 2 uses a narrow perspective lens and fits the eight world-bound corners. Blend the projection as well as position/rotation to avoid a visible lens switch. Existing input, menu and cloud geometry stay intact.

Constraints: Unity 6000.5.7f1; primitive prototype; preserve uncommitted work on interaction-prototype; no commit or push. Reference cloud work remains pending because YouTube fetches are blocked and browser control could not verify its URL. Do not claim a visual match to the unseen video.

- [x] Add a meaningful camera check: far edge narrower than near edge; map fits landscape/portrait; rays address world positions; close view restores exactly. Existing camera failed "map uses perspective" before implementation.
- [x] Implement perspective fitting and smooth projection change in CameraFollow. Review also required a one-line PlayerController hit-distance fix for narrow windows.
- [x] Run checks in an isolated Unity copy; inspect landscape and portrait map renders. 84 camera checks, 3 gesture checks and 265 gameplay checks passed. Automated checks verify intermediate framing and exact close restoration. A live UI transition preview was blocked by Computer Use.
- [x] Update the prototype guide, review the change and copy the tested scripts to the working project. SHA-256 checks confirmed no intervening script changes and verified the delivered files match the tested candidates. Scene unchanged.

Review focus: projection continuity, far clipping on narrow screens, custom projection and interaction rays, interrupted transitions, and cloud-menu pause/Continue state. Existing cloud geometry is unchanged pending the video reference.

Review result: one important issue fixed and tested red-to-green. At aspect 0.32 the camera was more than 1000 units from nearby objects; the old TapWorld nearest-hit initializer rejected them. PositiveInfinity removes that camera-distance cap while CanReach preserves player reach. No other actionable findings. Evidence is in Logs/CloudPerspective.

Delivery limitation: matching clouds to https://www.youtube.com/watch?v=VTmTrZn2gJg is pending an accessible opening clip. Browser control stopped because the active URL could not be verified; web and direct fetch were blocked/throttled. No claim is made to have viewed or matched the video. Stop Play, wait for Unity to compile, and start Play again to load the scripts into a fresh session.
