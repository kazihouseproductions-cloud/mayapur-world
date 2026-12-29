# After the Rain

**Mayapur World • Unity gameplay prototype**

The visiting friend follows a trail from the puddle by Sheela’s house to a tea party. A child can play in the puddle for as long as they want. When they bring something to tea, it changes who gets to join in.

## What we are testing

Will a child still want to play after the story ends? Watch for a second boat race, a different painted pot or a return visit to a friend without prompting. Watch whether the child notices the empty place at tea before a friend offers a hint. These are questions for a play session with children.

| Goal | Build decision | Acceptance check |
| --- | --- | --- |
| Keep the old work usable | Branch from the interaction prototype and include the uncommitted supper and portrait revisions in a separate checkpoint. | The original project stays unchanged and the supper scene still opens. |
| Keep the illustrated world recognizable | Use the smooth green roof, the original Little Town picture and a controlled 3D view of the measured character models. | Check the running game against the lane, forest, yard and garden references. Check opposite cheek features and relative heights. |
| Let a child explore | Support taps, dragging anywhere, mouse, keys, pinch zoom, a stationary portrait map and a cloud menu. | Reach every place, cancel a walk, check that empty map taps and dragging do nothing, return to the same spot and resume after pausing. |
| Give the child a choice that matters | Discover a pattern in Mayabon, decorate a pot with Baagh, then make room at Kumira’s table. Leave the paper boats playable throughout. | The child sees the same pattern and paint at tea and a friend responds to the choice. |
| Make the prototype repeatable | Save the outing on the device, keep test saves separate and document the build. | Quit, reopen, confirm the guest and pot, then try another pattern. |

## Scope

This is a test of what happens between two friends and a child’s creation. The four locations have fixed illustrated backgrounds with walkable ground and live 3D characters and objects. The map connects the locations. Buildings, plants, the puddle, bridge, tea table and scenery are part of the illustration. The visitor, four friends, boats, brush, paint bowls, bench, pot and movable cushion are 3D. A child can walk on the marked ground and change these props. The artwork cannot be orbited. The first interaction scene retains the larger greybox town, farm, kitchens, stairs and Supper at Nani’s as a separate test. Their inventory is independent.

## Try it

1. Tap a paper boat on the lane. It glides away. Tap it again to send it back. The races are optional.
2. Tap the folded map in the upper right and choose Chiku in the hills. Cross the bridge and tap a leaf, flower or firefly. Change your mind as often as you like.
3. On the map, choose Baagh by the houses at lower left. Tap a paint bowl, then tap the pot. You can paint before going to the forest, but you need a pattern to finish the print.
4. Choose Kumira by the palace. Tap the tea table to bring out the pot. Tap the spare coral cushion, then the teapot. Baagh comes through the arch and recognizes the pattern. The fifth friend has made room for someone who helped.
5. Revisit Mayabon, try a different pattern and make a second gift. The old pot stays in the garden until the new one arrives. The guest keeps his seat. Return to Sheela to play with the boats again.

## Controls

| Action | Touch or mouse | Keyboard |
| --- | --- | --- |
| Walk | Tap ground or drag anywhere. A round joystick appears under the drag. | WASD or arrows |
| Use or speak | Tap the object or character. The visitor walks up and acts. Dragging cancels the action. | Use the mouse to select a target. |
| Find a friend | Tap the map, then a friend’s portrait to visit immediately. The visitor stays still. Tapping empty map space or dragging does nothing. | M toggles the map. Movement keys are ignored on the map. |
| Change view | Pinch inward for the map, then again for the clouds. Spread to come closer. Mouse scroll works too. | Minus moves out, equals moves in. |
| Pause | The cloud icon opens Continue and Settings. Continue returns to the map. The close button or your own portrait returns you to the same spot. | Escape backs out of settings or changes between map and play. |

The gold ring suggests a next stop. Tap the hint portrait to reopen a tucked-away hint. On the map, the suggestion also takes you straight to the highlighted friend. Nothing costs stars. The four places stay available in any order. Hints are written in English. The two settings control sound effects and reduced motion. The settings choice for reduced motion shortens transitions and suppresses hops and sparkles.

## How the project fits together

The new scene is `Assets/Game/After the Rain.unity`. It stores the stage camera, game component, shaders, backgrounds and mesh references. Press Play to assemble the stage. Scene view before Play contains the setup objects only.

| File under Assets/Game | Responsibility |
| --- | --- |
| Scripts/AfterTheRain.cs | Loads local progress, connects the stage, reads shared controls and moves the visitor. Handles zoom, audio, portrait capture and pause. |
| Scripts/Outing.cs | Small set of saved choices and rules. Paths defines walkable areas, map positions and activity coordinates. |
| Scripts/Activities.cs | Tap areas, approach points, friend responses, paper boat selection, placing the cushion and Baagh joining tea. |
| Scripts/FriendModel.cs | Imports the study meshes, anchors feet to the illustration and animates the visitor’s limbs, tails and reactions. |
| Scripts/RainProps.cs | Builds the folded boats, bench, paint dishes, pot, stamps and flower cushion. |
| Scripts/Journal.cs | Hint, portrait, map, cloud settings and feedback drawing. |
| Scripts/Playthrough.cs | Opt-in standalone test. Uses a separate save. |
| Editor/GameplayBuild.cs | Windows and Android builds. The initial scene creation method is only for rebuilding the setup from source. It overwrites the setup scene. |

The old `SimpleTouchControls` supplies pointer tracking, taps, pinch thresholds, keyboard zoom and the floating joystick. The new scene opts into its own HUD. The old scene keeps the default controls. `CloudCurtain` supplies the cloud transition.

### Saving and friend memory

