# Mayapur World • Character and town modelling

## Check it in play

Open **After the Rain** in Unity 6000.5.7f1 or launch the Windows player. The scene builds at runtime. A previous save can start elsewhere. Use the map to visit Sheela to get back to the pond.

| Stop | What to look for |
| --- | --- |
| Two Front Doors | Compare Sheela with the door and the visiting friend. Check the smooth jade roof, balcony flowers, hanging bells, water edge and three distinct pads. Tap any three flowers. |
| Town | Follow the yellow backpack to the green-edged visitor portrait. The star marks the suggested visit. The carrot opens the garden. The X or the visitor returns to the current position. Movement stays disabled. |
| Mayabon | Cross the bamboo bridge. The little bridge and patterned tree on the map identify this clearing. |
| Baagh | Watch the brush move with his paw as you paint. Look for the small smile on the opposite cheek from the nose. |
| Kumira | Look for the inviting arm, gold crown, long snout and flower garland across her garden gate. |
| Kitchen garden and supper | Pick Chiku on the map for Mayabon or the carrot for the farm. If Chiku has joined the farm or supper, he can be away from the forest. Tap Nani’s portrait, walk through the green door, cook and serve the four guests. |

## Editable meshes

`Tools/model_cast.py` builds the four friends and the two directions of the visitor. The optional Blender studio file has separate named collections, colour attributes and a camera. The two visitor objects are alternative poses. The file is a modelling source with pivot groups. Animation is driven by the Unity code.

The eye line and neck in `FriendModel.cs` correspond to the authored profiles in hundredths of the height of Sheela. Rig parts 0–7 represent the outfit, two legs, two arms, optional tail, head and eyes. The tilted head turns with the camera basis. A visitor direction change swaps poses. Chiku’s beak and Kumira’s snout stay on their authored sides. The brush position is sampled from Baagh’s hand. When changing his reach, update `BrushGrip` with the mitten centre relative to the right arm pivot.

`Tools/build_town.py` owns the three supper locals in their standing and seated versions. It also contains the original house extraction, supplementary porch details, garden models and the smaller map pieces. Attach exterior details to their shell batch so the rooms stay clear when the roof comes off. Add navigation shapes separately when a prop should block the visitor.

### Town study in Blender

`Tools/inspect_town.py` opens the exported world in two Blender scenes. **Streets** contains the actual street batches and five cameras. The four interiors, upstairs and loose supper models have separate hidden collections. Hide the matching shell before revealing an interior. Reveal individual loose props one at a time because those templates share an origin. **Miniatures** contains the reduced town props with the Little Town image packed into the camera background. This Blender file is an editable static study. Runtime effects, paint projection, lighting, moving props and the HUD live in Unity. For reproducible changes, edit the generator and build the exports again.

## Map and light

The zoomed-out map still uses the original 1672 × 941 Little Town illustration. In the opening frame the game photographs the miniature mesh and each portrait into cached textures. The miniature layer is invisible to the walking camera. Its projection uses the town's horizontal and depth scales of 5.6 and 10.5. The ratio determines the tilt. The interactive map is stationary, with illustrative footprints and six visit targets. The new trees, paddies, ducklings and stalls on the map are decorative.

`TownOverview.cs` separates overlapping tap areas and draws the same positions used by the input handler. The visitor takes priority. `Stage.shader` combines the paint, sky fill, warm light and baked contact shadows. The offline baker computes per-vertex ambient shading, then projects the outdoor geometry onto one 2048 × 2048 single-channel texture. Rebuild the lighting after changing geometry. Raw exports also work without the ground map. Android uses the bake and contact shadows, bypassing the live shadow map to keep jagged edges off faces.

## Rebuild the models

The ready-to-run project contains all mesh data. Only rebuilding the town requires the original external house study. Run from the project root with Blender 4.3 and .NET SDK 9 on the path. Choose an empty output directory outside Assets for raw exports.

```powershell
$raw = "../Mayapur-Raw"
blender --background --factory-startup --python-exit-code 1 -P Tools/model_cast.py -- "$raw/Actors" "../Mayapur Cast.blend"
blender --factory-startup -b "path/to/Mayapur-friends.blend" --python-exit-code 1 -P Tools/build_town.py -- "$raw/World"
dotnet run -c Release --project Tools/SoftLight -- "$raw" Assets/Game
blender --background --factory-startup --python-exit-code 1 -P Tools/inspect_town.py -- Assets/Game "../Mayapur Town.blend"
```

Run the final command against the original unlit files each time. Keep the raw folder and the Unity output separate. The baker preserves the existing vertex format. The town payload adds a size and a one-channel ground texture at the end of the compressed stream.

## Review route

Launch the Windows player with `-mayapurTest "D:/Temp/MayapurStudio" -tryStudio` and a separate log path. This uses only the automated save. It captures a posed lineup, each location, the stationary map at four player positions, the garden and the kitchen. It checks that each character has separate moving parts, tests tap separation and walks through Nani’s door. The longer [gameplay routes](Gameplay-Prototype.md) cover object interactions and persistence. Visual judgement and child playtesting remain separate from these automated checks.
