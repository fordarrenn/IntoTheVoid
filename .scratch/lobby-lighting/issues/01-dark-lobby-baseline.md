# 01: Dark Lobby baseline and one flickering fill

**What to build:** The Lobby becomes dark and gains its first working light. Flat near-black ambient replaces the skybox wash, the existing directional is disabled but kept, and one warm fill light flickers in a local pool. This ticket also creates the EditMode test seam, the reusable flicker behaviour (a pure deterministic evaluator plus the thin applier) and the fill-point lighting type.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] The Lobby renders dark under flat near-black ambient; fog and post-processing stay off; the directional is disabled but still present.
- [ ] One warm fill light creates a visible local pool and flickers subtly; it adds no shadows.
- [ ] The flicker evaluator has EditMode tests proving determinism, declared bounds, and steady-versus-flicker behaviour; the suite passes.
- [ ] The fill is placed at an intended fixture point and is reusable as a lighting type.
- [ ] No baked lighting is introduced and no shared material is modified.
