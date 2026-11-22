# Lobby lighting

Status: ready-for-agent

## Problem Statement

The Lobby scene has no room lighting: one global directional light and the default skybox ambient wash every space, and ceilings are not built yet, so the hotel reads bright and flat instead of dark and tense. The player cannot tell the rooms apart by light, nothing feels decayed, and the horror theme is carried by textures and props alone. The level designer wants a dim, room-by-room lighting pass covering the Lobby, Ballroom, Restaurant & Bar, Toilet, Koridor and the service spaces, and it must hold performance on a low-spec workstation laptop.

## Solution

A reusable realtime lighting kit for the Lobby scene. Flat near-black ambient replaces the skybox wash; each room gets a hero light for its main pool, tight-range fill lights for softness, and emissive practicals where a fixture already exists. Flicker is atmospheric only and is carried by fill lights and emissive surfaces, while hero lights stay static. Each room keeps a distinct palette: warm amber public spaces, a cold sickly Toilet, sparse Koridor pools, and minimal light in service spaces. No baked lighting, fog or post-processing is added; the kit is reusable in later levels and is tuned once ceilings close the rooms.

## User Stories

1. As a player, I want the Lobby scene dark except for local pools of light, so the hotel feels like a horror game rather than a bright showroom.
2. As a player, I want to recognise each room by its light, so the Lobby, Ballroom, Restaurant & Bar, Toilet and Koridor feel distinct.
3. As a player, I want the Lobby chandeliers to glow warm amber, so the room reads as an abandoned grand hotel.
4. As a player, I want occasional irregular flicker, so the building feels decayed and unsafe.
5. As a player, I want flicker to stay subtle and infrequent, so it creates unease without distracting me or hurting my eyes.
6. As a player, I want the Toilet lit cold and slightly green, so it feels clinical and wrong.
7. As a player, I want the Koridor lit in sparse warm pools, so long dark stretches stay tense.
8. As a player, I want the Ballroom to keep a large dark floor, so the space feels grand and empty.
9. As a player, I want the Restaurant & Bar to have warm pools over the tables and dark aisles, so it reads as a place mid-abandonment.
10. As a player, I want Ruang Staff, Janitor, Lift and Tangga minimally lit, so they are navigable but still threatening.
11. As a player, I want the Lift buttons and the jukebox screen to glow, so I notice them as practical details.
12. As a player, I want rooms to stay visually separated, so light does not bleed through walls and flatten the space.
13. As a player, I want the lighting to work from the fixed cameras, so every camera angle reads without extra shots.
14. As a player on a low-spec laptop, I want the lighting to hold a stable frame rate, so the game stays playable.
15. As a player, I want the scene to look right without post-processing, so the current camera setup needs no extra effects.
16. As a level designer, I want one reusable flicker behaviour, so I can tune each light without writing new code.
17. As a level designer, I want a small set of reusable lighting types, so I can place hero, fill and practical lights consistently.
18. As a level designer, I want hero lights to be the only shadow casters, so the performance cost stays predictable.
19. As a level designer, I want flicker on fill lights and emissive practicals only, so shadow casters stay static and cheap.
20. As a level designer, I want a flat near-black ambient baseline, so the rooms are dark regardless of skybox or ceilings.
21. As a level designer, I want the existing directional light disabled but kept, so it cannot flood the rooms and I can re-enable it later.
22. As a level designer, I want a per-room light budget, so I know when a room is over the medium-performance target.
23. As a level designer, I want lights placed at intended fixture points, so adding props later does not require moving them.
24. As a level designer, I want final tuning deferred until ceilings exist, so I do not tune twice.
25. As a level designer, I want the kit to be reusable in Level_01 and Level_02 later, so this is not Lobby-only knowledge.
26. As a level designer, I want the shared Lift-button material protected, so animating it never changes Level_01 or Level_02.
27. As QA, I want deterministic tests for the flicker maths, so flicker can be verified without entering play mode.
28. As QA, I want a repeatable Editor check per room, so scene acceptance does not depend on memory.
29. As a developer, I want no lightmap bake step for Lobby, so changing a light never triggers a bake.
30. As a developer, I want the lighting language recorded in the glossary and ADR, so later changes follow the same terms.

## Implementation Decisions

