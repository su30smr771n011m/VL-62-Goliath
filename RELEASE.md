# VL-62 Goliath 1.0.1

For Nuclear Option 0.35.4 on Windows x64 with BepInEx 5.

## New in 1.0.1

- **No game files in the package.** 1.0.0 carried reshaped and repainted parts of the VL-49 and UH-90, and wing pylons that began as the pylon of the AB-4. All of them now come from the installed game: the mod reads them while the game runs, reshapes and repaints them in memory, and mixes their paint from our colours and the game's own sheets. The faction emblems come from the game too. The aircraft looks the same as before.
- The soot on damaged parts is drawn anew with brush strokes of our own.
- Racks and pods on Boscali Drab and Primeva Desert take their colour from that livery instead of navy or black.
- The four plain liveries are stored more cleanly. Primeva Black loses a faint green tint.
- The number plates on the gear doors can be read on the camouflage liveries too.
- NO HANDHOLD on the left of the middle intake is no longer mirrored.
- The source code is in the repository as normal files.

Nothing changed in how it flies and fights, and missions that use the VL-62 keep working.

## The aircraft

- Heavy transport and gunship in one. 29.6 m long, 28 m rotors, 31 t empty, up to 80 t at take-off.
- Two coaxial rotors with five blades each. Three engines with 23 MW together: 8.6 MW in the middle, 7.2 MW on each side. With the middle engine dead the other two still hold a hover at 43 t.
- Two pusher fans, worked by hand. About 425 km/h in level flight. The wing carries a good part of the weight at speed.
- Hold of 3.5 x 4.0 x 12 m with a rear ramp, for vehicles of up to 40 t.
- Two crew side by side, with new cockpit screens: map with terrain and radar returns, flight page, a stores page that shows every pylon and the load in the hold, fans, engines and a damage picture.

## Weapons and sensors

- **Chin gun:** 35 mm in a recoil-damped mount. It turns 110 degrees to each side. Three belts: a mix of explosive shells and sabots with 300 rounds, explosive shells with a proximity fuse with 300, armour piercing darts with 150. Shells burst by themselves after 5 km. With the wheels down it locks straight ahead.
- **Ten wing pylons,** from 2.5 t next to the body to 0.5 t at the tip. They only show when something hangs on them. Own racks include AGM-68 x4 and x6 and AGM-48 x8 and x16.
- **Optics and laser** under the nose. The laser marks up to four targets at up to 15 km.
- **Mast radar,** optional: aircraft at up to 100 km, tanks at about 25 km and ships at about 50 km with a clear line of sight, plus a passive radar locator.
- 192 flares in two side pods, jammer, warning for missiles all around.

## Handling

- Wheel brakes hold while you stand and let go when you use the fans or push the stick well forward.
- Flight Assist off gives direct law: the stick goes straight to rotor and tail, without limits. Trim stays.
- Wings, fins, engines, intakes and flare pods take damage on their own. Behind every hole there is an inside, and a wing or a rotor blade breaks where it was hit.

## Tested

The author has flown the versions leading up to this one since 23 December 2026 in the full game.

This exact build was checked offline in a separate copy of the game, version 0.35.4, without any other mod: it loads without errors, stands still with the brakes on and the collective up, starts rolling with the fans, stops by itself after 22 m, takes off with 42.7 t, holds a hover with every part intact, and the crew gets out. All eight liveries were compared with 1.0.0 from five sides each, and the damage from two. It also loads without a graphics card, as on a server. Nothing more was tried there.

Checked in earlier versions with the same flight code: speed run, turns, landing, crash, take-off at 69 t, damage and torn off wings, the gun against parked trucks, the laser on four targets, the AGM-68, AGM-48, AGR-18, IRM-S2 and dual Auger, dropping a vehicle, and all eight liveries.

## Known limits

- Multiplayer has not been tested. There is no version check on joining. Everyone needs the same version.
- Not tested either: sling loads, autohover, firing the ballistic missile, the nuclear loads and the Aryx MRM-S4.
- An AI pilot can fly it, but one hit something while landing at a city airbase.
- On soft ground a fully loaded aircraft can get stuck.
- T9K42, T9K45 and the Linebreakers do not fit into the hold.
- Liveries from the Workshop do not work on it.
