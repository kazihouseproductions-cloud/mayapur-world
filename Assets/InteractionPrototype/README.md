# Player neighborhood interaction prototype

Open **Interaction Prototype.unity**, press Play, and click the Game view.

| Control | Action |
| --- | --- |
| Touch and drag anywhere in the world | A joystick appears where the drag began; release to stop and hide it. Mouse dragging works too. |
| Tap an object | Interact with that specific object when within reach; no Interact button |
| Pinch / mouse wheel / + and - buttons | Move one step through Close, Map, and Clouds. Pinch fingers together or scroll down to zoom out. |
| Keyboard - / = | Zoom out / in |
| Reset / ? | Reset the prototype / toggle help without a keyboard |
| WASD / arrows | Move relative to the current camera |
| E | Use the nearest reachable object or outlined planting slot |
| H | Show or hide the short instructions |
| R | Reset the player, inventory, crops, supplies, doors, and residents |

## What is in the scene

- A **120 x 108 unit world** (previously 34 x 28), with roads, a river, bridges, trees, a pond, town blocks, a palace and a boat-school blockout. These new landmarks are simple geometry; the original three houses contain the playable interiors and residents.
- Three houses. The **green house has only its right-side door**; the former front doorway is sealed.
- The **blue house has two stories**, with fourteen physical steps and an upper landing. Walk up or down without a transition or teleport. Upstairs hides while downstairs so the lower room stays visible.
- **Two residents per house**, named Friend 1–6 as placeholders. Friend 2 is upstairs in the blue house. Give each a cooked meal; the meal leaves the backpack and food appears on their plate.
- Two farm beds, each with **six independent planting slots in a 3×2 grid**. Walk onto a bed to reach every slot. The nearest slot has a pale outline.
- A seed box, a water source, two fruit trees, and a stove in each house.
- A small backpack in place of the tray. Five colored pocket markers show which item types are present; the HUD shows the exact counts.

## Play the loop

1. Move near **SEEDS** or **WATER**, then tap the supply to collect one unit.
2. Walk to a farm slot. Tap it to plant **one seed**; tap again to use **one water**.
3. The slot shows a seed cube, then blue watered soil and a growing crop. After **4 seconds**, the crop turns yellow. Tap it to harvest **one vegetable**.
4. Pick fruit from a tree. Tap a stove to put **1 Vegetable + 1 Fruit** into it. The ingredient cubes appear on the stove. After **3 seconds**, a finished meal appears. **Tap again to take it out** and add it to the backpack.
5. Walk up to a resident and tap them to give **one Meal**. They thank you and their plate shows food.

E still performs the same action on the nearest reachable object, with the nearest planting slot outlined.

Each inventory type holds **six units**. Seeds and water sources display six pickups each; trees display three fruits each. An emptied source refills after **8 seconds**. These short timings are for testing the loop.

Missing ingredients leave the target unchanged. Taps during cooking consume nothing. A finished meal waits on its stove until collected; a full backpack leaves it there. Full inventory also leaves pickups or ready crops in the world. Each resident can receive another meal if you return with more. R clears their received-food state and every stove.

Tap any visible part of a tree, supply, crop slot, stove, or resident. Move closer if it is out of reach. A short tap interacts; dragging beyond the small threshold starts movement instead. The joystick has no fixed home and disappears on release. A second finger can tap while the first drags. Reset, Help and the inventory strip do not start a joystick. Keyboard controls remain available.

## Three camera stages

| Stage | Camera and behavior |
| --- | --- |
| 1 — Close | Original 45-degree diagonal view, orthographic size 7.3. Follows Player. |
| 2 — Map | Front-facing perspective view, 30-degree downward angle and a gentle 18-degree field of view. The far side narrows slightly. Frames the full world and fits narrow screens automatically. |
| 3 — Clouds | Camera rises while soft clouds close from the screen edges toward the centre, then opens **Continue** and **Settings**. World timers pause. |

**Continue** returns to Player without resetting position, inventory, crops, cooking or residents. **Settings** toggles smooth/instant camera motion and place labels; Back returns to the menu. Settings last for this Play session. Reset/R remains a development shortcut during gameplay.

One pinch changes one stage. Lift both fingers before pinching again. A second finger can still tap an object while the first moves the circular joystick; a deliberate change in the distance between them starts a pinch. During transitions and the cloud menu, player movement and interactions are blocked. The camera continues to animate with unscaled time while the world is paused.

## Eight scripts

| Script | Responsibility |
| --- | --- |
| PlayerController.cs | Movement, reach checks, direct world taps, E/R/H input, compact prompts |
| SimpleTouchControls.cs | Circular floating joystick, tap/drag/pinch distinction, finger tracking, mouse/scroll/zoom keys, Reset / ? controls |
| SimpleInventory.cs | Five counters, capacity, AddOne/SpendOne, backpack markers, small inventory strip |
| SimpleInteractable.cs | Door, one planting slot, supply/tree, stove, or resident behavior |
| HouseInterior.cs | Hide roof and camera-facing walls; reveal the upper floor as the player climbs |
| CameraFollow.cs | Three camera presets, focus-based orbit and zoom, map framing, cloud coverage, labels, pause/restore world time |
| CameraControls.cs | Zoom buttons, cloud menu and settings layout/drawing; receives UI taps from SimpleTouchControls |
| CloudCurtain.cs | Draw two layers of soft procedural clouds before the menu; Cover 0 is clear and Cover 1 hides the world |