Local PlayerPrefs key `Mayapur.Rain.1` holds the current stop, walking position, boat count, discovered shape, chosen paint, print, delivered pot, seat, guest and settings. Each completed action saves immediately. A walk saves after settling or leaving the app. Friends use these choices in authored responses. No online profiles, account, microphone or learning model is involved. The pot travels automatically. There is no general backpack screen in this outing.

### Visual alignment

The 1672 × 941 plates sit behind an orthographic camera. Screen coordinates refer to foot positions in that artwork. The projection uses the scale study’s 31° azimuth and 27° elevation. The exporter applies azimuth to the meshes, and the Unity camera supplies elevation. Set the walk bounds in Paths when changing plates. Wider or taller screens have margins to keep taps and faces registered. The map links four authored stops. Its only movement is the transition between zoom levels. A location changes when a destination is selected.

| Model | Standing height relative to Sheela |
| --- | --- |
| Sheela | 1.000 |
| Chiku | 0.818 |
| Baagh | 1.030 |
| Kumira with crown | 1.078 |
| Visiting friend | 1.000, provisional |

The camera stays on the designed side of each face. Characters keep the study poses and use procedural movement. The visitor switches between a backpack pose and a forward pose. Dialogue, guest movement and character acting are prototype cues. The reference art is described in [Art sources](Art-Sources.md).

### Builds and verification

Use Unity 6000.5.7f1 with the Input System and Universal Render Pipeline already pinned in Packages. The menu **Mayapur → Build Windows playtest** makes a standalone player. The Android counterpart uses Android Build Support, SDK, NDK and OpenJDK. Switch the project to Android before using the Android build command. The old Android Playtest profile overrides the scene list for the greybox. Use the gameplay build command for this episode. Output defaults to the sibling folder `Gameplay builds`. Override it with `MAYAPUR_OUTPUT`.

The meshes are ready to use. To export from the original scale study again, run Blender 4.3 from the project root with the supplied `Tools/export_friends.py` and an external copy of `Mayapur-friends.blend`. The original study is left untouched.

```text
blender -b "path/to/Mayapur-friends.blend" -P Tools/export_friends.py -- Assets/Game/Actors
```

For a repeatable Windows playthrough, launch these in order from the Windows build folder, letting each run exit. The test drives the same object handlers, travel, and save path through a separate key with an automated suffix. Each visible run writes snapshots and a log. Add `-checkSupper` to a separate run to verify the original player and supper quest can load. Keep the player window visible for graphics checks.

```powershell
Start-Process -FilePath ".\Mayapur World.exe" -ArgumentList '-force-d3d11 -mayapurTest "C:\Temp\RainQA" -logFile "C:\Temp\rain-first.log"' -Wait
Start-Process -FilePath ".\Mayapur World.exe" -ArgumentList '-force-d3d11 -mayapurTest "C:\Temp\RainQA" -resumeRain -logFile "C:\Temp\rain-return.log"' -Wait
```

## Verification

| Goal | Evidence |
| --- | --- |
| Original work | The gameplay branch starts from the interaction prototype. Its first commit captures the local supper scene, portraits and map changes. The original scene file compares byte for byte with the source worktree. An extra player run loaded the original player and supper quest. |
| Visual direction | Inspected the lane, Mayabon bridge, paint bench, tea table and Little Town view in the running Windows build. The map and all four backgrounds match the respective supplied or prepared source files. Fixed missing portraits and stray map icon strokes spotted in the first walkthrough. |
| Controls and travel | The Windows route checks all four stops, a cancelled walk, settings, returning from the clouds and immediate travel by portrait. The latest map request supersedes twice-speed movement in this scene. The test checks that the position is unchanged after directional input and a blank tap. |
| One story and free play | The test tries an empty pot, changes from fireflies to leaves, paints a blue leaf pot, tries the cushion early, sets down the gift, makes a place and brings Baagh to tea. It checks that the boats remain playable. |
| Persistent choices | A second process reloads tea with the original guest and pot. A coral flower pot replaces the first gift only after delivery. |

The Windows standalone completed 39 route checks, 21 return-visit checks and 2 legacy scene checks. These include arrival and state assertions. They do not measure enjoyment or establish that a child can follow the interface independently.

### Android playtest

Tested the signed ARM64 APK on a dedicated Android 16 (API 36) emulator at 1280 × 720. The application ID is `com.ogopogostudios.mayapurworld.gameplay`. This allows the earlier prototype to stay installed. Android uses a single-sample render target. Requesting 4× multisampling against that target made the background and actors disappear on this emulator.

- An injected touch sailed a boat. A two-finger pinch opened the map and spreading returned to the same place. Map screenshots before and after a drag and a tap on an empty field were byte-identical.
- Tapping Chiku, Baagh and Kumira visited their locations. This run chose the firefly motif and gold paint, brought the finished pot to tea, moved the cushion and invited Baagh.
- After stopping and relaunching the app, the same pot, guest and cushion were still present. Dragging still moved the visitor in the garden. A second pinch reached the cloud menu. Continue returned to the map, and Sheela’s portrait opened the lane.
- The player log reports a missing Google Play AssetPackManager class on startup. This standalone APK bundles the art locally. The tested route and relaunch worked without downloading anything. A store distribution using Play Asset Delivery would need a separate integration check.

### What remains for playtesting

- Ask a child to choose a shape without naming the target. Observe whether the markers communicate where to tap.
- Watch for whether the child recognizes their decoration at tea and finds the empty place.
- Offer another visit with no instructions. Record what they want to do twice.
- Test text size, touch targets and performance on a physical phone. Bangla dialogue, voiceover, character rigs, freely navigable 3D scenery and the wider open world are outside this build.
