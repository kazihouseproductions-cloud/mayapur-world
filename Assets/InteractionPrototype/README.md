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
| R | Reset the player, inventory, crops, supplies, doors and supper quest |

## Android playtest

In Unity 6000.5.7f1, open **File → Build Profiles**, select **Mayapur Android Playtest**, switch to it and choose **Build**. The APK runs in landscape on ARM64 phones with Android 8.0 or later. It appears on the phone as **Mayapur World** and opens beside Chiku at Farm 1. Its package ID is `com.ogopogostudios.mayapurworld.prototype`.

Use Android Build Support with its SDK, NDK and OpenJDK. This profile targets Android API 36 and uses Android SDK CMake 3.22.1.

## What is in the scene

- A **120 x 108 unit world** (previously 34 x 28), with roads, a river, bridges, trees, a pond, town blocks, a palace and a boat-school blockout. These new landmarks are simple geometry; the original three houses contain the playable interiors and residents.
- Three houses. The **green house has only its right-side door**; the former front doorway is sealed.
- The **blue house has two stories**, with fourteen physical steps and an upper landing. Walk up or down without a transition or teleport. Upstairs hides while downstairs so the lower room stays visible.
- **Four supper guests.** Chiku is beside the first farm. Nani lives in the green house, Friend 1 in the peach house, and Friend 2 upstairs in the blue house.
- Two farm beds, each with **six independent planting slots in a 3×2 grid**. Walk onto a bed to reach every slot. The nearest slot has a pale outline.
- A seed box, a water source, two fruit trees, and a stove in each house.
- A small backpack in place of the tray. Five colored pocket markers show which item types are present; the HUD shows the exact counts.

## Supper at Nani's

1. **Tap Chiku** beside the first farm to accept the supper invitation.
2. Collect four seeds and four units of water. Tap four empty slots to plant, then tap each again to water. After four seconds, tap each yellow crop to harvest one vegetable.
3. Pick four fruits. Tap any stove to load **one vegetable and one fruit**. After three seconds, **tap again to take out the cooked meal**. Cook four meals in total.
4. Enter **Nani's green house through the right-side door**. Tap the dining table once per meal. Each tap takes one meal from the backpack and fills one plate. You can make several trips.
5. On the fourth delivery, Chiku, Nani, Friend 1 and Friend 2 sit down together. Further taps leave the backpack alone. Reset starts the quest again.

The local supper checkpoint remembers the invitation, meals already served and cooked meals in the backpack. Garden plots, stove contents and raw ingredients use the original session-only states.

E still performs the same action on the nearest reachable object, with the nearest planting slot outlined.

Each inventory type holds **six units**. Seeds and water sources display six pickups each; trees display three fruits each. An emptied source refills after **8 seconds**. These short timings are for testing the loop.

A finished meal waits on the stove until the backpack has room. Full inventory also leaves pickups or ready crops in the world. Talking to a guest gives a hint. The table accepts the meals.

Tap any visible part of a tree, supply, crop slot, stove, guest or supper table. Move closer if it is out of reach. A drag starts the floating joystick and releasing hides it. A second finger can tap while the first drags. The inventory strip, Reset and Help stay available alongside keyboard controls.

## Three camera stages

| Stage | Camera and behavior |
| --- | --- |
| 1 — Close | The 45-degree camera follows the 3D player at 3 units per second. Zooming in shows the actors at the positions they occupied on the map. |
| 2 — Map | The 30-degree camera frames the village with an 18-degree field of view. A single round bubble marks each character. When two characters meet, their bubbles sit side by side. The same drag or movement keys take Player up to 6 units per second. Walls and stairs still work. |
| 3 — Clouds | Camera rises while soft clouds close from the screen edges toward the centre, then opens **Continue** and **Settings**. World timers pause. |

**Continue** returns to Player without resetting position, inventory, crops, cooking or residents. **Settings** toggles smooth/instant camera motion and place labels; Back returns to the menu. Settings last for this Play session. Reset/R remains a development shortcut during gameplay.

One pinch changes one stage. Lift both fingers before pinching again. A second finger can still tap an object while the first moves the circular joystick; a deliberate change in the distance between them starts a pinch. During transitions and the cloud menu, player movement and interactions are blocked. The camera continues to animate with unscaled time while the world is paused.

## Prototype scripts

| Script | Responsibility |
| --- | --- |
| PlayerController.cs | Movement, reach checks, direct world taps, E/R/H input, compact prompts |
| SimpleTouchControls.cs | Circular floating joystick, tap/drag/pinch distinction, finger tracking, mouse/scroll/zoom keys, Reset / ? controls |
| SimpleInventory.cs | Five counters, capacity, AddOne/SpendOne, backpack markers, small inventory strip |
| SimpleInteractable.cs | Doors, planting slots, pickups and cooking. Sends guest and supper table taps to SupperQuest. |
| SupperQuest.cs | Chiku's invitation, the four deliveries, seated guests and the local supper checkpoint. |
| HouseInterior.cs | Hide roof and camera-facing walls; reveal the upper floor as the player climbs |
| CameraFollow.cs | Three camera presets, focus-based orbit and zoom, map framing, cloud coverage, labels, pause/restore world time |
| MapCharacterStickers.cs | Draws the four portraits at their actors' positions, separates overlapping pins and restores each 3D model during zoom-in. |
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
    Guest    -> start the invitation or remind the player
    Table    -> SpendOne(Meal), fill one plate; the fourth plate brings everyone to supper

