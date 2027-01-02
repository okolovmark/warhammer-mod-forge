# Models of our own: what the game wants from a machine

- **An own hull on the Steam Tank's skeleton drives, turns its wheels and shoots.** One mesh, every vertex on one bone (format 3,
  `weighted2`), wsmodel, a copy of the vanilla material with own textures. (dwarf-tank-trial, seen in game, 9.0.4)
- **The game's world is the mirror of our pictures.** `forge shot` and every tool that takes x to the right shows a model mirrored: letters
  come out reversed in the game. `..left..` bones lie at x below 0 in the mesh. (seen in game)
- A skeleton's `animroot` is turned half round: a mesh point (x, y, z) is (-x, y, -z) there. The last frames of a one-pose `.anim` are 12
  bytes of place and 8 of turn for every bone; `.bone_inv_trans_mats` holds version, count and the inverse of each bone as four rows of
  three. So mounting points (`ap_...`) can be moved. (vanilla files; moved ones seen in game)
- Vertex, format 3: place as four half floats, two bones, two weights, normal, uv, then dP/dv, then dP/du, colour. An index has 16 bits: more
  than 65,535 vertices need a second mesh. (vanilla files, seen in game)
- Textures: base colour and material map BC1 sRGB (red = metal, green = roughness), normal DXT5 with x in alpha, y in green, red full.
  Vanilla steel has a roughness of about 0.7: at 0.55 a hull in the shade looks black. (vanilla files, seen in game)
- **The muzzle effect belongs to the movement, not to the gun**: `.anm.meta` holds `FIRE_POS` and `EFFECT`. A clattergun on the
  movements of the Steam Tank's turret blows steam. (seen in game)
- A set of movements is a row of `battle_animations_table` and a `.bin`: version 4, 3, name, two empty texts, skeleton, locomotion graph, an
  empty text, then slots (id, blend, weight, bits, a byte, references of anim, meta, sound). Riders fire with the slots 1556-1558, 1569, 1571,
  2104-2106, engines on the ground with 11. **The game does not read a loose `.bin` of a mod**, though vanilla has them: it wants an
  `animations/database/battle/bin/<name>.animpack` (count, then name, size and bytes of each). Without its movements a rider stays silent.
  (loose file: seen in game; the pack: as a working Workshop mod has it)
- **`num_men` of a tank is the number of its guns that ride.** A man too many, or a rider without movements, stands about as half a soldier
  of the Empire. The variant of the unit itself is `dummy_variant`. (seen in game; a working Workshop mod has it so)
- One shot is one `FIRE_POS` mark in the `.anm.meta`, up to `shots_per_volley`. The Ratling Gun has 18 of them in a movement, so a gun that
  fires a stream needs a movement of its own. (vanilla files)
- **A gun that never pauses** has its shots spread evenly over the whole movement and a `base_reload_time` near 0. Vanilla's Goblin-Hewer has 0 and 38 shots in
  a movement; the Ratling Gun reloads 5 s but its movement lasts 6. A reload time longer than the movement is a pause one sees. (vanilla files; ours not seen in
  game yet)
- The guns of the infantry (`hu3\dwf\dwf_props`) are models without bones (vertex format 0). The drakegun and the torpedo look along +x with +y up; the
  grudge-raker lies 33 degrees askew in the x-z plane with -z up. The torpedo sits in the muzzle of the drakegun. (vanilla files)
- **An animation of version 8 is cut into pieces of at most 64 frames.** 71 frames in one piece crashed the game twice while a battle loaded.
  Vanilla: 63 frames at most in one piece, two pieces from 65. (1,268 vanilla files; seen in game). The rule `moves` finds it.
- A crash dump holds the stack: the name of the file being read stands there as plain text, and the exception's registers often hold the
  numbers it died on. So was the 64 found. (`%APPDATA%\The Creative Assembly\Warhammer3\crash_report\*.mdmp`)
