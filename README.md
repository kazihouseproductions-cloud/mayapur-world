# Mayapur World - interaction prototype

Unity **6000.5.7f1**. Working branch: **interaction-prototype**.

1. Open this folder as a project in Unity Hub using the version above.
2. Open `Assets/InteractionPrototype/Interaction Prototype.unity`.
3. Press Play and click the Game view.

Touch and drag anywhere in the world to move; tap nearby objects to interact. Mouse drag and click also work. Keyboard: WASD/arrows to move, E to interact, R to reset, H for help.

Pinch, scroll, or use the +/- buttons to switch between the original close view, a front-facing overview of the larger world, and an above-cloud menu with **Continue** and **Settings**. Continue preserves the current play session.

In the overview, drag anywhere to move the visiting friend's portrait at twice walking speed. Look for Sheela at the pond, Baagh by Town Square and Chiku at the farm or Nani's table. Zoom in at any point to resume walking with the 3D player.

Tap Chiku near the first farm to start Supper at Nani's. Grow four vegetables, pick four fruits and cook four meals. Tap the table in Nani's green house once per meal. Chiku, Nani, Friend 1 and Friend 2 sit down when all four plates are filled.

See [the prototype guide](Assets/InteractionPrototype/README.md) for the scripts, camera stages, gameplay rules, and Inspector wiring. The camera orbits its focus during zooms; soft procedural clouds close over the world for the menu and part on Continue. This is also the enabled build scene. Earlier Mayapur assets and scenes are retained in their original folders.

Unity regenerates Library, Temp, Logs, UserSettings, and IDE files locally; these are not source files.