- **Scope.** Lobby scene only. Spaces in scope: Lobby, Ballroom, Restaurant & Bar (Resto and Bar_Kitchen), Toilet (Cowok and Cewek), Koridor, Koridor Penghubung, Ruang Staff, Janitor, Lift and Tangga. Level_01 and Level_02 are untouched.
- **Atmosphere baseline.** Flat near-black ambient (0.03–0.08) with the skybox ambient removed; fog off; post-processing off on all 14 fixed cameras. The existing directional light is disabled but kept in the scene.
- **Realtime only.** No lightmaps, baked GI or light probes. Every light is realtime, so there is no bake step and runtime flicker is possible.
- **Medium budget.** About eight shadow-casting hero spots at 1024 shadow resolution — Lobby 2, Ballroom 2, Restaurant & Bar 2, Koridor 2. Tight-range shadowless fills (1–2 per major room), plus one tight shadowless point per Toilet and service space. Fixed cameras bound the visible light count per view.
- **Hero vs fill.** Hero lights are the only shadow casters and stay static. Fill lights are shadowless and may flicker slowly. Shadowed hero spots also stop fill light bleeding through walls.
- **Flicker.** Atmospheric only — no gameplay coupling to the Dweller, player events or power state. One shared `LightFlicker` behaviour carries serialised base intensity, minimum and maximum multiplier, speed, seed and mode; a pure deterministic evaluator produces the multiplier and the component applies it to a light, and optionally to an emissive practical through a per-renderer property block.
- **Lighting types.** Three reusable types: hero spot (shadowed, static), fill point (shadowless, flicker-capable) and emissive practical (surface glow only). They are placed as prefabs. No preset manager and no ScriptableObject configuration system.
- **Room plan.**

  | Space | Hero light | Fill / practical | Palette |
  |-------|------------|------------------|---------|
  | Lobby | 2 shadowed spots under the 3 chandeliers | warm fill + chandelier glow | warm amber, 2400–2700K |
  | Ballroom | 2 shadowed spots around the chandelier | low fill | amber, dark floor |
  | Restaurant & Bar | 2 shadowed warm spots | jukebox screen + warm fill | warm pools, dark aisles |
  | Toilet | none — one tight shadowless point | flickering cold fill | cold 4000–5000K, greenish |
  | Koridor | 2 shadowed spots | flickering warm fill | low warm pools |
  | Koridor Penghubung, Ruang Staff, Janitor, Lift, Tangga | none | one tight shadowless point each; Lift buttons glow | low warm |

- **Chandelier glow.** The Lobby chandeliers' shared red glow is retuned to warm amber to match the warm palette. The Ballroom chandelier is checked in the Editor first because its materials are embedded in the model.
- **No props.** Fixture props — sconces, pillar lamps, lamp stands, toilet lamps, LED strips — are not placed in this pass. Lights sit at the intended fixture points so props can follow without moving them.
- **Material safety.** Shared materials are never animated directly; use a per-renderer property block or a clone. The Lift-button material is shared with Level_01 and Level_02.
- **Ceilings.** Placement happens now; final intensity tuning waits until ceilings close the rooms.
- **Reuse.** The lighting-type prefabs and the flicker behaviour are built for reuse in later levels; only the Lobby scene is modified.
- **Docs.** Implements ADR-0001, *Lobby lighting is realtime-only on a medium budget*, and uses the project glossary's vocabulary.

## Testing Decisions

- **Good test.** Test only external behaviour: given a profile, elapsed times and a seed, the flicker evaluator is deterministic, bounded by its declared minimum and maximum multiplier, constant in steady mode, and irregular but bounded in flicker mode. The test must not touch Unity objects, scene state or private internals.
- **Module under test.** The pure evaluator inside the `LightFlicker` behaviour. The thin `MonoBehaviour` wrapper that applies the value is not unit-tested.
- **Seam.** One new EditMode test assembly. Unity Test Framework 1.7.0 is installed, but the repo currently has zero test assemblies and no other seam worth reusing.
- **Scene acceptance.** Not automated. An Editor play-mode checklist per room and camera: darkness and palette, flicker presence and subtlety, no wall bleed, fog and post-processing off, directional disabled, ambient flat, hero-spot count within budget, visible light count per view, emissive practicals glowing, no shared-material mutation, stable frame rate on the low-spec laptop.
- **No scene harness.** Do not build a play-mode or scene-running test harness for this art pass.

## Out of Scope

- Ceilings — a later art pass.
- Fixture prop placement — lights only in this pass.
- Fog, post-processing and SSAO.
- Baked lighting or lightmaps for Lobby.
- Gameplay-linked lighting such as Dweller proximity, player events or power state.
- Lighting changes to Level_01 or Level_02, including the baked Level_01 work on the existing remote branch.
- Audio.
- Mobile and WebGL targets.
- Per-bulb real lights and shadows on flickering lights.
- UI, text and subtitle readability.

## Further Notes

- The Ballroom chandelier's embedded materials and any lights embedded in the fixture models are unverified from YAML; check them in the Editor before tuning.
- With post-processing off, emissive practicals read as bright surfaces and produce no bloom or halo.
- The Lift-button material is shared with Level_01 and Level_02; this is the main cross-scene trap.
- The scene currently has one directional light, zero room lights, no baked data, no light probes and no reflection probes; all lighting is built from scratch.
- Tuning is provisional until ceilings are built.
- The existing remote branch that bakes Level_01 is not a dependency and is out of scope.
