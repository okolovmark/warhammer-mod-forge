---
name: wh3-models
description: "Models, textures, animations and pictures for a WARHAMMER III mod without a 3D program: reading and building rigid_model_v2, wsmodel, materials, variant mesh definitions, skeletons and attachment points, DDS textures, unit cards and rendered pictures with the forge. Use when a mod changes how something looks."
---

# Models

`./forge shot vanilla <unit or model files> out.png` shows a model from four sides, no game needed; Read the picture.
`--view yaw,pitch` gives one side. Look at every part before you use it, and at every result after.

## What refers to what

    unit_variants -> variants -> variantmeshes/variantmeshdefinitions/<name>.variantmeshdefinition -> .wsmodel or .rigid_model_v2
    land_units.engine -> battlefield_engines.model -> warscape_animated_lod -> .wsmodel
    .wsmodel -> geometry (.rigid_model_v2) + one material per lod and part -> .xml.material -> textures (.dds)

- **`.variantmeshdefinition`**: XML of slots. Each slot takes one of its meshes at random. All meshes of a body share its skeleton, so a
  new part rigged to the same skeleton is one more slot: **no merging, one small text file per combination**. This is the cheap way for
  men, mounts and flyers.
- **An engine** takes one model: parts must be merged into one `.rigid_model_v2` per combination. Guns can be riders instead.
- **`.wsmodel`** lets one geometry wear other materials: a recolour costs a texture, not a model.

## In code

`Rmv2.Parse(bytes)` gives lods -> meshes -> vertices (position, normal, uv, up to four bones) and triangles. `Dds.Decode` and `Dds.Bc1`
read and write textures: base colour and material map are BC1 sRGB (dxgi 72), normals are DXT5. `Img` holds pictures, `Rast.Draw`
renders. `Anim.Head` reads the bones of an `.anim`.

## Rules

- A mesh is bound to the skeleton its file names. A bone index past its end tears the model or crashes: the `model` rule finds it.
- Vertex format and material belong together: 0 rigid, 3 `weighted2`, 4 `weighted4`.
- Every lod needs its materials. Four lods are usual; the last has range 10000.
- **Attachment points are bones of the `.anim` in the tech folder** (`battlefield_engines.tech_folder`, `variants.tech_folder`), not of
  the skeleton. A rider on a point that is not there is found by the `unit` rule.
- Metal has a bright base colour, because it is the colour of the reflection: a texture that looks too light is right.
- Unit cards are 60x130 PNG. Take the size of the vanilla pictures in the same folder: the `image` rule compares.
- Models stay uncompressed in the pack, textures are compressed. The forge does that.
- **Only the game's own models and what the user made or may use.** Never a model from somebody's mod.

`shot` shows shape and colour. Movement, light, smoke and recoil are for the play test.