- **A flame is a beam or a stream, and the two are fired differently.** The fire of Irondrakes, Warpfire Throwers and the Brimstone Gun is a beam: a `launch_fx`
  with infinite life, one shot (`shots_per_volley` 1) with `burst_size` 4, and `is_beam_launch_burst` puts it out when the burst is over. Fired as 19 single shots
  without that column, every one of them stayed burning where the tank had stood. (seen in game, 9.0.4; the rule `beam` finds it). **A rider cannot fire a beam at all**: as one shot
  with a burst of 19 and `is_beam_launch_burst` its fire still hung in the air behind the tank. Vanilla fires its 11 beams from the unit itself only (men, a
  Gyrocopter, a monster), never from a row of `battle_entity_stats`. (seen in game; vanilla data) A mount that fires the unit's own weapon did the same in a mod (two flames out of the arms of a steam suit stayed in the air, 2027-01-01), though Boneripper and one Necrofex Colossus have a beam: why is open. The Flame Cannon and the
  Iron Daemon spray a stream: many shots, each with its own `trail_fx`, 0.2 s apart. The Iron Daemon's is vanilla's only flame thrower on a rider.
- **The wreck of an engine is two models**: `battlefield_engines.destruction_animation` names a row of `warscape_animated` whose lod row is the `..._destruct` model,
  with an `.anim` and a `.meta` (fire, noise) of the same name beside it; `destroyed_model` is what stays. The Steam Tank's `.anim` is a single still, so any
  still model does. Wrecks have vertex format 0, the skeleton name `building`, and vertices around a pivot that stands in the material header at byte 548. (vanilla files; our wreck seen in game)
- **The round portrait of a machine is a composite scene** (`main_units.porthole_composite_scene`, a `.csc` under `composite_scene/porthole`); empty for men. The Steam
  Tank's shows the Empire's tank whatever model the unit has (seen in game). The file is binary, and its texts stand last, each with its length before it and its number after, so a
  model or animation of another name can be put in. `dwarf_grudge_thrower_porthole_01.csc` is the simplest: one model, one movement, one camera (place and quaternion as floats, it
  looks along +z). (vanilla files; our tank stands in its portrait so: seen in game, 2026-12-31)
- **A figure larger than its skeleton** needs no movements of its own: `variants.scale` makes body, bones and weapons larger together. Vanilla's K'daai Fireborn stand at 2 without a `low_poly_filename`,
  infantry at 0.95. With `min_tracking_ratio` 0.5 to `max_tracking_ratio` 1.6 (`battle_entities`) the walk is played slower or faster to fit the speed: at 1.55 times the size a Dwarf's own pace would be
  about 43, and 30 is 0.7 of it. (vanilla data; our steam suits are made so and walk well in the game, 2027-01-01)
- **The body of a Dwarf** hangs on `humanoid03`: 75 bones, 1.42 m to the head's bone and helmet, right is x above 0, forward is z above 0, the feet at y 0. `.bone_inv_trans_mats` holds after version and count twelve floats a
  bone, the inverse as four rows of three. Weapons hang on `be_prop_0` (two hands, guns), `be_prop_1` (one hand) and `be_prop_2` (shield), which only the movements put in place: a still picture has to lay them there itself.
  Models of the near levels weigh four bones (vertex format 4), the far ones two (format 3, `..._weighted2_...`): one of format 3 on all levels has the same material number (65) and the same 75 attachments. (vanilla files)
- A mesh whose plates hang on one bone each does not bend, which is right for a machine and wrong for cloth. (the tank, seen in the game)
- **Where a shot starts is a mark of the movement**, `FIRE_POS` in the `.anm.meta`: time, then the place in the space of the model, in the skeleton's own size. A figure with a `variants.scale` has it scaled with it: the
  Medusa at 2.25 has her marks at her unscaled head. So a gun can sit anywhere on a body, and a volley can leave both arms in turn. (vanilla files)
- **An `EFFECT` mark** holds after the effect's name 8 bytes, a place, a turn (quaternion), the number of the bone it hangs on (-1 none) and a scale; place and turn are beside that bone. The muzzle flashes look along their own y. (vanilla files)
- **Who shoots needs these slots** in his set of movements, beside those of a fighter: 1547-1549 aim low, level and high, 1550-1552 from aiming to standing, 1553-1555 the other way, 1556-1558 fire, 1564 and 1448 stand between volleys, 1569-1571 fire
  once more. So a set for fighters becomes one for shooters. Slot 2 keeps the second axe in the left hand. (Irondrakes, Slayer Pirates and Stormfiends compared; ours shoot and fight in the game, 2027-01-01)
