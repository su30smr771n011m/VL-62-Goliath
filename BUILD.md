# Building the VL-62

You need the .NET SDK 8 or later and an installed Nuclear Option with BepInEx 5.

```
dotnet build Goliath.csproj -c Release -p:GameDir="path to the Nuclear Option folder"
```

The result is `bin/VL62.Goliath.dll`. It goes next to the `.mesh`, `.tex` and `.txt` files of the release, in one folder inside `BepInEx/plugins`. The game's own libraries are only referenced, never copied.

## Where things are

| File | Purpose |
|---|---|
| `Plugin.cs` | Start, id and version, all hooks into the game |
| `Craft.cs` | Name, key, price and description |
| `Build.cs` | Puts the aircraft together from the VL-49, the UH-90 and our own shapes |
| `Files.cs` | Reads the `.mesh` and `.tex` files |
| `Stores.cs` | Mast radar, own racks, and the list of what each pylon takes |
| `Cannon.cs`, `Belt.cs`, `Follow.cs` | Chin gun, its belts, its limits, and the ball under the nose |
| `Brakes.cs`, `Fans.cs`, `Law.cs`, `Lever.cs` | Wheel brakes, push fans, direct law, collective |
| `Escape.cs` | Rotor blades that break off |
| `Panels.cs`, `Pages.cs`, `Ink.cs`, `Extra.cs` | Cockpit screens and the damage picture |
| `Paint.cs` | The eight liveries |

## File formats

`.mesh`, little endian: `VL6B`, number of shapes, number of collision hulls (int32). A shape is its name and material (uint16 length and text each), number of vertices and indices (int32), then positions, normals, texture coordinates, colours (4 bytes) and indices. A hull is its name, vertex and index count, positions and indices.

`.tex`: `VTEX`, width, height, number of mip levels, Unity texture format (uint16 each), then the raw data of all levels.