Inventory.Refresh -> show a pocket marker when its count is above zero
```

Touch controls are a plain C# helper owned by PlayerController, not a scene generator. Touch -> camera ray -> visible Tap Root cubes -> reach check -> the same Interact(inventory) used by E. Rendering bounds make the visual fruit and crop cubes tappable even though they have no physics colliders. A visible wall blocks tapping; a hidden cutaway wall does not. Physical wall collisions remain unchanged.

## Inspector setup

- **Player / Simple Inventory:** five Slots with Item, Pocket Marker, Color, and Count. Capacity Per Item defaults to 6.
- **Player / Player Controller:** View Camera, movement values, and Interactables array. Register any duplicated interactive object here.
- **Each Simple Interactable / Tap Root:** the visual group that responds to a tap. Use the individual object for a door, and the containing group for a stove station, resident, tree, supply, or planting slot. Floating text labels are excluded.
- **Farm plot / Slot / Plot n slot n:** Type = Plant. Assign Planted Seed, Watered Soil, Crop Cube, crop materials, and Selection Marker. Its soil collider is a trigger so the bed is walkable.
- **Seed box or Water source / Collect here; Fruit tree / Trunk:** assign Pickup Cubes. Refill Seconds begins when the source is empty.
- **Supper guests:** Each resident cube has type Friend, a name and a reference to the same SupperQuest. Chiku gives the invitation.
- **Green house / Furniture / Nani's supper:** SupperQuest holds four place settings. Each pairs a guest's home cubes with their seated cubes and one serving. The table has type SupperTable and its Tap Root covers the tabletop and all four places.
- **House / Stove station / Stove:** assign the Cooked Meal result cube, Ingredients In Stove group, and Cook Seconds.
- **House root:** the trigger box defines the interior. Walls And Roof contains only renderers to hide; their wall colliders remain active. Inside Labels contains the stove and resident labels.
- **Blue house / House Interior:** Upper Floor Visuals contains upper-floor renderers. Reveal Height is 2.15; the upper floor is at local Y = 2.8. Visibility changes do not remove floor collisions.
- **Blue house / Stairs:** fourteen ordinary cubes, 0.2 units high per step. Player's CharacterController Step Offset is 0.26. No stair movement script is needed.
- **Green house / Side door:** separate Door interactable; three right-wall pieces form its opening.
- **Main Camera / Camera Follow:** Player, World Center, Clouds, Local Labels and Map Labels are assigned in the scene. Map Angles and Cloud Angles set each view. Map Field Of View defaults to 18 degrees; increase it for stronger perspective. Map Size sets the minimum half-height at the map center; Cloud Size sets the cloud view's minimum orthographic size. World Size controls automatic map framing. Transition Seconds defaults to 0.9.
- **Main Camera / Map Character Stickers.** Each entry links a portrait to its 3D actor. Player is first. Sheela stands on the south bank of the pond and Baagh beside the road at Town Square. Chiku uses the existing farm and supper models, so his pin follows the invitation through to supper.
- **Cloud curtain / Cloud Curtain:** assigned to Main Camera's Clouds field. Starts inactive. CameraFollow controls Cover and keeps the curtain active until it has fully cleared on return to gameplay. No mesh or image asset is required.
- **World expansion:** ordinary editable road, building, tree and water objects. World edge colliders replace the smaller old boundaries.

The round joystick uses two tiny procedural textures created once in memory, then released when the controller is destroyed. No image asset is needed. Input decisions stay in SimpleTouchControls; CameraControls only lays out/draws buttons and routes completed UI taps to camera/menu actions.

CameraFollow fits the map by moving the camera back until all eight corners of World Size fit. During a transition it calculates **position = focus - forward x distance**, so rotation stays centred on the focus instead of swinging away while the camera slides along a straight line. Zoom grows proportionally; the focus moves toward the map centre as space opens up. The two lenses match at the focus distance before blending. Stage 2 ends with Unity's normal perspective camera; stage 1 restores the original orthographic shot. Clipping distance grows for portrait screens so the far side stays visible.

CloudCurtain creates one small feathered texture in memory and reuses it for two layers of overlapping puffs. Continue parts them toward the screen edges; entering the menu reverses that reveal. This follows the movement in the opening of the supplied video using basic procedural shapes. CameraFollow draws the curtain before CameraControls, so menu buttons remain visible and usable. The texture is released when the component is destroyed.

After updating scripts, **wait for compilation before reopening the saved scene**. This preserves newly added Inspector references.

### Portrait art

Sheela, Baagh and Chiku use shoulder-up crops from the [Mayapur character bible](https://docs.google.com/presentation/d/1RPSlUncTJEd-Ux2Wk7CeCkK5cS8JBD0ASHhE1isVxzI/edit). Their poses, orientation, proportions, outlines, eyes, costumes and colors carry through to the badges.

Player uses a new visiting-friend concept for this playtest, a brown river otter with a teal shirt and a backpack strap, raising a mitten in greeting. The close-view player is the original 3D backpack greybox. The [full-body visitor artwork](../../docs/art/Visiting%20Friend.png) is the source for the portrait in the camera's Inspector.

Keep hands as single rounded mittens or paddles, with smooth ends and no individual digits or nails. The mouth and nose occupy opposite sides of the face. In the visiting friend's greeting, the smile sits on the viewer's left cheek and the nose sits on the outer edge of the viewer's right snout. Preserve that separation in head turns and dialogue. Keep Baagh's nose on his right snout bump, Chiku's orange beak at the side of his head, and Sheela's lower body round. Use the original orientation and proportions when cropping a portrait.
