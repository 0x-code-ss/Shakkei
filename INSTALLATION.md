# Installation & Setup Guide

Follow these steps to get **Shakkei** running locally in Unity.

## 1. Prerequisites

- **Git** (Git LFS is not required; all project assets are lightweight low-poly files).
- **Unity Hub** installed on Windows, macOS, or Linux.
- **Unity `6000.3.23f1` (Unity 6.3 LTS)** — install this exact version so `ProjectSettings/ProjectVersion.txt` does not change.
- A C# editor such as **VS Code** (with the C# Dev Kit / Unity extension) or **Visual Studio** / **Rider**.

### Installing Unity `6000.3.23f1`
1. Open **Unity Hub** -> **Installs** -> **Install Editor** -> **Archive** -> **Download Archive** (or install directly from the Unity Download Archive for `6000.3.23f1`).
2. Add your platform build support if needed (default desktop editor modules are enough for development).

## 2. Fork & Clone

```bash
git clone https://github.com/<your-username>/Shakkei.git
cd Shakkei
git remote add upstream https://github.com/opencodeiiita/Shakkei.git
```

## 3. Open in Unity

1. In **Unity Hub**, click **Add -> Add project from disk** and select the cloned `Shakkei` folder.
2. Confirm the Unity version column shows **`6000.3.23f1`**, then click the project to open it.
3. Wait for the initial import (URP, Input System `1.20.0`, and TextMeshPro packages are installed automatically from `Packages/manifest.json`).
4. Verify the **Console** window has zero red errors.

## 4. Run the Game

1. In the **Project** window, open `Assets/Scenes/Zone1_Courtyard.unity`.
2. Press the **Play** button at the top of the Editor.
3. Click inside the Game view to lock the mouse cursor. Press `Esc` to unlock the cursor, and left-click the Game view again to resume.
4. To test 100% courtyard completion and Torii Gate unlock quickly, select `CareManager` in the Hierarchy during Play Mode, open the `...` menu on `CareScoreManager`, and click **Debug: Complete All Tasks**.

## Troubleshooting

- **Pink/magenta materials:** Make sure any new material or particle system uses a URP shader (`Universal Render Pipeline/Lit` or `Universal Render Pipeline/Particles/Unlit`).
- **Input not working:** Confirm `Active Input Handling` is set to Input System Package (already configured in `ProjectSettings`).
- **Accidentally modified `.unity` scene:** Revert with `git checkout -- Assets/Scenes/` before committing unless your issue explicitly requires scene edits.