A farm bed is six ordinary **Plant** interactables. Each owns its seed, water, crop, timer, and selection outline. There is no separate farm manager.

```text
E -> nearest SimpleInteractable.Interact(inventory)
    Supply   -> AddOne(item), remove one source cube
    Plant    -> SpendOne(Seed) -> Planted
             -> SpendOne(Water) -> Growing -> Ready
             -> AddOne(Vegetable) -> Empty
    Stove    -> Empty: consume Vegetable + Fruit, show inputs -> Cooking
             -> after 3 seconds: show cooked meal -> Ready
             -> next tap: AddOne(Meal), hide meal -> Empty
    Friend   -> SpendOne(Meal), show received food

Inventory.Refresh -> show a pocket marker when its count is above zero
```

Touch controls are a plain C# helper owned by PlayerController, not a scene generator. Touch -> camera ray -> visible Tap Root cubes -> reach check -> the same Interact(inventory) used by E. Rendering bounds make the visual fruit and crop cubes tappable even though they have no physics colliders. A visible wall blocks tapping; a hidden cutaway wall does not. Physical wall collisions remain unchanged.

## Inspector setup

- **Player / Simple Inventory:** five Slots with Item, Pocket Marker, Color, and Count. Capacity Per Item defaults to 6.
- **Player / Player Controller:** View Camera, movement values, and Interactables array. Register any duplicated interactive object here.
- **Each Simple Interactable / Tap Root:** the visual group that responds to a tap. Use the individual object for a door, and the containing group for a stove station, resident, tree, supply, or planting slot. Floating text labels are excluded.
- **Farm plot / Slot / Plot n slot n:** Type = Plant. Assign Planted Seed, Watered Soil, Crop Cube, crop materials, and Selection Marker. Its soil collider is a trigger so the bed is walkable.
- **Seed box or Water source / Collect here; Fruit tree / Trunk:** assign Pickup Cubes. Refill Seconds begins when the source is empty.
- **House / Residents / Friend / Friend:** Type = Friend. Set Friend Name and Received Food Cube.
- **House / Stove station / Stove:** assign the Cooked Meal result cube, Ingredients In Stove group, and Cook Seconds.
- **House root:** the trigger box defines the interior. Walls And Roof contains only renderers to hide; their wall colliders remain active. Inside Labels contains the stove and resident labels.
- **Blue house / House Interior:** Upper Floor Visuals contains upper-floor renderers. Reveal Height is 2.15; the upper floor is at local Y = 2.8. Visibility changes do not remove floor collisions.
- **Blue house / Stairs:** fourteen ordinary cubes, 0.2 units high per step. Player's CharacterController Step Offset is 0.26. No stair movement script is needed.
- **Green house / Side door:** separate Door interactable; three right-wall pieces form its opening.
- **Main Camera / Camera Follow:** Player, World Center, Clouds, Local Labels and Map Labels are assigned in the scene. Map Angles and Cloud Angles set each view. Map Field Of View defaults to 18 degrees; increase it for stronger perspective. Map Size sets the minimum half-height at the map center; Cloud Size sets the cloud view's minimum orthographic size. World Size controls automatic map framing. Transition Seconds defaults to 0.9.
- **Cloud curtain / Cloud Curtain:** assigned to Main Camera's Clouds field. Starts inactive. CameraFollow controls Cover and keeps the curtain active until it has fully cleared on return to gameplay. No mesh or image asset is required.
- **World expansion:** ordinary editable road, building, tree and water objects. World edge colliders replace the smaller old boundaries.

The round joystick uses two tiny procedural textures created once in memory, then released when the controller is destroyed. No image asset is needed. Input decisions stay in SimpleTouchControls; CameraControls only lays out/draws buttons and routes completed UI taps to camera/menu actions.

CameraFollow fits the map by moving the camera back until all eight corners of World Size fit. During a transition it calculates **position = focus - forward x distance**, so rotation stays centred on the focus instead of swinging away while the camera slides along a straight line. Zoom grows proportionally; the focus moves toward the map centre as space opens up. The two lenses match at the focus distance before blending. Stage 2 ends with Unity's normal perspective camera; stage 1 restores the original orthographic shot. Clipping distance grows for portrait screens so the far side stays visible.

CloudCurtain creates one small feathered texture in memory and reuses it for two layers of overlapping puffs. Continue parts them toward the screen edges; entering the menu reverses that reveal. This follows the movement in the opening of the supplied video using basic procedural shapes. CameraFollow draws the curtain before CameraControls, so menu buttons remain visible and usable. The texture is released when the component is destroyed.

After updating scripts, **wait for compilation before reopening the saved scene**. This preserves newly added Inspector references.

Everything uses simple shapes, plain materials, and labels. No imported art or animation is required.
