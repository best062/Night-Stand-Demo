# Night Stand — Full Game & Gamescom Asia x TGS 2027 Production Playbook

Target: Evolve the **Night Stand (Demo)** into a polished commercial & showcase build **before Gamescom Asia x Thailand Game Show (TGS) 2027**.

## 1. Post-Demo Feedback Triage Priority

Process demo playtest and reviewer feedback in strict impact order:

1. **Core Loop & Inspect / Item Orbit Feel:** Eliminate friction when picking up, rotating, and reading documents or inspecting vehicle waypoints (`F` / `G` Item Orbit, camera framing, cursor/input responsiveness).
2. **Anomaly Readability & Fairness:** Ensure every Anomaly tell (visual, dialogue, document discrepancy, missing/mismatched driver) is clearly observable with fair player tools—never cheap or invisible bugs.
3. **Night Atmosphere (Greybox → 3D + URP + Audio):** Replace remaining greybox geometry with 3D guard-booth and checkpoint assets, tune URP night lighting/fog/flashlight contrast, and layer ambient night audio + spatial Anomaly cues.
4. **Multi-Night Content & Progression:** Expand Wave 1–3 demo pacing into multi-night shifts with escalating rules, new Anomaly types, side quests, and narrative payoff.
5. **Showcase & Release Polish:** Menus, settings (gamma/sensitivity/audio/language), save/load, stability, and frame-rate optimization.

## 2. Architectural Upgrades (Demo → Full Game)

- **ScriptableObject-Driven Content:** Model Residents, Vehicles, Anomalies, Quests, and Night Wave schedules as ScriptableObjects under `Assets/_Project/` so designers can add nights and variants without touching core logic.
- **Assembly Definitions (`.asmdef`):** Organize `Assets/_Project/` code into modular assemblies (e.g., Core, Gameplay, Inspection, UI, Audio) to speed up Unity 6 compilation and keep dependencies clean.
- **Standardized Physics Layers:** Configure dedicated layers (`Interactable`, `Inspectable`, `Vehicle`, `NPC`) in `ProjectSettings/TagManager.asset` and filter all interaction/inspection raycasts by layer mask.
- **Shift State Machine & Clean Reset:** Centralize shift lifecycle (`Briefing` → `ActiveShift` → `ShiftEnd` / `GameOver` → `RestartShift`) so every queue, spawned vehicle, inventory item, and UI panel resets deterministically.
- **Early TH/EN Localization:** Set up `Unity Localization` (`localize-unity-project`) early for UI, documents, and dialogue trees so Thai (`Sarabun-Regular SDF`) and English parity stays intact for international Gamescom Asia attendees.

## 3. Gamescom Asia x TGS 2027 Showcase Readiness

Design the expo build specifically for noisy, brightly lit convention floors:

- **10–15 Minute Booth Demo Mode:** Curate a self-contained showcase shift that teaches mechanics quickly, hits an exciting Anomaly climax within 10–15 minutes, and supports **one-button / auto-timeout kiosk reset** between players.
- **Expo Lighting & Brightness:** Include an accessible gamma/brightness calibration and strong flashlight falloff contrast so dark night scenes remain legible under overhead hall lights.
- **Noisy-Floor Audio & Subtitles:** Pair critical Anomaly audio cues with clear visual/subtitle indicators and well-mixed Audio Mixer groups (`route-audio-to-mixer-groups`).
- **Performance Target:** Maintain a stable **60 FPS** on mid-range showcase PCs with zero mid-shift GC/shader hitches.

## 4. High-Level Milestone Roadmap (Dec 2026 – Oct 2027)

- **Phase 1 — Feedback Triage & Core Polish (Dec 2026 – Feb 2027):** Address demo feedback, overhaul Item Orbit/Inspect UX, define custom physics layers, and solidify Data-Driven Vehicle–Driver & Shift State Machine architecture.
- **Phase 2 — 1-Night Vertical Slice (Mar – May 2027):** Replace Greybox booth/road with 3D environment, finalize URP night lighting + SFX/Ambience, implement TH/EN localization pipeline, and lock full visual/UI quality for Night 1.
- **Phase 3 — Full Content & Multi-Night Campaign (Jun – Aug 2027):** Scale Resident/Vehicle/Anomaly ScriptableObject pools, multi-night progression, Dialogue Trees, Side Quests, and full Save/Load & Settings.
- **Phase 4 — Beta, Optimization & Expo Build (Sep – Oct 2027):** Playtest balancing, profiling/optimization (`optimize-audio`, `optimize-text-mesh-pro`, URP pass audit), and freeze the **Gamescom Asia x TGS 2027** showcase kiosk build ahead of event week.
