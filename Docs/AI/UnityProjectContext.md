# Unity project context

- Unity 6000.3.25f1, URP 2D, Input System 1.20.0.
- The active and only build scene is `Assets/Scenes/OrbitSurvivor.unity`.
- Gameplay is in `Assets/OrbitSurvivor/Runtime/OrbitSurvivorGame.cs`. It uses the default `Assembly-CSharp` assembly and explicit scene references.
- `Assets/OrbitSurvivor/Editor/OrbitSurvivorSceneBuilder.cs` rebuilds the scene through **Tools > Orbit Survivor > Build MVP Scene**.
- The preserved BCSD sprites, ring, disc, nebula and sprite material live in `Assets/OrbitSurvivor/Art`.
- This is a portrait 9:16, single touch MVP with three orbit lanes, radial meteors, rising difficulty, collision and immediate restart. No score, save system or production UI is implemented.
- The previous Gravity Relay scene, scripts, prefab, audio placeholders and documentation were removed. Its uncommitted scene version was backed up to `UserSettings/GravityRelay-user-backup.unity` before deletion.
- The scene builder completed in Unity batch mode and script compilation succeeded. In Editor Play Mode the viewport rendered at 1080x1920, frames advanced, Space changed lanes, a forced meteor overlap triggered collision, and Restart cleared the dead state. The Console reported no game errors. Physical touch input still requires device verification.
