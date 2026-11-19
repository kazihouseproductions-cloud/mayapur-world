# Camera stages implementation plan

> **For agentic workers:** Use superpowers:executing-plans to implement the tasks in this session.

**Goal:** Rename the avatar to Player, make its joystick circular, and demonstrate close, map and above-cloud camera stages in a larger greybox world.

**Architecture:** PlayerController owns player input and interactions. CameraFollow owns three camera presets and pause/restore behavior; a small CameraControls helper owns menu layout and drawing. SimpleTouchControls distinguishes drag, tap and pinch and routes camera UI taps. Scene geometry is built once in the editor and remains serialized.

**Tech stack:** Unity 6000.5.7f1, C#, existing Input System and URP. No new packages.

**Spec:** ../specs/2026-11-19-camera-stages-design.md

## Global constraints
- Work in `D:/Mayapur World/mayapur-world`, branch `interaction-prototype`; preserve uncommitted work and metadata GUIDs.
- Primitive shapes, short readable scripts, unchanged close framing and existing gameplay.
- Cloud main menu: Continue and Settings only.
- No commits or remote publication required for this preview update.

## Review focus
- Releasing one pinch finger must not start a new joystick or tap.
- Continue must preserve inventory and timers and return to the same player position.
- Menu taps and zoom taps must never move the avatar or interact through the UI.
- Map framing must include the expanded world in narrow as well as wide viewports.
- Renaming a MonoBehaviour must keep its script GUID and serialized references intact.

## Tasks
1. [x] Add a temporary Play Mode check that scrolls out and expects a wider, front-facing camera; run it against the current scene and confirm the missing behavior. Archive all test evidence in Logs/CameraStages.
2. [x] Rename PlayerController, scene objects/label/material and references while preserving meta files. Add circular joystick drawing and camera/menu input routing.
3. [x] Implement CameraFollow presets and CameraControls UI; add pinch, scroll and +/- changes. Verify transitions, pause/continue, settings, gesture isolation and preserved close framing.
4. [x] Enlarge the serialized scene, remove old boundary walls, add outer boundaries, roads and simple landmarks/clouds. Keep all old interactable coordinates and references.
5. [x] Run the camera checks and existing gameplay checks, inspect all three views, document controls and Inspector fields, obtain a focused code review, and reopen the clean scene in Play Mode.

## Execution notes
- Existing user direction already authorizes implementation in this branch; no additional worktree or approval checkpoint.
- Backup: Logs/BeforeCameraStages. Temporary builders and verification scripts are archived outside Assets after verification.
