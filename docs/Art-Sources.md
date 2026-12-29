# Environment and character sources

The playable world uses 3D meshes. The stationary overview layers a Unity capture of miniature scenery and portraits over the supplied Little Town picture. The lane, yard and tea paintings are visual references. The Mayabon painting supplies colour to the crown, bark and ground of the modelled forest.

| Reference | In the playable world |
| --- | --- |
| `Art/lane.png` from Paper Boats | Blender study cottages with a smooth jade dome, periwinkle roof, fruit trees, garden planters and a watering can. Animated boats sail on a shallow pool. |
| `Art/forest.png` from Mayabon | Bamboo bridge, lotus pond, broad canopy, branched trunk, looped vines, fireflies and a path around the roots. Vertex alpha selects a surface. The shader maps the original canopy pattern onto the curved crown in world coordinates, so it stays attached while the camera turns. |
| `Art/yard.png` from Baagh Painting Pots | Green house with a cream arched door, diamond windows, clay vessels and a workbench. |
| `Art/tea.png` from Kumira One More Place | Pink gate, fountain, patterned trees and shrubs, cushions, tea set and the visitor’s gift. |
| `Art/town.png` from 15-little-town.png | Original map with a modelled miniature layer. The centre points of the bridges, blocks, houses, dock and fair are traced onto a 5.6 by 10.5 unit grid per artwork pixel. Depth and walkable spaces are inferred from this single view. |

The Unity project ships with the exported meshes. The original scale study is left untouched.

- `Tools/model_cast.py` builds Sheela, Chiku, Baagh, Kumira and both visitor poses from profiles and tapered curves in Blender. The profile shapes follow the group and individual character references. The previous `Tools/export_friends.py` is retained for the first study only.
- `Tools/SoftLight` shades the export in a separate build step. Sky visibility affects the vertex colours, while a single R8 texture stores the soft ground shadows from the streets and trees.
- `Tools/build_town.py` exports both house exteriors and planting from the study, plus new modelled scenery, furniture, four ground floor interiors, Sheela’s upstairs, Mela, canal bridges, market, Sampan, palace, crops, navigation shapes and camera volumes. Dimensions are authored in the east, south, up coordinate system. Unity receives east, up, north.
- The simple shading, lighting and directional shadow choices are intended for the prototype. The meshes use vertex colours and the forest surface reference. The real-time game will differ from the paintings in lighting, detail and layout.

## Reference preparation history

The notes below describe how the clean references were prepared for the earlier illustrated build. They are kept for production history.

## lane.png

Source — 06-Paper-Boats.png

Make an exact clean background plate for this 16:9 horizontal game frame. Only inpaint over the items specifically listed below. Preserve the complete original canvas, lens, crop, composition, layout, materials, surface microtexture, lighting, dappled highlights, warm pastel hues, and every other item exactly. Keep the empty walking surface clean. Do not add text, signs, watermarks, decorative objects, people, animals or user interface. The deliverable is a beautiful high quality 3D environment for a children's game, with no actors. Remove all FIVE tiny characters and their shadows from the street. Remove all THREE paper boats including shadows and reflections. The rain puddle MUST remain a long reflective shallow puddle of water in EXACTLY the original position and size, with gentle ripples. Retain the left house's SMOOTH plain green domed roofs both levels without any stripes, cream trim, peach walls, and the entire purple two storey house and golden door, trees, flowers, their shadows, stone stream, veg beds and watering can. Do not change the big shapes in any way.

## yard.png

Source — 02-Baagh-Painting-Pots.png

Make an exact clean background plate for this 16:9 horizontal game frame. Only inpaint over the items specifically listed below. Preserve the complete original canvas, lens, crop, composition, layout, materials, surface microtexture, lighting, dappled highlights, warm pastel hues, and every other item exactly. Keep the empty walking surface clean. Do not add text, signs, watermarks, decorative objects, people, animals or user interface. The deliverable is a beautiful high quality 3D environment for a children's game, with no actors. Remove both characters (tiger and otter), their shadows and the brush. Also remove the central pot on the little round stand, the little wooden stand itself, and both little paint bowls in front of the stand. Retain the single painted pot with the red hibiscus flower growing on the LEFT, the big green door, house trim, pots against the wall and garden. Just the clean soft sandy courtyard with gentle sunlight at center, free for characters and props.

## tea.png

Source — 04-Kumira-One-More-Place.png

Make an exact clean background plate for this 16:9 horizontal game frame. Only inpaint over the items specifically listed below. Preserve the complete original canvas, lens, crop, composition, layout, materials, surface microtexture, lighting, dappled highlights, warm pastel hues, and every other item exactly. Keep the empty walking surface clean. Do not add text, signs, watermarks, decorative objects, people, animals or user interface. The deliverable is a beautiful high quality 3D environment for a children's game, with no actors. Remove both characters (green princess and otter), the upright coral cushion being rolled by the otter, and their shadows. KEEP the small round tea table, all tableware incl four place settings, teapot, cookie plate AND the remaining THREE flat cushions on the sand by the table (one pink behind the table, one lilac in front left and one yellow in front right), precisely as they are. Keep the jackfruit tree, bushes, pink wall and fountain intact.

## forest.png

Source — 09-mayabon.png

Make an exact clean background plate for this 16:9 horizontal game frame. Only inpaint over the items specifically listed below. Preserve the complete original canvas, lens, crop, composition, layout, materials, surface microtexture, lighting, dappled highlights, warm pastel hues, and every other item exactly. Keep the empty walking surface clean. Do not add text, signs, watermarks, decorative objects, people, animals or user interface. The deliverable is a beautiful high quality 3D environment for a children's game, with no actors. Remove the one small brown character with the yellow backpack and its cast shadow from the bamboo bridge. Fill its position with bridge planks in the same perspective, spacing and lighting. Leave the entire span of the bridge, water, signature broad tree with leaf markings, forest path and woodland exactly in place, no change at all outside the tiny character area.

## Actors

The original studio study `Around-Mayapur/Mayapur-friends.blend` supplies the posed models. The export script converts surface masks to vertex colours, splits the visitor into moving parts and builds a forward view for walking. The checked-in meshes are sufficient for Unity. See the gameplay notes for regeneration.

## Supper for four

The garden, growing carrots, fruit, cooking pot, table, chairs, Nani and the two additional dinner guests are prototype models built with the existing mesh helpers in `Tools/build_town.py`. They use the town’s vertex-colour material. The garden uses the small field west of Chiku’s lab. Nani’s kitchen uses the green house at map point (1051, 408), enlarged to give the table and stove walkable clearances. Its interior and the three guest designs are proposals for playtesting. Chiku uses his original model.
