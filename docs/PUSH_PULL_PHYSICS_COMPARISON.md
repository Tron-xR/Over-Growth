# Push/pull mechanic replacement

The approved GripBlock comparison proposal was replaced by the unified `Pushable` system.

Both kinematic and physics-driven blocks implement `IPushable` through `Pushable`, use per-object `PushableConfig` assets, and share `PushPullGrabber` input, snapping, movement, collision sweeps, release, respawn, and save behavior. The active specification and current test-room wiring are in `docs/SYSTEMS.md` and `docs/CONTENT.md`.
