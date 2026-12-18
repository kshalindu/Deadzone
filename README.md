# DEADZONE

A mobile-first, wave-survival FPS prototype built with Unity.

## Prototype features
- First-person camera with mobile touch-look and movement
- Procedural FPS arms with bob, recoil and reload pose
- Assault rifle, shotgun, pulse rifle and rocket launcher slots
- Wave-based infected survival, pursuit and melee attacks
- Health, ammo, score and wave HUD
- Keyboard/mouse support for editor testing

This is an early playable prototype using procedural placeholder geometry and scripted motion. It does not yet contain third-party realistic character/weapon assets, authored skeletal animations, sound design, or AAA art. Those can be integrated in later passes.

## Android build
The workflow is in `.github/workflows/unity-android.yml` and is manually triggered from the Actions tab.

For Unity Personal, GameCI needs a one-time activated Unity license file and the Unity account credentials stored as repository Actions secrets:
- `UNITY_LICENSE`: full contents of the `.ulf` license file
- `UNITY_EMAIL`: Unity account email
- `UNITY_PASSWORD`: Unity account password

Unity Personal activation requires Unity Hub on a computer. In Unity Hub, sign in, open Preferences/Settings → Licenses, choose Add → Get a free Personal license, then copy the generated `.ulf` file into the `UNITY_LICENSE` secret. GameCI's activation guide: https://game.ci/docs/github/activation/

After adding the secrets, open Actions → DEADZONE Android APK → Run workflow. Download the `DEADZONE-Android-APK` artifact from the completed run.

Open the project with Unity `6000.0.32f1`. Main scene: `Assets/Scenes/Main.unity`.
