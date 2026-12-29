# After the Rain

**Mayapur World • Unity gameplay prototype**

The visiting friend follows a trail from the puddle by Sheela’s house to a tea party. A child can play in the puddle for as long as they want. When they bring something to tea, it changes who gets to join in.

## Teach Sheela a trick

**Teach Sheela a trick.** In the lane, tap any three flowers on the water. The fish jumps first and Sheela’s boat copies the order. Tap one flower three times and watch who joins. When the boat lands, tap Kumira’s portrait beside your pattern. Look above the tea table. Tap the garland, then use the map to return to Sheela. The curved arrow plays your last complete pattern again. A new sequence can interrupt her reply.

[Product study and family trial](Product-Study.md) · [35 video notes with timecodes](Playlist-Notes.md)

The pattern is independent of Baagh’s pot and the supper. The third tap saves all three picks. Two new picks leave the earlier complete pattern intact. Going to the garden ends the temporary performance. Map and menu pauses preserve the current turn.

## Supper for four

Chiku is inviting Nani and two friends to supper. Children can garden before meeting him. The game counts ingredients and meals they already have. The last plate brings all four guests to the table.

1. Open the yellow backpack or the map and choose the carrot marked **Farm**. You can also walk west from the smooth-roofed house. Tap Chiku between the fruit trees.
2. Tap the crate once. Pick four mounds across the two beds. You can tap several patches in succession. A drag or opening the map cancels pending work without spending anything on the remaining patches.
3. Collect water at the well and tap one planted seed. Chiku shares the watering if you have spare water. Each sprout needs four seconds. Pick fruit from both trees while you wait, then tap the orange carrots to harvest. The crate and well each have six portions, each tree three fruit. The backpack has room for six of each item. An empty source refills in eight seconds of play.
4. Choose **Nani’s** by her portrait in the backpack or on the map. Tap the green house door. Every house has its own stove. Tap the stove to cook one fruit and one vegetable per missing plate. Four pairs can cook together. The lid lifts after three seconds. Tap the pot again to pack the food. If you leave it in another kitchen, open the backpack for a shortcut back. Packed meals, meals in pots and served plates all count toward the four.
5. Tap Nani’s dining table once for each meal. The four dots beside the backpack track served plates. The last delivery seats Chiku, Nani and both friends. Before supper, Friend 1 is at Chiku’s lab and Friend 2 is upstairs in Sheela’s house. Chiku is also available for pattern hunting in Mayabon when you visit the forest.
6. After supper, bring an extra meal to a guest by tapping them directly. Tapping the full table costs nothing. **Cook supper again** in the backpack begins another invitation while keeping crops, food, stoves, boat history and tea-party progress.

## What we are testing

Will a child still want to play after the story ends? Watch for a second boat race, a different painted pot or a return visit to a friend without prompting. Watch whether the child notices the empty place at tea before a friend offers a hint. These are questions for a play session with children.

| Goal | Build decision | Acceptance check |
| --- | --- | --- |
| Keep the old work usable | Branch from the interaction prototype and include the uncommitted supper and portrait revisions in a separate checkpoint. | The original project stays unchanged and the earlier supper scene still opens. |
| Keep the illustrated world recognizable | Use the smooth green roof, the original Little Town picture and a controlled 3D view of the measured character models. | Check the running game against the lane, forest, yard and garden references. Check opposite cheek features and relative heights. |
| Let a child explore | Support taps, dragging anywhere, mouse, keys, pinch zoom, a stationary portrait map and a cloud menu. | Reach every place, cancel a walk, check that empty map taps and dragging do nothing, return to the same spot and resume after pausing. |
| Give the child a choice that matters | Discover a pattern in Mayabon, decorate a pot with Baagh, then make room at Kumira’s table. Leave the paper boats playable throughout. | The child sees the same pattern and paint at tea and a friend responds to the choice. |
| Make the prototype repeatable | Save the outing on the device, keep test saves separate and document the build. | Quit, reopen, confirm the guest and pot, then try another pattern. |

## Scope

Little Town is the ground plan. Look for the pair of houses north of the Mela, the palace below the western hills, the fairground on the bend in the canal, the east bank neighbourhood, the fields and Sampan at the riverfront. The original map still opens when you zoom out. Its visitor marker tracks the current ground position, including on the bridges. The friends’ portraits mark their meeting areas, with space for the visitor.

