# 09: Whole-scene budget and acceptance pass

**What to build:** A cross-room acceptance pass over all 14 fixed cameras confirms the Lobby lighting plan: darkness and palette per space, no wall bleed, the light budget, safe emissive practicals, and a stable frame rate on the low-spec laptop. This ticket changes nothing by default; it tunes only where a criterion fails, reducing shadowed spots in the Koridor first and the Restaurant & Bar second. Ceilings are not built here.

**Blocked by:** 02 — Lobby hero lighting and warm chandeliers; 03 — Ballroom; 04 — Emissive practicals flicker safely; 05 — Toilet; 06 — Koridor; 07 — Restaurant & Bar; 08 — Koridor Penghubung and service spaces

**Status:** ready-for-agent

- [ ] Every space matches its room-plan palette and darkness; flicker is subtle and atmospheric.
- [ ] Fog and post-processing are off; the directional is disabled; ambient is flat near-black.
- [ ] The scene uses about eight shadowed hero spots at 1024 resolution; visible light counts stay within the medium budget.
- [ ] Emissive practicals flicker without mutating shared materials; Level_01 and Level_02 are unchanged.
- [ ] Frame rate is stable on the low-spec laptop.
- [ ] Ceiling work and final post-ceiling tuning are explicitly deferred.