- **The Stormfiends (`wh3_dlc29_skv_mon_stormfiend_...`) are vanilla's men with guns for hands**: ratling cannons with 42 marks in a volley, two flames with `projectile_number` 2 and a pair of marks for each part of the burst, two launchers with two shots.
  A drakegun with `projectile_number` 2 is a flame out of each arm in the same way. (vanilla data)
- `Anim.Frames` reads where every bone is in every frame of a movement (version 8), and `World` puts them together: so a model of ours can be drawn in the middle of a vanilla blow before anybody starts the game.
  Slayers leap in most of their attacks, up to 1.5 m; `axs_attack_04`, `dual_axe_attack_03` and `axe_attack_01` keep a foot on the ground. (measured over all Dwarf attacks)
- **A mount of one's own** (`mounts`: movements, entity, variant) takes its riders on points of a tech file: the skeleton with one bone more for every point, hung on any bone, turned half round as a whole (vanilla's of men too), three frames, and
  the inverses beside it. The mount's row of `variants` names the folder. It stands `scale` times `mount_scale` large (dragons 1.15 times 0.87), its riders have their own `scale`. Boneripper, Ghurk and the Necrofex Colossus are
  mounts with the shape of a man, and Boneripper fires from his arms with the slots of a man who shoots. (vanilla files; seen in game 2027-01-01)
- **The game takes the first 32 points of a machine.** Points are the bones of the tech file behind those of its skeleton. Whoever rides on the 33rd or a later one is not there, without a word: of 43 on a Thunderbarge the three
  guns on points 30 to 32 were seen, the eleven behind them were not. Vanilla's Thunderbarge has the most, 29; bones are not limited so (a Doomwheel has 84). Where a machine comes in several shapes each gets a folder of its
  own with the points it needs, and a name of its own for its `.wsmodel`; the file of points lies there under that name and under that of the geometry. The rule `rider` finds it. (seen in game 2027-01-01, before and after)
- **A rider of the type `turret`** (`battle_entities`, that of the Steam Tank) turns to its target by itself, 270 degrees at 60 a second; one of the type `artillery` has 45. **Only on a battlefield engine** (`land_units.engine`): on a mount vanilla has 714 riders, 697 of the type
  `man`, 17 `giant`, none of these two, and our guns of the type `turret` on Gyrobombers were seen and never fired. The rule `rider` finds it. (vanilla data; seen in game 2027-01-01)
- **A gun that rides on a mount** is made from `wh3_dlc25_dwf_veh_thunderbarge_cannon_left` (personality, entity, stats, movements). Its movements need slot 2057 (stands) and one for each way it fires: 2104 to 2106 ahead low, level, high; 2107 to 2109 left; 2110 to 2112 right; 2113 ahead, a little down; 2114 down or behind.
  Most of vanilla's have 2057, 2105, 2108, 2111, 2114. In each the gun itself is turned (a rifleman at the rail of the Thunderbarge 22 to 32 degrees), and `FIRE_POS` is where the rider has the muzzle. In those marks x is less on the left. (vanilla files; ours fire on Gyrocopters and Gyrobombers, seen in game 2027-01-01)
- **Arc and ammunition that the player sees belong to the unit**: `land_units.primary_missile_weapon` and `primary_ammo`. With riders that have weapons of their own and an empty weapon of the unit (Rotting Prometheans) nothing is shown. The Skycutter has the weapon of its shooters there. The mount fires that weapon too when its movements
  have slots for it (1448, 1548, 1557, 1564, 1570; the Necrofex Colossus), so a Gyrocopter as a mount needs a set without them. (vanilla data; the empty one seen in game)
- **What a set of movements shows all the time** is the `.anm.meta` of its slot 2: `EFFECT` marks from 0 to 0 on a bone, beside `DOCK_EQPT_...`, which keep weapons in the hands. The hammer of the Runelord has `wh2_dlc17_weapon_lightning` there, on
  `be_prop_1`; the shock gauntlets of the Stormfiends have `wh3_dlc29_unit_stormfiends_shock_gauntlets`. Version 11 of the mark has 7 bytes between name and place, version 12 has 8. (vanilla files; ours not seen in the game yet)
- **Weapons of vanilla about the point they hang on**, in metres of a Dwarf: x runs along the handle to the head, and the handle goes **through the point itself** (y 0, z 0, from x -0.30 on); an axe strikes to -z; a shield looks to +y and
  stands on +z, its grip at y -0.05. In two hands the upper one glides up to x 0.70 before a blow: a larger hand needs the head of the hammer beyond it. (vanilla files)
