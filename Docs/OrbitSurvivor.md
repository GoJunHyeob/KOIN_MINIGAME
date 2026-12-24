# Orbit Survivor MVP

## Play

Open `Assets/Scenes/OrbitSurvivor.unity` and press Play. Tap or click anywhere, or press Space/Enter, to cycle through the inner, middle and outer orbits. Avoid meteors moving toward the BCSD planet. After a hit, use the same input to restart immediately.

## Rules and tuning

- Orbit radii: 2.1, 3.1 and 4.15 world units; a switch eases over 0.16 seconds.
- The marker moves counterclockwise. Its speed rises from 95 to 145 degrees per second over the first 100 seconds.
- Meteors enter radially from just inside the side edge of the portrait viewport. The first 15 seconds use single meteors, then paired and delayed patterns enter the rotation.
- Spawn interval drops from 1.55 to 0.63 seconds over 90 seconds. Meteor speed rises from 2.6 to 4.3 units per second over 100 seconds.
- Marker and meteor movement share the physics step. Collision checks the swept relative path, including while switching orbits.
- The scene uses a small instruction and restart hint. Score and full UI/UX are outside this MVP.

To change the balance, edit the constants and `SpawnPattern` in `OrbitSurvivorGame.cs`. The scene can be regenerated from **Tools > Orbit Survivor > Build MVP Scene**; this replaces the current scene contents and resets its build scene entry.

## Assets

The BCSD planet uses the existing cleaned sprite. The original BCSD sprite is retained alongside it. Existing ring, disc, nebula and material assets are reused. No new art or audio was added.
