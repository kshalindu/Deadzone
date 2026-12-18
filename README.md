# DEADZONE

A mobile-first, wave-survival FPS prototype built with Unity.

## Prototype scope
- First-person camera and procedural weapon/arms viewmodel
- Four weapon slots: assault rifle, shotgun, pulse rifle and rocket launcher
- Wave-based zombie survival with chase and melee attacks
- Mobile touch controls plus keyboard/mouse controls for editor testing
- Health, ammo, wave and score HUD

This first playable prototype uses procedural placeholder geometry and scripted motion. It does not yet contain licensed third-party character models, authored skeletal animations, voice acting, or AAA art assets.

## Build
The GitHub Actions workflow uses GameCI to build an Android APK. Add a valid Unity license secret named `UNITY_LICENSE` in repository Actions secrets before running it. The build runner also needs Android Build Support.

Open with the Unity version in `ProjectSettings/ProjectVersion.txt`. Main scene: `Assets/Scenes/Main.unity`.
