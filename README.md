# Mayapur World - interaction prototype

Unity **6000.5.7f1**. Working branch: **interaction-prototype**.

1. Open this folder as a project in Unity Hub using the version above.
2. Open `Assets/InteractionPrototype/Interaction Prototype.unity`.
3. Press Play and click the Game view.

Touch and drag anywhere in the world to move; tap nearby objects to interact. Mouse drag and click also work. Keyboard: WASD/arrows to move, E to interact, R to reset, H for help.

Pinch, scroll, or use the +/- buttons to switch between the original close view, a front-facing overview of the larger world, and an above-cloud menu with **Continue** and **Settings**. Continue preserves the current play session.

The greybox neighborhood includes three houses, a walkable upstairs in the blue house, twelve planting slots, fruit collection, inventory, cooking, and six residents to feed. Cooking uses a separate load, cook, and collect sequence.

See [the prototype guide](Assets/InteractionPrototype/README.md) for the eight scripts, camera stages, gameplay rules, and Inspector wiring. The camera orbits its focus during zooms; soft procedural clouds close over the world for the menu and part on Continue. This is also the enabled build scene. Earlier Mayapur assets and scenes are retained in their original folders.

Unity regenerates Library, Temp, Logs, UserSettings, and IDE files locally; these are not source files.
