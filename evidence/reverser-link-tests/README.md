# Walschaerts Mallet reverser link rod

Run `./evidence/reverser-link-tests/validate.ps1` from the multiplayer checkout. It compiles the
production `DriveRetarget`, `RodRemesher`, `WheelRearranger.HiddenLinkages` and
`WheelRearranger.ReverserLink` sources against the same managed Unity stand-ins as the
hidden-linkage fixture, then drives synthetic front and rear engines that carry the production
reach-rod, lubricator and LOD part names and pins.

It checks, for ids 37, 41, 42, 43, 45, 46 and 50 at three rear-engine yaws:

- the link rod's near end sits on the front reverse-arm pin and its far end on the rear engine's
  reverse-arm pin, at rest, through 12 cutoff poses (arm travel, scale and rotation applied to both
  engines) and while the rear engine articulates;
- the cab reach rod keeps its single proxy, and the link's proxy replaces its source in LOD0 only;
- suspend removes the retarget owner, the link and its proxy, and restores the native rod mesh and
  every LOD renderer list in order; the same car can then be re-applied;
- layouts outside the Walschaerts articulated set (0, 10, 31, 32, 36, 38, 39, 40, 47), a missing rear
  engine and hidden valve gear never grow a link.

It does not reproduce the Unity Animator, rendering, culling or the real mesh. The synthetic bars
stand in for the native rod; whether the rod looks right in game is James's check.
Output goes to the ignored `build/offline-validation/ReverserLink/`.
