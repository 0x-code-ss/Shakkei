<div align="center">

# 🌸 Shakkei (借景) ⛩️

**A cozy, first-person low-poly Japanese garden care game built in Unity 6.3 LTS (URP) for GeekHaven OpenCode.**

[![Unity](https://img.shields.io/badge/Unity-6000.3.23f1%20(6.3%20LTS)-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/releases/editor/archive)
[![Render Pipeline](https://img.shields.io/badge/URP-3D%20Low--Poly-2E8B57?style=for-the-badge)](https://unity.com/srp/universal-render-pipeline)
[![Language](https://img.shields.io/badge/C%23-Gameplay%20%26%20Systems-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![OpenCode](https://img.shields.io/badge/GeekHaven-OpenCode%20IIITA-E95420?style=for-the-badge&logo=github&logoColor=white)](https://github.com/opencodeiiita/Shakkei)

<br/>

![Shakkei Banner](docs/images/banner.png)

*Tend a tranquil Kyoto courtyard framed by distant mountains and a pagoda — sweep fallen leaves, prune and water growing plants, light stone lanterns, and restore the courtyard to unlock the northern torii gate.*

[🚀 Quick Start](#-quick-start) · [📸 Gameplay Preview](#-gameplay-preview) · [🎮 Controls](#-controls) · [🛠️ Installation Guide](INSTALLATION.md) · [🤝 Contributing](CONTRIBUTING.md)

</div>

---

## 🌿 About Shakkei

In traditional Japanese garden design, **Shakkei (借景)** means *"borrowed scenery"* — framing distant hills, trees, and architecture so the surrounding landscape becomes part of the garden itself.

In this game, you step into the shoes of a quiet caretaker tending a handcrafted low-poly Kyoto courtyard:
- 🧹 **Sweep** fallen autumn leaves scattered across stone pathways and moss beds.
- ✂️ **Prune** overgrown bonsai, bamboo, and sakura saplings as they progress through growth stages.
- 💧 **Water** thirsty plants and refill your watering can (`5` charges) at the stone well.
- 🏮 **Light** stone *tōrō* lanterns to bring warmth to the courtyard.
- ⛩️ **Restore** the courtyard to 100% to unlock the northern red torii gate.

---

## 📸 Gameplay Preview

<div align="center">

![Kyoto Courtyard Gameplay](docs/images/courtyard.png)

*Kyoto Courtyard — stone well plaza, bonsai & bamboo grove, zen sand alcove, and northern torii gate*

</div>

---

## ✨ What's Already Built

- 🚶 **First-Person Controller** with smooth movement, sprinting, jumping, mouse look, and modular input-blocking hooks (`SetInputBlocked`).
- 🧰 **3-Tool Care Loop** — Broom, Pruning Shears, and Watering Can (with tank capacity & well refill) plus dynamic tool-hold sway.
- 🌱 **Multi-Stage Plants & Neglect Loop** — 12 courtyard plants across 3 visual stages (`Sapling → Young → Mature`) that gradually need care until the courtyard reaches 100%.
- 📋 **Live Care HUD & Hold-to-Interact** — Context prompts, hold progress bar, tool slot bar, and real-time completion tracking.
- 🔌 **Zero-Conflict Extension Hooks (`Assets/scripts/Future/`)** — Pre-wired scene connectors so contributors can build new features cleanly without editing `.unity` scene files.

---

## 🚀 Quick Start

> 📖 For detailed setup instructions, Unity Hub troubleshooting, and Git tips, read **[INSTALLATION.md](INSTALLATION.md)**.

### Requirements
- **Unity `6000.3.23f1` (Unity 6.3 LTS)** — install this exact version from the **Archive** tab in Unity Hub so `ProjectVersion.txt` stays unchanged.
- Universal Render Pipeline (URP), Input System (`1.20.0`), and TextMeshPro (automatically resolved via `Packages/manifest.json`).

### Run Locally
1. **Clone the repository** and open the root folder in Unity Hub using **`6000.3.23f1`**.
   ```bash
   git clone https://github.com/opencodeiiita/Shakkei.git
   ```
2. Wait for Unity to import assets and compile scripts.
3. Open `Assets/Scenes/Zone1_Courtyard.unity` and press **▶ Play**.
4. Press `Esc` in the Editor to unlock your cursor at any time.

### ⚡ Developer Testing Tips
- **Test courtyard completion instantly:** During Play Mode in `Zone1_Courtyard`, select `CareManager` in the Hierarchy, click the `⋮` menu on `CareScoreManager`, and choose **Debug: Complete All Tasks**.
- **Neglect timer:** Healthy plants slowly dry out or grow back after `75–135s` of neglect until the courtyard reaches `100%`.

---

## 🎮 Controls

| Action | Input |
| :--- | :--- |
| 🚶 Move | `W` `A` `S` `D` |
| 👀 Look Around | `Mouse` |
| 🏃 Sprint / Jump | `Shift` / `Space` |
| 🧰 Switch Tool | `1` `2` `3`, Numpad `1–3`, `Q`, `Tab`, or `Mouse Scroll` |
| 🌿 Sweep / Prune / Water / Refill / Light Lantern | Hold `E` |
| ⛩️ Interact with Unlocked Torii Gate *(at 100%)* | Press `E` |
| 🔓 Unlock Cursor *(Unity Editor)* | `Esc` |

---

## 🗺️ Courtyard Scene

- **🏯 `Zone1_Courtyard.unity`** — Stone well plaza, west moss & bamboo grove, east sakura & zen sand alcove, 8 leaf piles, 12 multi-stage plants, 4 stone lanterns, watering can refill loop, and the northern red torii gate framed by distant mountains and a pagoda.

---

## 📁 Project Structure

```text
Assets/
├── Art/
│   ├── Courtyard/          # Low-poly environment, hand & tool meshes + textures
│   ├── Fonts/              # Lora Regular & Bold
│   └── *.fbx               # 3D models for plants (3 stages), trees, lanterns, torii
├── Editor/
│   └── ShakkeiWorldBuilder.cs  # Menu: Shakkei -> Rebuild Courtyard Scene
├── Materials/              # URP Lit materials
├── Prefab/                 # Held tool prefabs
├── Scenes/                 # Zone1_Courtyard.unity
├── Tools/                  # ToolData ScriptableObjects
└── scripts/
    ├── *.cs                # Core player, tool, interaction, task, and HUD systems
    └── Future/             # Pre-wired scene extension hooks for new gameplay systems
```

---

## 🏗️ Architecture Highlights

- **`IInteractable` / `InteractableBase`** — `PlayerInteractor` raycasts from the camera against all layers except `Player` and `Ignore Raycast`, supporting both instant and hold-to-complete actions.
- **`IGardenTask` / `CareScoreManager`** — Every `IGardenTask` in the active scene is discovered automatically on `Start()` and reflected in the HUD checklist and completion percentage.
- **`PlayerToolHolder` / `FirstPersonController`** — Expose `SetInputBlocked(string source, bool blocked)` and tool lifecycle events so new UI, camera, and gameplay features plug in cleanly without editing `.unity` scenes.

---

## 🤝 Contributing & OpenCode Rules

We welcome contributions across **C# Gameplay/Systems** and **Low-Poly 3D Modeling**!

1. 📖 Read **[CONTRIBUTING.md](CONTRIBUTING.md)** and **[INSTALLATION.md](INSTALLATION.md)** before starting.
2. 💬 Wait for issues to be **announced on Discord** before claiming an `FCFS` issue. `Competitive` issues are open to everyone.
3. ⚠️ **Mandatory PR Format:** Every Pull Request description **must start on line 1** with:
   ```text
   Issue : #<Issue_Number>
   ```
   *(PRs missing this exact first line cannot be awarded OpenCode points.)*
4. 🚫 Avoid editing `.unity` scene files unless your issue explicitly requires it — use the hooks in `Assets/scripts/Future/` or `[RuntimeInitializeOnLoadMethod]`.
5. 🌟 Check out **[CONTRIBUTORS.md](CONTRIBUTORS.md)** for the full list of garden caretakers!

<div align="center">
  <sub>Built with 🌿 for GeekHaven OpenCode — IIIT Allahabad</sub>
</div>
