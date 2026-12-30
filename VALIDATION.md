# Which offline checks still count

Sorted on 30 December 2026 against 3.4.0. A failure in the first two groups is a real problem. A failure in the last group says nothing about the mod.

Run one with `powershell -File Validate.<Name>.ps1`. Pass the build being checked where the script takes it: `-ProductionCore`, `-ProductionBridge` or `-AssemblyPath` for the DLLs, and `-ProductionMod` or `-NativeAssetsDirectory` for a **copy** of the mod folder. Some checks write into the folder they are given, so never give them the installed mod. Without these parameters several scripts check an old build.

## Current: quick checks

AdditionalArrangements, ArticulatedEffects, ArticulatedGeometry, ArticulatedSimulation, BigEndOiling, BigEndOilingOwnership, BodyLength, CatalogueContinuity, ChuffStageTuning, CompactTriplex, CompactTriplexPins, CompoundGauges, CompoundPrototype, ConnectingRods, CurveDrag, CylinderCasings, DeltaCompatibility, DriverLayouts, EqualEngines, EriePresentation, ExporterPaths, FleetFeatures, FourteenRendererState, FourteenSpacing, FranklinOutlets, IndependentMultiplayer, IndependentSettling, LocoOwnershipLogicInit, LubricationPolish, Multiplayer, NativeSteamFittings, ObjMesh, OilCupLifecycle, PacificHudsonValveGear, PhysicsGate, Quartering, RadioSettings, RandomLifecycle, RearDriverFollowers, ReviewRepairs, RodRemesher, RollingAudio, ScotchGlider, ScotchRods, SpawnOwnership, SteamCheck, SteamDuctMeshes, SteamPipeIntegration, SteamPipes, StepClearance, StructuralMatrix, StructuralReadiness, TenderAudio, TenderSourceLifecycle, ThreeCylinder, TractiveDiagnostics, TurbineControl.

LubricationPolish needs `native-rods.json`, exported from the game and kept local. Give its path with `-NativeRods`.

## Current: checks in a private Unity player

BodyDimensions, BodyRecipes (also `-TransitionsOnly`, `-TenderOnly`, `-LongMapOnly`, `-LegacyWalkableOnly`, `-MassOnly`), BodyRestore, DynamoJoint, JointRestoration, LmsStaticGeometry, LocoOwnershipLifecycle, MultiplayerPhysical, NativeSlipWorld. AirLines also belongs here and needs `-NativeExports`.

Give each BodyRecipes run its own copy of the mod folder. Starting BodyRecipes and BodyRestore in the same second can fail with a sharing violation on `s282_locomotive_body.obj`; run it again on its own.

## Tools, not pass or fail

PhysicsTable reads an in-game capture. MultiplayerPackage checks a finished ZIP and needs `-Version`. ArticulatedCurves and ArticulatedPipework are the old pipework labs and are not used for pipe fixes.

## Retired

Kept for reference. They fail in their own test code, not in the mod.

- Written for the 1.x or 2.x source, or too old to compile the current source: AllStandard, Stage1, Stage2, RodTiming, FrontCouplingMounts, ArticulatedIntegration, BodyTransitionChecks, CylinderCasingIntegration, DuctPresentation, PipeClearance, PreliminaryPhysics, PreliminaryPhysicsIntegration, TenderAudioIntegration, TriplexTenderIntegration.
- Missing stand-ins for newer mod code: ExpressMountain, LittleBoy, LittleBoyLinkages, PowerDiagnostics, PrairieCylinders, PrairieMotion, RendererLifetime, RestoredFeatures, ScotchDispatch, ScotchLinkages, TenderEffectCleanup.
- Checks Loco Ownership's own code, which has since changed: LocoOwnershipTeleport.
