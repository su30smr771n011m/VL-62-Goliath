# Building the VL-62

You need the .NET SDK 8 or later and an installed Nuclear Option with BepInEx 5.

```
dotnet build Goliath.csproj -c Release -p:GameDir="path to the Nuclear Option folder"
```

The result is `bin/VL62.Goliath.dll`. It goes next to the `.mesh`, `.tex`, `.txt` and `.bin` files of the release, in one folder inside `BepInEx/plugins`. The game's own libraries are only referenced, never copied.

## Where things are

| File | Purpose |
|---|---|
| `Plugin.cs` | Start, id and version, all hooks into the game |
| `Craft.cs` | Name, key, price and description |
| `Build.cs` | Puts the aircraft together from the VL-49, the UH-90 and our own shapes |
| `Files.cs` | Reads the files of this mod |
| `GameMesh.cs`, `Recipe.cs` | Read parts of the installed game from memory and reshape them |
| `Mixer.cs`, `Bc7.cs` | Mix the paint for those parts from our colours and the game's sheets, put the game's emblems on ours |
| `Paint.cs` | The eight liveries |
| `Stores.cs` | Mast radar, own racks, and the list of what each pylon takes |
| `Cannon.cs`, `Belt.cs`, `Follow.cs` | Chin gun, its belts, its limits, and the ball under the nose |
| `Brakes.cs`, `Fans.cs`, `Law.cs`, `Lever.cs` | Wheel brakes, push fans, direct law, collective |
| `Escape.cs` | Rotor blades that break off |
| `Panels.cs`, `Pages.cs`, `Ink.cs`, `Extra.cs` | Cockpit screens and the damage picture |

## How the parts of the game are used

No model or texture of the game is in this repository or in the release. `Build.Make` runs when the game has loaded its aircraft:

1. `Recipe.Read` looks up each game mesh by name in the prefabs of the VL-49, UH-90 and AB-4 and reads it back from the graphics card (`GameMesh.Read`). Number of points, triangles and one checksum over the texture coordinates have to match, or the VL-62 is not added.
2. It copies the triangles listed in `VL62.mesh`, moves them to their place and applies our changes: shifted points, turned normals, cut edges. Then it adds our own shapes.
3. `Mixer` waits until a livery is shown. It reads the game's sheet for the VL-49 or UH-90, takes how light or dark each point is, and puts our colour there. Stencils come back in our ink, the game's unit markings do not.

## File formats

Little endian throughout. A text is a uint16 length and UTF-8 bytes.

`VL62.mesh`: `VL6R`, int32 version.
- Game meshes: number (int32), then for each the aircraft (text, `*` for any), mesh name (text), points (int32), number of submeshes (byte) with their index counts (int32 each), checksum (float).
- Motions: number (int32), then twelve floats each: three axes and a position.
- Shapes: number (int32), then for each
  - name, material (text), and whether it uses the mesh's vertex colours (byte);
  - whole triangles of the game: number of groups (int32), each with mesh (uint16), submesh (byte), motion (uint16), number of runs (int32) and the runs (first and count, uint16 each);
  - changed points: number (int32), each with mesh, motion and point (uint16 each), a flag (byte), a shift and, if flagged, a new normal;
  - extra points: number (int32), each with flags (byte). 0: our own, with position, normal, texture coordinate and colour. 1: a point of the game. 2: a point on a triangle of the game, with two weights. Added to that, by flag: 4 a shift, 8 a normal, 16 a texture coordinate, 32 a colour;
  - triangles between the extra points: number and indices (int32).
- Collision hulls: number (int32), then name, number of points and indices, positions, indices.

`paint.bin`: `VLPT`, int32 version, int32 unpacked length, then a deflate stream: what to do with each point of the two game sheets (2048 x 2048 bytes each), stencils to turn round, retouched points for the four liveries that keep the game's own body paint, and where each emblem goes.

`.tex`: `VTEX`, width, height, number of mip levels, Unity texture format (uint16 each), then the raw data of all levels. `V_*` and `U_*` are our colours for the game's body and engine deck, without any detail; the rest are complete sheets of our own.
