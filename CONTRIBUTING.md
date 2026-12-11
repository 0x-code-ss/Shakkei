# Contributing to Shakkei

## Setup

See [INSTALLATION.md](INSTALLATION.md) for full Unity `6000.3.23f1` installation and project setup steps.

1. Fork this repo and clone your fork.
2. Open the repo root in **Unity `6000.3.23f1`** (do not upgrade the editor version).
3. Create a feature branch from `main`:
   ```bash
   git checkout -b feat/your-issue-name
   ```

## OpenCode Issue & PR Rules

- **Wait for the Discord announcement before claiming.** Comments made before an issue is announced on Discord will not be assigned.
- **Issue types:**
  - **FCFS (First-Come, First-Served):** Assigned to one contributor after discussion on the issue / Discord.
  - **Competitive:** Open to all contributors; top submissions are reviewed and merged in order.
- **Mandatory PR format:** The **very first line** of your Pull Request description must be:
  ```text
  Issue : #<Issue_Number>
  ```
  Follow `.github/pull_request_template.md` strictly so automated OpenCode scoring works.
- **One issue per PR.** Don't bundle unrelated edits or reformat untouched files.
- **Avoid editing `.unity` scenes unless the issue asks for it.** Most code issues belong in a new C# file under `Assets/scripts/Features/` (bootstrapped with `[RuntimeInitializeOnLoadMethod]`) or inside a pre-wired script under `Assets/scripts/Future/`. 3D modeling issues belong in their own folder under `Assets/Art/Props/`.
- **Don't run `Shakkei -> Rebuild Courtyard Scene`** unless you intentionally want to reset the scene from scratch, as it overwrites `.unity` files and generated prefabs.
- **Reuse the scene's existing `EventSystem`** (don't spawn a duplicate in `DontDestroyOnLoad` UIs) and rebind scene references on `SceneManager.sceneLoaded`.
- **URP shaders only.** Use `Universal Render Pipeline/Lit`, `Universal Render Pipeline/Particles/Unlit`, or Shader Graph for any new materials or particles.
- **Never commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `Build/`, or `UserSettings/`.**

## Before Opening Your PR

- Test in Play Mode in `Zone1_Courtyard` with zero Console errors.
- Verify core gameplay still works (tool switching `1/2/3`, watering/pruning, leaf sweeping, well refill, torii gate unlock).
- Make sure your PR starts with `Issue : #<Issue_Number>` and includes a screenshot or short clip.
