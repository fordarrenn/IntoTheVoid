---
status: accepted
---

# Lobby lighting is realtime-only on a medium budget

Lobby has no baked lightmaps, one global directional light and zero room lights, while the target is a low-spec Windows laptop, post-processing and fog are out of scope, and ceilings are still missing. We will light the scene entirely in realtime: flat near-black ambient (0.03–0.08), about eight shadow-casting spots at 1024 resolution as per-room hero lights, tight-range shadowless fills, and flicker carried by emissive surfaces and fill lights while hero spots stay static. The directional light is disabled (object kept), the Lobby chandeliers' red glow is retuned to warm amber, and no fixture props are placed in this pass — lights sit at intended fixture points until ceilings and props arrive.

## Consequences

- No bake step; every light costs runtime, and the shadowed-spot count is the budget knob.
- Hero spots also prevent shadowless fills from bleeding through walls.
- Emissive surfaces only brighten themselves; with post-processing off there is no bloom or halo.
- `M_emission.mat` is shared with Level_01/02 — animate it per renderer or via a clone, never directly.
- Intensity tuning is provisional until ceilings close the rooms.
- Several rooms will show light pools without a visible fixture until props are added.
- The Ballroom chandelier's embedded FBX materials and any lights embedded in the fixture models (`importLights: 1`) are unverified; check them in the Editor before tuning.

## Room plan

| Space | Hero light | Fill / practical | Palette |
|-------|------------|------------------|---------|
| Lobby | 2 shadowed spots under the 3 chandeliers | warm fill + chandelier glow | warm amber, 2400–2700K |
| Ballroom | 2 shadowed spots around the chandelier | low wall-side fill | amber, dark floor |
| Restaurant & Bar | 2 shadowed warm spots | jukebox screen + warm fill | warm pools, dark aisles |
| Toilet | none (tight shadowless point) | flickering cold fill | cold 4000–5000K, greenish |
| Koridor | 2 shadowed spots | flickering warm fill | low warm pools |
| Koridor Penghubung, Ruang Staff, Janitor, Lift, Tangga | none | one tight shadowless point each; lift buttons glow | low warm |

See [GLOSSARY.md](../../GLOSSARY.md) for the room and lighting vocabulary.