- **Models without bones have their vertices about their own middle**, and what lies between that and the point is the pivot at byte 548 of the material header: add it, or the handle of an axe seems to lie 11 cm beside the hand (it did, and so
  the first axe of the suits was held by nobody). 8,322 of 13,359 such meshes have one, none of those with bones. `forge shot` adds it. (vanilla files)
- **No movement closes the fingers.** The battle lays the pose of a hand over it: the marks `RHAND_POSE` and `LHAND_POSE` of the set's slot 2 name one by its number from slot 416 on (0 relaxed, 1 flat, 3 the grip, 6 the one of the weapon). A
  picture of our own has to do the same (`Drill.Grip`), and the portrait beside a unit, which plays a movement alone, wants the fingers closed in its model. (vanilla files; the count from 416 is a guess that fits)
- **How far the joints of a man turn in the Dwarfs' movements** (90 of 100 frames; stand / walk and run / blow): foot against shin nods -24..11 / -26..28 / -33..40 degrees, thigh against hip -39..-9 / -52..15 / -68..4, knee 7..48 / 10..99 / 15..103,
  chest against waist -3..23 / -5..13 / -14..33 and turns 15 / 16 / 34, hand against forearm nods -70..-12 / -88..4 / -92..23. A stiff plate has to end before its joint by as much, or it goes into the next one: boots with a shaft and skirts at
  the hips did, and the user saw it. (measured over 167 movements)
- **The bone `shoulder_pad_...` is no place for a large plate**: against the chest it goes up to 20 cm inwards and turns by 110 degrees in a blow. `clav_...`, the collar bone, moves less, but still
  parts plate and chest. The shoulder joint itself goes 8 cm to and fro in a stand and 10 to 30 in a blow. So a stiff suit wants its shoulders **on the bone of the chest** (`spine_2`), as hoods that are open below and wider than the arm by those 8 cm, and with a gap between them and the
  chest: a hood that begins inside it looks as if it went through it, though nothing moves (the user saw it at once).
  The joint lies 37 cm from the middle at 1.55 times the size: a chest wider than that there swallows the arms. (measured over 167 movements)
- **A vanilla model can be changed without a 3D program, vertex by vertex**: read the mesh heads, vertices and indices of its `rigid_model_v2`, leave out or add triangles, write the counts and offsets anew (mesh head: size at 4, start of the vertices 8, their number 12,
  start of the indices 16, their number 20; head of a level: meshes, bytes of vertices, bytes of indices, start). Bones, weights and materials stay as they are; the `wsmodel` beside it is vanilla's with another `<geometry>`. Triangles that hang together by the places of
  their vertices are the pieces a thing was built of (a shield, a bomb); by the vertices alone they are the patches of its texture. A round hole is a convex shape taken out of each triangle it touches, by the triangle's own plane, in every level of detail.
  (Thunderbarge without shields and with ports in her planks, `mods/golden-age-of-the-dwarfs/art/Hull.cs`; seen in the game, 2027-01-01)
- The points of a machine (`tech_folder` in `variants`) are looked for under the name of its first model: a hull under a new name needs its file of points under that name too. (vanilla files; done so, its riders are there: seen in game 2027-01-01)
- **A Dwarf to stand in a hatch has no movements made for it**: `hu3_dlc25_zeppelin01_crew_rifle_cupola` sits askew, the captain of the Thunderbarge (`hu3_dlc25_zeppelin01_crew_captain`) stands at a steering wheel with both hands on it, and whatever else a man holds hangs there in its place, the Dwarf on the Anvil of Doom (`hu3_th1_wb_...`) sits and brings its glow along. His own set from foot stands upright. Beside a hull of the Steam Tank's size (engine scale 0.85) a man of scale 1 is 1.18 as large. (drawn, 2027-01-02; not seen in the game yet)
- `DOCK_EQPT_...` marks count the equipment from 1: 1 is `be_prop_0`, 2 `be_prop_1`, 3 `be_prop_2`, 4 `be_prop_3`. (marks of five sets beside drawn poses)
- **A new piece can wear a baked texture sheet** if it takes the place of an old one there; shadows of its neighbours are baked in, so it wants a clean strip. (the cupola of `golden-age-of-the-dwarfs`, `art/Hatch.cs`)
