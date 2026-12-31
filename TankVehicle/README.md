# 2-6-4T vehicle for 3.4.0

The Wheel Rearranger offers ID59 in single player once Custom Car Loader is active and the mod has prepared its vehicle. The pack has one livery, RearrangedS282_TankEngine. There are no random spawn groups or work train unlocks. The ordinary tender Adriatic remains ID58.

## Operating the radio

Stop a regular S282 on clear track. Close the regulator, step off the locomotive and tender, free the front and leave the tender coupled with the brake hose connected and its rear clear. Select 2-6-4T Tank Engine. The conversion draws up to 14,000 L of water and 5,000 kg of coal from the tender, sets the tender brake and detaches it. Pull forward first. For a return to tender operation, detach both ends and hoses and step off before changing arrangement. Reconnect a tender manually.

## Optional loader

Keep Custom Car Loader optional in the main mod metadata. With CCL disabled, absent or unable to prepare the vehicle, ID59 is skipped in both radio directions and hidden in three-cylinder settings. Saved choices for the other layouts keep their IDs. A saved tank uses the native S282 type alongside its CCL key. With the mod present and the tank unavailable, the world loader resets that engine to stock dimensions before restoring connections. Remaining supplies stay dormant. The reset does not spawn a tender. A save made after fallback records the stock arrangement. Re-enable the pack and use the radio with a tender to convert it again.

This fallback covers the tank engine. Existing Short and Venti tender vehicles still need their own packs to load.

## Build and staging

Use a disposable CCL Creator project in Unity 2019.4.40f1. Put TankVehicleBuild.cs in Assets/Editor, set S282_TANK_OUTPUT to an empty output directory, and run the editor with -batchmode -quit -projectPath <project> -executeMethod TankVehicleBuild.Run. The output includes one registration bundle. Stage only ccl_bundle as RearrangedS282/assets/TankEngine/ccl_bundle, following the bundled tender layout. Do not replace the main mod Info.json with the generated pack metadata. The core composes the vehicle from the local S282 and S060 prefabs.

Use Validate.RadioSettings.ps1 and Validate.SpawnOwnership.ps1 for input, choice and save policy. Point Validate.BodyRestore.ps1 and Validate.BodyRecipes.ps1 -TransitionsOnly at the Stage 3 candidate. The arrangement-fit probe runs ID59 in both cylinder modes. The isolated fixtures do not exercise a complete live deletion and respawn, the player's inventory, career billing or VR.
