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

The lane, Mayabon, pottery yard, palace garden and riverfront share one 3D ground plane. You can walk between them without opening the map. Tap the doors at the two houses on the lane and at Baagh’s green house, or walk through the doorways. Each house opens to a furnished ground floor. Its roof and two nearest walls lift out of view. The stream is crossed on the bamboo deck. The river, walls, trunks and substantial furniture bound movement. Smaller plants and the shallow puddle are passable.

The illustrated overview is a reference to the wider town. Four places are playable. Distant landmarks such as the Ferris wheel and the school boat are map art. The palace visit covers its gate, fountain and garden. The older greybox scene retains its own farm, kitchens, upstairs and Supper at Nani’s.

## Try it

1. Tap a paper boat on the lane. It glides away. Tap it again to send it back. The races are optional.
2. Follow the lane left to the pond. Walk north across the bamboo bridge to Mayabon and tap a leaf, flower or firefly. You can change your mind. The four portraits on the overview are optional shortcuts.
3. Return over the bridge, pass through the palace gate and follow the path southeast to Baagh’s green house. Choose a paint bowl and tap the pot. Painting is possible at any time. Printing needs a forest pattern.
4. Return to Kumira’s garden by the pink arch. Tap the tea table to bring out the pot. Tap the spare coral cushion, then the teapot. Baagh joins the gathering and recognizes the pattern. The child has made a place for a friend who helped.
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

Open `Assets/Game/After the Rain.unity` and press Play. The bootstrap objects load the town and actors. In the Hierarchy, expand **After the Rain → Mayapur • streets and homes**. Select a mesh and press F in Scene view to inspect it from any angle while the gameplay camera stays in place.

| File under Assets/Game | Responsibility |
| --- | --- |
| Scripts/AfterTheRain.cs | Loads local progress, connects the stage, reads shared controls and moves the visitor. Handles zoom, audio, portrait capture and pause. |
| Scripts/Outing.cs | Saved choices, gifts and story rules. |
| World/Mayapur.bytes and Scripts/Town.cs | Street, interiors, palace gate, trees, water and props. Reads the Blender export and coordinates cutaways, contact shadows, blocks, deck height and map destinations. |
| Scripts/WalkingGrid.cs | Direct, sliding movement and tap routing around solid shapes. Checks the segment between cells before accepting a move. |
| Scripts/ExploreCamera.cs | Follow framing, ground projection and reversible zoom. |
| Scripts/Activities.cs | Tap areas, approach points, friend responses, paper boat selection, placing the cushion and Baagh joining tea. |
| Scripts/FriendModel.cs | Reads model meshes, anchors feet to the town and moves the limb and tail pivots. |
| Scripts/RainProps.cs | Builds the folded boats, bench, paint dishes, pot, stamps and flower cushion. |
| Scripts/Journal.cs | Hint, portrait, map, cloud settings and feedback drawing. |
| Scripts/Playthrough.cs | Opt-in standalone test. Uses a separate save. |
| Editor/GameplayBuild.cs | Windows and Android builds. The initial scene creation method is only for rebuilding the setup from source. It overwrites the setup scene. |

The old `SimpleTouchControls` supplies pointer tracking, taps, pinch thresholds, keyboard zoom and the floating joystick. The new scene opts into its own HUD. The old scene keeps the default controls. `CloudCurtain` supplies the cloud transition.

### Saving and friend memory

Local PlayerPrefs key `Mayapur.Town.1` holds the current stop, walking position, boat count, discovered shape, chosen paint, print, delivered pot, seat, guest and settings. Each completed action saves immediately. A walk saves after settling or leaving the app. Friends use these choices in authored responses. No online profiles, account, microphone or learning model is involved. The pot travels automatically. There is no general backpack screen in this outing. The earlier image-based version used different local coordinates. Its original save stays separate.

### Visual alignment

The gameplay camera is orthographic at a 27° elevation. The Blender exporter applies the 31° azimuth to the models, preserving their asymmetrical faces. The camera follows the visitor and eases closer at the pottery bench and tea table. Nearby roofs or foliage open a small sight line around the player. Friend size stays constant in the world.

Zoom takes about 0.91 seconds at full speed. Position and tilt follow the same curve in both directions. The camera rises to 43° and the visitor’s portrait travels to the district pin. Clouds cover the switch to the Little Town illustration. Reversing mid-zoom retraces the curve. The map cancels a pending walk. Closing it without selecting another destination restores the same ground position.

| Model | Standing height relative to Sheela |
| --- | --- |
| Sheela | 1.000 |
| Chiku | 0.818 |
| Baagh | 1.030 |
| Kumira with crown | 1.078 |
| Visiting friend | 1.000, provisional |

