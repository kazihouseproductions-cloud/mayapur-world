# Mayapur World | After the Rain

Open this project with **Unity 6000.5.7f1**. Select **Assets/Game/After the Rain.unity**, press Play and click the Game view. The continuous 3D neighbourhood loads when play begins.

**Teach Sheela a trick.** In the lane, tap any three flowers on the water. The fish jumps first and Sheela’s boat copies the order. Tap one flower three times and watch who joins. When the boat lands, tap Kumira’s portrait beside your pattern. Look above the tea table. Tap the garland, then use the map to return to Sheela. The curved arrow plays your last complete pattern again. A new sequence can interrupt her reply.

[Character models, map and art checks](docs/Studio-Pass.md) · [Product study and family trial](docs/Product-Study.md) · [35 video notes with timecodes](docs/Playlist-Notes.md)

**Race Sheela** by tapping a paper boat in the lane. Tap the water during the race to send a wave behind your boat. Let her win a round, or try a different boat.

**Supper for four** opens from the yellow backpack. Choose the carrot icon and tap Chiku between the trees. Tap the seed crate, choose four patches, collect water from the well and water one seed. Chiku helps with the rest. Pick from both trees and harvest the four orange carrots. Choose **Nani’s** and tap the green house door. Tap the stove to cook, then again when the lid lifts. Tap the table four times. Serve seconds by tapping a seated friend with an extra meal. To replay, choose **Cook supper again** in the backpack.

Tap the gold door of the blue-roofed house, then tap the wooden staircase on the left. Walk across Sheela’s room or tap the stairs again to return. On the street, try the paper boats, cross the canal, spin the Mela wheel, or look for Chiku’s tree in Mayabon. Bring a pattern to Baagh’s green art house and carry your painted pot to Kumira’s tea party.

Tap to walk or interact. Drag anywhere for the joystick or use WASD or the arrows. Pinch or scroll to zoom. On the stationary map, tap a friend for a shortcut or close it to return to the same spot. The four friend visits share one walkable town. Four houses have cutaway interiors. Most other landmarks are outdoor models.

[Playthrough, build instructions and test plan](docs/Gameplay-Prototype.md) · [Five playtest passes](docs/Playtest-Review.md) · [Artwork and scale sources](docs/Art-Sources.md)

The river trick, farm, suppers, paper boats and tea party share one 3D town and save. The earlier greybox scene is still available separately and keeps its own progress.

## Earlier interaction prototype

The previous scene is still included in this branch.

1. Open this folder as a project in Unity Hub using the version above.
2. Open `Assets/InteractionPrototype/Interaction Prototype.unity`.
3. Press Play and click the Game view.

Touch and drag anywhere in the world to move. Tap nearby objects to interact. Mouse drag and click also work. Use WASD or the arrow keys to move, E to interact, R to reset and H for help.

Pinch, scroll, or use the +/- buttons to switch between the original close view, a front-facing overview of the larger world, and an above-cloud menu with **Continue** and **Settings**. Continue preserves the current play session.

Only in the older greybox scene, drag anywhere in the overview to move the visiting friend's portrait at twice walking speed. Look for Sheela at the pond, Baagh by Town Square and Chiku at the farm or Nani's table. Zoom in at any point to resume walking with the 3D player.

Tap Chiku near the first farm to start Supper at Nani's. Grow four vegetables, pick four fruits and cook four meals. Tap the table in Nani's green house once per meal. Chiku, Nani, Friend 1 and Friend 2 sit down when all four plates are filled.

See [the prototype guide](Assets/InteractionPrototype/README.md) for the scripts, camera stages, gameplay rules, and Inspector wiring. The camera orbits its focus during zooms. Soft procedural clouds close over the world for the menu and part on Continue. This is the second enabled scene. Earlier Mayapur assets and scenes are retained in their original folders.

Unity regenerates Library, Temp, Logs, UserSettings, and IDE files locally. These are not source files.
