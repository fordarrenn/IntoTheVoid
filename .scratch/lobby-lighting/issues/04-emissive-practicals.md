# 04: Emissive practicals flicker safely

**What to build:** Emissive practicals can flicker without touching shared materials. `LightFlicker` gains a per-renderer path, and the Lift buttons use it, so they flicker while the material shared with Level_01 and Level_02 stays untouched. The practical type is reusable by the Restaurant's jukebox in ticket 07.

**Blocked by:** 01 — Dark Lobby baseline and one flickering fill

**Status:** ready-for-agent

- [ ] The Lift buttons flicker through a per-renderer property block or a clone; the shared material asset is unchanged.
- [ ] Level_01 and Level_02 are visually unchanged before and after the Lift-button animation.
- [ ] The practical type is reusable for the jukebox in ticket 07.
- [ ] The existing evaluator tests still pass.
