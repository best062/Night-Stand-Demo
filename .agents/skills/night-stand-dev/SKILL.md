---
name: night-stand-dev
description: >-
  Project-specific development skill for Night Stand (VORCEN STUDIOS) in Unity 6 URP.
  Use when designing, coding, refactoring, debugging, or polishing gameplay systems,
  anomalies, vehicles, NPCs, item inspection/orbit, Thai/English UI, night atmosphere,
  audio, or full-game production milestones targeting Gamescom Asia x TGS 2027.
---

# Night Stand — Project Development Skill

## 1. Project Identity & Direction

- **Studio:** VORCEN STUDIOS
- **Project Root:** `D:\Unity\262\Final262CDF`
- **Game Concept:** **Night Stand** — First-person anomaly-detection horror/thriller inspired by *That's Not My Neighbor* and *Xeno Feels*. The player works as a night-shift village security guard (**18:00–06:00**), inspecting approaching vehicles, drivers, documents, and surroundings to distinguish real residents from Anomalies before opening the gate.
- **Production Pivot:** This project is no longer an academic GI262 submission. Treat all implementation, refactoring, and polish as evolving the demo (incorporating playtest/reviewer feedback) into a **full commercial and showcase release** targeted for completion **before Gamescom Asia x Thailand Game Show (TGS) 2027** in Thailand.

## 2. Verified Technical Stack & Project Layout

- **Engine:** Unity `6000.6.6f1` (Unity 6)
- **Render Pipeline:** Universal Render Pipeline (URP `17.6.0` — `com.unity.render-pipelines.universal`)
- **Input:** New Input System `1.20.0` (`Assets/InputSystem_Actions.inputactions`). Never introduce legacy `UnityEngine.Input` APIs.
- **UI & Fonts:** uGUI `2.6.0` + TextMeshPro (`TMPro.TextMeshProUGUI`) using `Sarabun-Regular SDF` for Thai text rendering.
- **Project Structure:** Keep all game scripts, scenes, prefabs, ScriptableObjects, and art/audio assets inside `Assets/_Project/` (current active scene: `Assets/_Project/Scenes/GreyboxTestScene.unity`). Never place game code or assets in template directories (`Assets/Scenes/`, `Assets/TutorialInfo/`).
- **Tooling Caveat:** `Final262CDF.sln` and `Assembly-CSharp.csproj` may be out of date and omit scripts under `Assets/_Project/`. Inspect `Assets/_Project/` directly rather than trusting `.csproj` file lists, and regenerate project files via Unity External Tools when needed.

## 3. Core Systems & Architectural Invariants

- **Data-Driven Vehicle–Driver Binding (Critical Rule):** Drivers/NPCs must be bound to vehicles via data rather than loosely coupled scene scripts. Every vehicle spawns with a driver by default; a driverless or mismatched driver/vehicle state is permitted **only** when explicitly spawned as an Anomaly condition.
- **Core Systems & Data Structures:**
  - **Vehicle Spawning & Traffic:** `Queue` for the incoming vehicle spawn queue; `Array` / data configs for vehicle variants.
  - **Resident Verification Database:** `Dictionary` / `Hash` lookups for resident records, license plates, and ID verification.
  - **Dialogue:** `Tree`-based NPC dialogue branching.
  - **Equipment & Inspection:** `List` for guard equipment (flashlight, keys, documents), Waypoint/Navigate inspection cues on vehicles, and **Item Orbit** (`F` / `G` to Inspect — high-priority UX polish target).
  - **Progression:** Shift clock (`18:00–06:00`), Quest / Side Quest tracking, and escalating Wave/Night difficulty (Waves 1–3+ in demo, scaling into multi-night full-game progression).
- **Physics Layers Note:** `ProjectSettings/TagManager.asset` currently defines no custom layers. Before expanding raycast, inspection, or vehicle collision logic, standardize custom layers (`Interactable`, `Inspectable`, `Vehicle`, `NPC`) instead of relying on `Default` layer casts.

## 4. Unity Skill Routing

Pair this skill with the installed `using-unity` library (`references/<skill>.md`) and workspace plugins when working on specific domains:

- **Thai/EN Fonts & TMP Performance:** `using-unity` → `optimize-text-mesh-pro`
- **Bilingual Thai/English Localization (TGS 2027):** `using-unity` → `localize-unity-project`
- **Night Booth Lighting, Fog & Flashlight Contrast:** `using-unity` → `urp-postprocessing`
- **Full Game Loop, Juice, Saves & Menus:** `using-unity` → `craft-game-floors`
- **HUD & Menus (uGUI + Figma Handoff):** `using-unity` → `create-ui` (and Figma MCP tools when UI designs exist)
- **Night Ambience, SFX & Anomaly Audio Cues:** `using-unity` → `optimize-audio` & `route-audio-to-mixer-groups`
- **Raycasts, Triggers & Vehicle Colliders:** `using-unity` → `fix-3d-physics-collisions`

## 5. Full-Game & Expo Production Reference

For feedback triage priorities, demo-to-full-game architectural upgrades, milestone planning, and Gamescom Asia x TGS 2027 booth/kiosk readiness standards, read:

- [Gamescom Asia x TGS 2027 Production Playbook](./references/tgs2027-production.md)

## 6. Verification Checklist

Before considering any feature or fix complete, verify:

1. All new scripts, scenes, prefabs, and assets live under `Assets/_Project/`.
2. Input reads exclusively from the New Input System (`com.unity.inputsystem`), with no `UnityEngine.Input` calls.
3. Thai UI text uses TextMeshPro with `Sarabun-Regular SDF` (or localized font fallbacks) without missing glyph boxes.
4. Vehicle–Driver data binding holds: normal vehicles always carry their bound driver; driverless/mismatched cases occur strictly via Anomaly spawn rules.
5. Shift state and `Restart Shift` reset cleanly without leftover queue items, locked inspection states, or soft-locks.