The camera stays on the designed side of each face. Characters keep the study poses and use procedural movement. The visitor switches between a backpack pose and a forward pose. The visiting otter has a shorter, continuous tapered tail with a lifted tip and restrained sway. Dialogue, guest movement and character acting are prototype cues. The reference art is described in [Art sources](Art-Sources.md).

### Builds and verification

Use Unity 6000.5.7f1 with the Input System and Universal Render Pipeline already pinned in Packages. The menu **Mayapur → Build Windows playtest** makes a standalone player. The Android counterpart uses Android Build Support, SDK, NDK and OpenJDK. Switch the project to Android before using the Android build command. The old Android Playtest profile overrides the scene list for the greybox. Use the gameplay build command for this episode. Output defaults to the sibling folder `3D Playtest`. Override it with `MAYAPUR_OUTPUT`.

The meshes are ready to use. To export from the original scale study again, run Blender 4.3 from the project root with the supplied `Tools/export_friends.py` and an external copy of `Mayapur-friends.blend`. The original study is left untouched.

```text
blender -b "path/to/Mayapur-friends.blend" -P Tools/export_friends.py -- Assets/Game/Actors
blender --factory-startup -b "path/to/Mayapur-friends.blend" -P Tools/build_town.py -- Assets/Game/World
```

For a repeatable Windows playthrough, launch these in order from the Windows build folder, letting each run exit. The test drives the same object handlers, travel, and save path through a separate key with an automated suffix. Each visible run writes snapshots and a log. Use `-walkTown` on a separate clean run for continuous walking, indoor cutaways, raised deck, pier and ground projection checks. Use `-checkSupper` on a separate run to verify the earlier scene. These two clean runs reset the test save, so run the resume test immediately after the story test. Keep the player window visible for graphics checks.

```powershell
Start-Process -FilePath ".\Mayapur World.exe" -ArgumentList '-force-d3d11 -mayapurTest "C:\Temp\RainQA" -logFile "C:\Temp\rain-first.log"' -Wait
Start-Process -FilePath ".\Mayapur World.exe" -ArgumentList '-force-d3d11 -mayapurTest "C:\Temp\RainQA" -resumeRain -logFile "C:\Temp\rain-return.log"' -Wait
```

## Verification

| Goal | Evidence |
| --- | --- |
| Original work | The greybox scene remains in the project. The legacy test checks the original player and supper quest. |
| Visual direction | Inspect the street, bamboo crossing, three cutaways, paints, tea, visitor’s silhouette and zoom in actual player screenshots. Confirm that the only environment image referenced by the scene is Little Town. |
| Controls and travel | Walk into three homes, travel behind the houses, cross the bamboo deck, pass through the palace arch, visit the yard and river pier and return home. Check that dragging and an empty tap leave the overview still. Test zoom reversal, portrait travel and the menu. |
| One story and free play | The test tries an empty pot, changes from fireflies to leaves, paints a blue leaf pot, tries the cushion early, sets down the gift, makes a place and brings Baagh to tea. It checks that the boats remain playable. |
| Persistent choices | A second process reloads tea with the original guest and pot. A coral flower pot replaces the first gift only after delivery. |

The Windows run passed 112 checks, with 44 for the connected town, 45 for the story and camera, 21 for returning to a saved outing and two for the earlier supper scene. The two map captures were byte-identical before and after input. These are automated checks of navigation and state. They do not measure enjoyment or a child’s ability to use the interface independently.

### Android playtest

The Android build targets arm64-v8a, Android 8 or later, with the application ID `com.ogopogostudios.mayapurworld.gameplay`. It updates the previous gameplay APK when signed with the same key. The earlier greybox app can stay installed independently. The Android player uses a single-sample target. An Android 16 emulator at 1280 × 720 displayed the 3D world and the short-tailed visitor. Touch tests included entering the lavender house, opening the stationary map, visiting Chiku, walking across the bridge to collect the leaf pattern and printing it in blue at Baagh’s. Captures before and after dragging and tapping empty map space were byte-identical.

The emulator log reported a missing Google Play AssetPackManager class at startup. All assets are included in the APK and the tested interactions ran locally. A future Play Asset Delivery build would need its own integration and test.

### What remains for playtesting

- Ask a child to choose a shape without naming the target. Observe whether the markers communicate where to tap.
- Watch for whether the child recognizes their decoration at tea and finds the empty place.
- Offer another visit with no instructions. Record what they want to do twice.
- Test text size, touch targets and performance on a physical phone. Bangla dialogue, voiceover, full character rigs, upper floors and the remaining town landmarks are outside this build.