**Going upstairs**. Tap the gold door of the blue-roofed house. Inside, tap any tread of the staircase on the left or steer onto it. The visitor walks up fourteen steps to Sheela’s room. Tap the flight again to descend. At ground level the front opening leads back outside. The round house has steps on the right of its veranda. The round house and Baagh’s art house have ground floor interiors.

**What is playable**. The four visits share one continuous scene. Walk the four canal crossings and Mayabon’s bamboo bridge, visit the garden and walk along the quay. Tap the Ferris wheel to spin the eight gondolas. The streets, market, theatre, clinic, palace, boat and fields are modelled landmarks. Only the four named homes have interiors. Sampan and the small boats are viewed from the quay. The new supper activity shares this scene. The greybox is still available separately.

**How the places were matched**. The supplied Little Town artwork determines street layout. The [archived map legend](https://docs.google.com/presentation/d/13IF38Zyefe8TEI_uoanPQzqbiYG86b4CuuzuTIoQdBY/edit#slide=id.p) and [Town Map GDD](https://docs.google.com/document/d/1nYpKuSgnW9sqJM062mlkYM9mHX5SSlJBsx8iu2Tis4I/edit) inform names and activities. They describe an earlier town. We use the northern green house on the east bank with the pink roof for Nani and the southeastern art house for Baagh. The aerial artwork does not label individual houses. The forest glade, porch depths, walkways and house interiors are modelled interpretations. The original painting remains the visual reference for the smooth roof.

### Town legend

| Area in the picture | What to look for at walking height |
| --- | --- |
| Northwest, beyond the hills | Mayabon. The bamboo crossing leads to Chiku, the tree and three motifs. |
| North bank | The smooth jade dome, the two-storey blue roof, the working farm in the small yellow field and Sheela’s paper boats. The blue house has a staircase on the left. |
| West | Kumira’s domed palace, the arch, fountain and tea garden. |
| Central bend | The Mela wheel turns and responds to taps. The stalls and tent surround it. The gold theatre is one block south. |
| East bank | The two main streets, Nani’s kitchen, Baagh’s painting yard and the clinic by the short south bridge. The paddy plots are across the eastern canal. |
| South | Market fronts, river walk, benches, dock booth, rowboats and the pink-sailed school boat. |

The four town crossing centres are (699, 334), (1238, 334), (938, 537) and (1164, 719) in the 1672 × 941 map. The walking test also captures the actual 3D town from above in `layout.png` for direct comparison with `Assets/Game/Art/town.png`.

## Try it

1. Tap a paper boat. Sheela takes a second boat. A portrait marks yours. Tap the water early in the race to send a wave. Later splashes change the wake but add no speed. Watch a race without helping, then try again. Walking away ends the race.
2. Follow the path behind the small yellow field to the northwest. It leads to the pond. Cross the bamboo bridge to Mayabon and tap a leaf, flower or firefly. You can change your mind. The four portraits on the overview are optional shortcuts.
3. Walk back past the palace and across the western bridge. Go south through the Mela and east across the centre bridge to Baagh’s green house. Choose a paint bowl and tap the pot. Painting is possible at any time. Printing needs a forest pattern.
4. Return to Kumira’s garden by the pink arch. Tap the tea table to bring out the pot. Tap the spare coral cushion, then the teapot. Baagh joins the gathering and recognizes the pattern. The child has made a place for a friend who helped.
5. Revisit Mayabon, try a different pattern and make a second gift. The old pot stays in the garden until the new one arrives. The guest keeps his seat. Return to Sheela to play with the boats again.

## Controls

| Action | Touch or mouse | Keyboard |
| --- | --- | --- |
| Walk | Tap ground or drag anywhere. A round joystick appears under the drag. | WASD or arrows |
| Use or speak | Tap the object or character. The visitor walks up and acts. Dragging cancels the action. | Click a target, or press E beside a supper object. |
| Find a friend | Tap the map, then a friend’s portrait to visit immediately. The visitor stays still. Tapping empty map space or dragging does nothing. | M toggles the map. Movement keys are ignored on the map. |
| Change view | Pinch inward for the map, then again for the clouds. Spread to come closer. Mouse scroll works too. | Minus moves out, equals moves in. |
| Pause | The cloud icon opens Continue and Settings. Continue returns to the map. The close button or your own portrait returns you to the same spot. | Escape backs out of settings or changes between map and play. |

The gold ring suggests a next stop. Tap the hint portrait to reopen a tucked-away hint. On the map, tap the suggestion to travel to the highlighted destination. Nothing costs stars. The four places stay available in any order. Hints are written in English. The two settings control sound effects and reduced motion. The settings choice for reduced motion shortens transitions and suppresses hops and sparkles.

## How the project fits together

Open `Assets/Game/After the Rain.unity` and press Play. The bootstrap objects load the town and actors. In the Hierarchy, expand **After the Rain → Mayapur • streets and homes**. Select a mesh and press F in Scene view to inspect it from any angle while the gameplay camera stays in place.

| File under Assets/Game | Responsibility |
| --- | --- |
| Scripts/AfterTheRain.cs | Loads local progress, connects the stage, reads shared controls and moves the visitor. Handles zoom, audio, portrait capture and pause. |
| Scripts/SupperState.cs | Inventory limits, growth, refills, cooking, invitation and hand-in rules. |
| Scripts/SupperView.cs | Places shared garden and kitchen meshes. Shows progress and guests. |
| Scripts/SupperActions.cs and Scripts/SupperHud.cs | Tap and keyboard actions, hints, backpack and map stops. |
| Scripts/SupperPlaythrough.cs | Independent rules checks and the complete farm-to-table route in a built player. |
| Scripts/Outing.cs | Saved choices, upper storey, gifts and story rules. |
| World/Mayapur.bytes and Scripts/Town.cs | Street, interiors, palace gate, trees, water and props. Reads the Blender export and coordinates cutaways, contact shadows, blocks, deck height and map destinations. |
| Scripts/WalkingGrid.cs | Direct, sliding movement and tap routing around solid shapes. Checks the segment between cells before accepting a move. |
| Scripts/ExploreCamera.cs | Follow framing, ground projection and reversible zoom. |
| Scripts/LilyGame.cs | Three positions, queued jumps, repeated taps, replay, timing and return to idle. The only persistent value is Outing.lilies, an order such as 021. |
| Scripts/LilyPond.cs | Three-dimensional flowers, fish, boat, drops and garden garland. |
| Scripts/LilyPlay.cs | Tap areas, invitation to tea, turn indicators, sound cues and saving. |
| Scripts/LilyPlaythrough.cs | Repeatable input and state checks, including 27 orders, resume and reduced motion. |
| Scripts/PaperRace.cs and Scripts/RiverPlay.cs | Two boats, their starting places, the splash, the winner and race feedback. |
| Scripts/Activities.cs | Tap areas, approach points, friend responses, paper boat selection, placing the cushion and Baagh joining tea. |
| Scripts/FriendModel.cs | Reads model meshes, anchors feet to the town and moves the limb and tail pivots. |
| Scripts/RainProps.cs | Builds the folded boats, bench, paint dishes, pot, stamps and flower cushion. |
| Scripts/Journal.cs | Hint, portrait, map, cloud settings and feedback drawing. |
| Scripts/PlaytestRoutes.cs | Extra tests for quick inputs, two pots at once, replay, shortcuts and both race outcomes. |
| Scripts/Playthrough.cs | Opt-in standalone test. Uses a separate save. |
| Editor/GameplayBuild.cs | Windows and Android builds. The initial scene creation method is only for rebuilding the setup from source. It overwrites the setup scene. |

The old `SimpleTouchControls` supplies pointer tracking, taps, pinch thresholds, keyboard zoom and the floating joystick. The new scene opts into its own HUD. The old scene keeps the default controls. `CloudCurtain` supplies the cloud transition.

### Saving and friend memory

Local PlayerPrefs key `Mayapur.Town.1` holds the current stop, walking position, boat count, discovered shape, chosen paint, print, delivered pot, seat, guest and settings. Each completed action saves immediately. A walk saves after settling or leaving the app. Friends use these choices in authored responses. No online profiles, account, microphone or learning model is involved. The pot travels automatically. The backpack button opens five counters and shortcuts to the farm and Nani’s house. If a stove is in use elsewhere, a third shortcut leads back to that kitchen. The counters appear automatically at the beds and indoors. The save includes every plot, supply, stove, pocket, invitation and plate. Timers pause on the map and while the app is closed. Saves from before the supper update start with empty pockets and retain the earlier outing. Supper in the greybox has its own save. On the first launch after the town update, the game uses the saved district’s meeting point and keeps the earlier story choices. The earlier image-based version used different local coordinates. Its original save stays separate.

### Visual alignment

The orthographic camera follows the visitor at a base elevation of 27°. It turns to show depth at bridges and the pottery bench. The models retain the Blender study’s viewing side as the camera pivots. A separate list of canopy and building volumes steers the view upward and sideways when a tall object is in front. Small props such as carrots never cut holes in the render. Tall objects can still hide a visitor close to the trunk or wall. A small gold dot marks their position during the camera adjustment. Going indoors hides that house’s outer shell.

Zoom takes about 0.91 seconds. The world approaches the artwork’s scale and an elevation of 32.24°. Clouds cover the switch to Little Town. Reversing mid-zoom follows the same curve. Opening the map cancels a pending walk. Closing it keeps the same position and floor. Reduced motion shortens the transition and keeps a stable viewing angle.

| Model | Standing height relative to Sheela |
| --- | --- |
| Sheela | 1.000 |
| Chiku | 0.818 |
| Baagh | 1.030 |
| Kumira with crown | 1.078 |
| Visiting friend | 1.000, provisional |

The camera stays on the designed side of each face. Characters keep the study poses and use procedural movement. The visitor switches between a backpack pose and a forward pose. The visiting otter has a shorter, continuous tapered tail with a lifted tip and restrained sway. Dialogue, guest movement and character acting are prototype cues. The reference art is described in [Art sources](Art-Sources.md).

### Builds and verification

Use Unity 6000.5.7f1 with the Input System and Universal Render Pipeline already pinned in Packages. The menu **Mayapur → Build Windows playtest** makes a standalone player. The Android counterpart uses Android Build Support, SDK, NDK and OpenJDK. Switch the project to Android before using the Android build command. The old Android Playtest profile overrides the scene list for the greybox. Use the gameplay build command for this episode. Output defaults to the sibling folder `Playtest Revisions`. Override it with `MAYAPUR_OUTPUT`.

The meshes are ready to use. To export from the original scale study again, run Blender 4.3 from the project root with the supplied `Tools/export_friends.py` and an external copy of `Mayapur-friends.blend`. The original study is left untouched.

```text
blender -b "path/to/Mayapur-friends.blend" -P Tools/export_friends.py -- Assets/Game/Actors
blender --factory-startup -b "path/to/Mayapur-friends.blend" -P Tools/build_town.py -- Assets/Game/World
```

For a repeatable Windows playthrough, launch these in order from the Windows build folder, letting each run exit. The test drives the same object handlers, travel, and save path through a separate key with an automated suffix. Each visible run writes snapshots and a log. Use `-walkTown` on a separate clean run for continuous walking, indoor cutaways, raised deck, pier and ground projection checks. Use `-checkSupper` on a separate run to verify the earlier scene. Run `-tryBoats -tryGarden -tryDinner` for the race and quick gardening route, and run `-tryReturn` separately for replay and navigation. Use `-checkKitchen` for the integrated supper route and `-resumeKitchen` immediately afterwards to check a fresh process. Each clean run resets the automated save. Run each resume check directly after its matching story. Run `-tryLilies` and then `-resumeLilies` for the river. For the silent clip, use a separate folder with `-mayapurTest` and `-filmLilies`. It writes 540 numbered JPEG frames at 30 frames per simulated second. Keep the player window visible for graphics checks.

```powershell
Start-Process -FilePath ".\Mayapur World.exe" -ArgumentList '-force-d3d11 -mayapurTest "C:\Temp\RainQA" -logFile "C:\Temp\rain-first.log"' -Wait
Start-Process -FilePath ".\Mayapur World.exe" -ArgumentList '-force-d3d11 -mayapurTest "C:\Temp\RainQA" -resumeRain -logFile "C:\Temp\rain-return.log"' -Wait
```

## Verification

| Goal | Evidence |
| --- | --- |
| Farm and supper | Pick from two trees, tend both beds, check refill times and capacity, cook in each house, locate both friends, serve four meals, exit, re-enter and reopen the game. Check that an extra tap costs nothing. |
| Original work | The greybox scene remains in the project. The legacy test checks the original player and supper quest. |
| Visual direction | Inspect the street, bamboo crossing, four cutaways, paints, tea, visitor’s silhouette and zoom in actual player screenshots. Check that the canopy and roots retain their silhouettes around the bridge. The walking scene has no picture backdrops. |
| Controls and travel | Walk through four homes, climb and descend the stairs, cross all four town bridges and the bamboo deck, visit the Mela, waterfront and fields, then return home. Check that dragging and an empty tap leave the overview still. Test zoom reversal, portrait travel and the menu. |
| One story and free play | The test tries an empty pot, changes from fireflies to leaves, paints a blue leaf pot, tries the cushion early, sets down the gift, makes a place and brings Baagh to tea. It checks that the boats remain playable. |
| Persistent choices | A second process reloads tea with the original guest and pot. A coral flower pot replaces the first gift only after delivery. |

The Windows build passed **386 automated checks** across ten runs. Counts include movement and setup. The two stationary map captures were byte-identical before and after input. These checks cover behaviour and saved progress. Enjoyment and independent use still need observation with children.

| Windows route | Passed |
| --- | ---: |
| Flower route, invitation and 27 combinations | 50 |
| Return to the river, reduced motion and garden memory | 5 |
| Return hint, riverbank, places at tea, invitation and pot | 19 |
| Race, quick gardening and family supper | 47 |
| Kitchen rules and farm-to-table playthrough | 113 |
| Kitchen after reopening | 2 |
| Connected streets and interiors | 82 |
| Tea story and camera | 45 |
| Return to the saved outing | 21 |
| Earlier greybox scene | 2 |

See [five rounds of playtesting](Playtest-Review.md) for the original problems, changes, tap counts and open questions.

### Android playtest

The Android build targets arm64-v8a, Android 8 or later, with the application ID `com.ogopogostudios.mayapurworld.gameplay`. It updates the previous gameplay APK when signed with the same key. The earlier greybox app can stay installed independently. The Android player uses a single-sample target. In the earlier town build, touch input on an Android 16 emulator at 1280 × 720 opened the blue house, climbed the staircase and returned to the ground floor. Dragging and tapping an empty area on the overview left the map unchanged. Chiku’s portrait opened Mayabon. Tapping the leaf walked the visitor across the bamboo bridge and triggered Chiku’s response. This check used a virtual device.

The previous supper APK passed signature verification and installed on an Android 16 emulator at 1280 × 720. Using touch input, I started a race, splashed the water and opened the backpack. I tapped the carrot to reach Chiku, chose four plots in quick succession, watered one and saw him help with the others. I picked from both trees and harvested the carrots. Tapping Nani’s portrait took me to her house. I opened the door, cooked four servings together, picked them up and served three. I force-stopped the app. A cold launch restored the three full plates and the meal in the backpack. The fourth tap seated all four guests.

The emulator log reported a missing Google Play AssetPackManager class at startup. All assets are included in the APK and the tested interactions ran locally. A future Play Asset Delivery build would need its own integration and test.

The river APK passed v2 signature verification and an in-place install on the test emulator. Keep the original Android debug signer for updates to this test package. A rebuild using a different local Android home was rejected by the package manager. Signing the same APK with the prior development key resolved this without uninstalling. On a 1280 × 720 Android 16 emulator I played pink, purple, yellow, saw the same order at tea and returned via the map. Three yellow taps produced the extra fish. I started a race, force-stopped the app and saw three yellow icons on relaunch. Zero-duration simulated taps registered inconsistently, including after startup. Both a purple, pink, yellow sequence and three pink taps registered with 55 ms presses. On one timed run a tap near the invitation led toward the farm. The visible shortcut worked on a separate run, and using the map showed the correct three pink flowers. Check touch timing and target clarity on a phone. The Play Asset Delivery startup message still appears. Repeat on a physical device before drawing performance conclusions.

### What remains for playtesting

- Use the short trial in the [product study](Product-Study.md). Separate spontaneous changes from choosing the replay button.

- Ask a child to choose a shape without naming the target. Observe whether the markers communicate where to tap.
- Watch whether the child recognizes their decoration at tea and finds the empty place.
- At the farm, observe whether children find the well and can tell a planted seed from a watered sprout. At a stove, watch for the second tap after the lid lifts.
- Offer another visit with no instructions. Record what they want to do twice.
- Test text size, touch targets and performance on a physical phone. Bangla dialogue, voiceover, full character rigs, additional interiors and full games in the new landmarks are outside this build.
