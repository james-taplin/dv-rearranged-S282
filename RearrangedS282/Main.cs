using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace RearrangedS282
{
	public static class Main
	{
		public static UnityModManager.ModEntry.ModLogger Logger { get; private set; }
		public static string ModPath { get; private set; }
		public static Settings settings { get; private set; }

		internal static string RunningVersion
		{
			get
			{
				var build = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
					typeof(Main).Assembly, typeof(AssemblyInformationalVersionAttribute));
				return build?.InformationalVersion.Split('+')[0] ?? typeof(Main).Assembly.GetName().Version.ToString();
			}
		}

		public static bool IsGaugeModInstalled { get; private set; }
#if B99_ALL_STANDARD
		private static bool showArrangementSettings;
#endif

		// Unity Mod Manage Wiki: https://wiki.nexusmods.com/index.php/Category:Unity_Mod_Manager
		private static bool Load(UnityModManager.ModEntry modEntry)
		{
			Logger = modEntry.Logger;
			ModPath = modEntry.Path;
#if B99_STAGE1
			// Stage 1 validates the B99 assembly without running unported geometry/physics
			// or writing arrangement data into a player's save. Remove this build gate
			// only when the stage 2 runtime update path has been validated.
			modEntry.OnGUI = entry => GUILayout.Label(
				"B99 stage 1 build baseline. Wheel rearrangement is not active yet.");
			Logger.Log("B99 stage 1 baseline loaded. No Harmony patches applied; stock locomotives retained.");
			return true;
#elif B99_STAGE2 || B99_ALL_STANDARD
			// Register B99 integrations explicitly. Legacy B98 global patches stay disabled.
			try
			{
				var stage2Harmony = new Harmony(modEntry.Info.Id);
#if B99_ALL_STANDARD
				settings = Settings.Load<Settings>(modEntry);
				if (settings.MigrateSpawnPool()) settings.Save(modEntry);
				settings.OnChange();
				modEntry.OnSaveGUI = OnSaveGUI;
#if B99_DIAGNOSTICS
				stage2Harmony.CreateClassProcessor(typeof(PowerDiagnosticsTick)).Patch();
#endif
				S282SpawnScope.Register(stage2Harmony);
				ArticulatedSimulation.Register(stage2Harmony);
                IndependentDrive.Register(stage2Harmony);
                GroupSlipEffects.Register(stage2Harmony);
				BigEndOiling.Register(stage2Harmony);
				ArticulatedEffects.Register(stage2Harmony);
				ThreeCylinderAudioHooks.Register(stage2Harmony);
				DeltaTrailingTruckCompatibility.Register(stage2Harmony);
                CruzBodyCompatibility.Register(stage2Harmony);
				ConventionalSpawn.RegisterPatches(stage2Harmony);
				stage2Harmony.CreateClassProcessor(typeof(TenderPlates)).Patch();
				InfoBoard.Register(stage2Harmony);
				MultiplayerSync.Initialize();
				modEntry.OnUpdate = (entry, delta) => {
					MultiplayerSync.Tick();
#if B99_DIAGNOSTICS
					PowerDiagnostics.Update();
#endif
				};
				stage2Harmony.CreateClassProcessor(typeof(WheelRearranger.CurveSquealPatch)).Patch();
				stage2Harmony.CreateClassProcessor(typeof(LongRigidDerail.FixedUpdatePatch)).Patch();
#if B99_DIAGNOSTICS
				PowerDiagnostics.CurveSampler = CurveDiagnostics.Sample;
				PowerDiagnostics.CurveSessionInfo = CurveDiagnostics.SessionInfo;
				Application.quitting += () => PowerDiagnostics.Stop("game exiting");
#endif
				// Live geometry and save owners cannot safely outlive their Harmony hooks.
				modEntry.OnUnload = entry => { Logger.Log("Restart the game to unload Rearranged S282."); return false; };
#endif
				stage2Harmony.CreateClassProcessor(typeof(CommsRadio_Awake_Patch)).Patch();
				modEntry.OnGUI = entry => {
                    GUILayout.Label("REARRANGED S282 B99 FORK\nVersion " + RunningVersion);
                    GUILayout.Label("Fleet body/physics prototype: normal S282, tender attached, regulator closed and tender rear free and clear. Boiler conversions require a safe water level. Keep the front free when changing pilot position.");
#if B99_ALL_STANDARD
					MultiplayerSync.Draw();
					GUILayout.Label(WheelArrangement.SupportedCount + " ARRANGEMENTS — ARTICULATED TRIPLEX AND OPTIONAL POWERED TENDER\n" +
						"Use Wheel Rearranger on the comms radio. Stop and close the regulator first.\n" +
						"Selections are saved with each locomotive. Loaded arrangements wait until switching is safe.\n" +
						"First conversion may take a few seconds to prepare rods.");
					var radio = CommsRadio_Awake_Patch.rearranger;
					if (radio != null)
					{
						if (radio.SettingsTarget != null) GUILayout.Label("Selected locomotive: " + radio.SettingsTarget.ID);
						if (radio.SettingsTarget != null &&
							GUILayout.Button("REAPPLY CURRENT ARRANGEMENT — highlighted S282")) radio.ReapplyFromSettings();
						if (GUILayout.Button("RESET WHEEL-ARRANGER RADIO SELECTION")) radio.ResetSelectionFromSettings();
					}
					if(radio?.SettingsTarget!=null)
					{
						var drive=radio.SettingsTarget.GetComponent<IndependentDrive>();
						if(drive!=null)
						{
							GUILayout.Label("INDEPENDENT SLIP TEST: "+(drive.IsOwning?"active":"waiting/restored"));
							if(GUILayout.Button(drive.Recording?"STOP GROUP SLIP RECORDING":"RECORD GROUP SLIP DIAGNOSTICS")) drive.Recording=!drive.Recording;
							if(!MultiplayerSync.InSession && GUILayout.Button("TEST FIRST GROUP GRIP: "+drive.DiagnosticFirstGroupGrip.ToString("F1")+"x — toggle 0.5/1.0")) drive.DiagnosticFirstGroupGrip=drive.DiagnosticFirstGroupGrip==1f?.5f:1f;
						}
					}
					bool optionsEnabled = GUI.enabled;
					GUI.enabled = optionsEnabled && !MultiplayerSync.IsClient;
					DrawTenderSettings();
					DrawTrailingTruckSettings();
					DrawTrailingBogieFrameSettings();
					DrawThreeCylinderSettings();
					GUI.enabled = optionsEnabled;
					if (CommsRadioS282Rearranger.ReapplyStatus != null) GUILayout.Label(CommsRadioS282Rearranger.ReapplyStatus);
					if (DeltaTrailingTruckCompatibility.Status != null) GUILayout.Label(DeltaTrailingTruckCompatibility.Status);
#if B99_DIAGNOSTICS
					GUILayout.Space(8);
					GUILayout.Label(PowerDiagnostics.Status);
					if (PowerDiagnostics.Latest != null) GUILayout.Label(PowerDiagnostics.Latest);
					if (PowerDiagnostics.LastPath != null) GUILayout.Label(PowerDiagnostics.LastPath);
					if (PowerDiagnostics.Recording)
					{
						if (GUILayout.Button("STOP AND SAVE POWER DIAGNOSTICS")) PowerDiagnostics.Stop();
					}
					else if (!Stage2RuntimeChecks.Running && GUILayout.Button("START POWER DIAGNOSTICS — all loaded S282s")) PowerDiagnostics.Begin();
#endif
#else
					GUILayout.Label(
					"B99 stage 2: select a stationary S282 with the Wheel Rearranger radio.\n" +
					"Stock 2-8-2 and 2-8-4 only. Close the regulator before switching.\n" +
					"Selections are temporary and are not written to saves.");
#endif
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
					GUILayout.Label(Stage2RuntimeChecks.Status);
					if (!Stage2RuntimeChecks.Running
#if B99_ALL_STANDARD
						&& !MultiplayerSync.InSession
#endif
#if B99_ALL_STANDARD && B99_DIAGNOSTICS
						&& !PowerDiagnostics.Recording
#endif
						&& GUILayout.Button("RUN STRUCTURAL TEST — two stationary S282s"))
						Stage2RuntimeChecks.BeginFull();
#if B99_ALL_STANDARD
					if (!Stage2RuntimeChecks.Running && !MultiplayerSync.InSession
#if B99_DIAGNOSTICS
						&& !PowerDiagnostics.Recording
#endif
						&& GUILayout.Button("RUN STRUCTURAL TEST — articulated layouts only (writes stage2-runtime-checks-articulated.json)"))
						Stage2RuntimeChecks.BeginArticulatedOnly();
					if (!Stage2RuntimeChecks.Running && !MultiplayerSync.InSession && TenderAvailability.Short && TenderAvailability.Venti
#if B99_DIAGNOSTICS
						&& !PowerDiagnostics.Recording
#endif
						&& GUILayout.Button("RUN TENDER SWEEP TEST — every tender on every layout (writes stage2-runtime-checks-tenders.json)"))
						Stage2RuntimeChecks.BeginTenderSweep();
#endif
#endif
#if B99_ALL_STANDARD
					GUILayout.Space(8);
					showArrangementSettings = GUILayout.Toggle(showArrangementSettings, "Show arrangement and random-spawn settings");
					if (showArrangementSettings)
					{
						GUILayout.Label("Random spawning affects new S282s only. Saved choices are kept. An empty pool uses stock 2-8-2.");
						bool settingsEnabled = GUI.enabled;
						GUI.enabled = settingsEnabled && !MultiplayerSync.IsClient;
						settings.Draw(entry);
						GUI.enabled = settingsEnabled;
					}
#endif
				};
#if B99_ALL_STANDARD
				Logger.Log($"B99 expanded trial: {WheelArrangement.SupportedCount} choices including the 4-14-4, articulated 2-6-6-2 Mallet and 2-2-2-2-2 triplex, polished Pacific/Hudson Walschaerts, 2-6-0/2-4-0, giant-driver 2-2-2 clearance prototype and the retained original catalogue.");
#else
				Logger.Log("B99 stage 2: stock / 2-8-4 runtime trial. Persistence and other arrangements disabled.");
#endif
				return true;
			}
			catch (Exception ex)
			{
				new Harmony(modEntry.Info.Id).UnpatchAll(modEntry.Info.Id);
				Logger.LogException("Stage 2 radio initialization failed", ex);
				return false;
			}
#else
			Harmony harmony = null;

			settings = Settings.Load<Settings>(modEntry);
			settings.OnChange();
			modEntry.OnGUI = OnGUI;
			modEntry.OnSaveGUI = OnSaveGUI;

			IsGaugeModInstalled = UnityModManager.FindMod("Gauge") is not null;

#if DEBUG
			Harmony.DEBUG = true;
#endif

			try
			{
				harmony = new Harmony(modEntry.Info.Id);
				harmony.PatchAll();

			}
			catch (Exception ex)
			{
				modEntry.Logger.LogException($"Failed to load {modEntry.Info.DisplayName}:", ex);
				//harmony?.UnpatchAll();
				return false;
			}

			return true;
#endif
		}

#if B99_ALL_STANDARD
        private static bool showTenderSettings;
        private static bool showTrailingTruckSettings;
        private static void DrawTrailingTruckSettings()
        {
            showTrailingTruckSettings=GUILayout.Toggle(showTrailingTruckSettings,"Locomotive trailing trucks — arrangement options");
            if(!showTrailingTruckSettings)return;
            GUILayout.Label("Checked arrangements remove the locomotive's trailing truck and physical axles. Tender trucks are retained. Reapply while stopped; unchecked restores the authored truck.");
            settings.removedTrailingTruckArrangements ??= Array.Empty<int>();
            for(int id=0;id<WheelArrangement.SupportedCount;id++)
            {
                if(!TruckOptions.Supports(id))continue;
                bool previous=settings.RemoveTrailingTruck(id);
                bool selected=GUILayout.Toggle(previous,WheelArrangement.WheelArrangementNames[id]+" — remove locomotive trailing truck");
                if(selected&&!previous)settings.removedTrailingTruckArrangements=settings.removedTrailingTruckArrangements.Append(id).ToArray();
                if(!selected&&previous)settings.removedTrailingTruckArrangements=settings.removedTrailingTruckArrangements.Where(x=>x!=id).ToArray();
            }
        }
        private static bool showTrailingBogieFrameSettings;
        private static void DrawTrailingBogieFrameSettings()
        {
            showTrailingBogieFrameSettings=GUILayout.Toggle(showTrailingBogieFrameSettings,"Four-wheel trailing trucks — bogie frame options");
            if(!showTrailingBogieFrameSettings)return;
            GUILayout.Label("Checked x-x-4 arrangements give their four-wheel trailing truck the two-axle bogie frame of the 4-6-6-4 Little Boy and 6-8-6 Easy Rider. Looks only: axles, wheels and physics are unchanged. Ignored while that arrangement's trailing truck is removed. Reapply while stopped.");
            settings.trailingBogieFrameArrangements??=Array.Empty<int>();
            for(int id=0;id<WheelArrangement.SupportedCount;id++)
            {
                if(!TrailingBogieFrameOptions.Supports(id))continue;
                bool previous=settings.TrailingBogieFrame(id);
                bool selected=GUILayout.Toggle(previous,WheelArrangement.WheelArrangementNames[id]+" — two-axle trailing bogie frame");
                if(selected&&!previous)settings.trailingBogieFrameArrangements=settings.trailingBogieFrameArrangements.Append(id).ToArray();
                if(!selected&&previous)settings.trailingBogieFrameArrangements=settings.trailingBogieFrameArrangements.Where(x=>x!=id).ToArray();
            }
        }
        private static bool showThreeCylinderSettings;
        private static void DrawThreeCylinderSettings()
        {
            showThreeCylinderSettings=GUILayout.Toggle(showThreeCylinderSettings,"Three cylinders — arrangement options");
            if(!showThreeCylinderSettings)return;
            GUILayout.Label("Checked layouts get a third, inside cylinder: 120-degree cranks, six beats, Gresley conjugated valve gear and smaller outside cylinders of the same total area. Reapply while stopped; unchecked restores two cylinders.");
            settings.threeCylinderArrangements??=Array.Empty<int>();
            for(int id=0;id<WheelArrangement.SupportedCount;id++)
            {
                if(!ThreeCylinderPolicy.Supports(id) || (id==(int)WheelArrangementType.s264T && !TankVehicle.Available))continue;
                bool previous=settings.ThreeCylinderEnabled(id);
                bool selected=GUILayout.Toggle(previous,WheelArrangement.WheelArrangementNames[id]+" — three cylinders");
                if(selected&&!previous)settings.threeCylinderArrangements=settings.threeCylinderArrangements.Append(id).ToArray();
                if(!selected&&previous)settings.threeCylinderArrangements=settings.threeCylinderArrangements.Where(x=>x!=id).ToArray();
            }
        }
        private static readonly string[] TenderLabels = { "Powered tender", "Short", "Regular", "Venti" };

        private static void DrawTenderSettings()
        {
            showTenderSettings = GUILayout.Toggle(showTenderSettings, "Tender — arrangement options");
            if (!showTenderSettings) return;
            GUILayout.Label("Choose a tender for each arrangement. Apply or reapply with the wheel-arranger radio while stopped on clear track.");
            if (!TenderAvailability.Short || !TenderAvailability.Venti)
                GUILayout.Label("Short and Venti require Custom Car Loader and their respective tender packs. Unavailable choices use Regular.");
            GUILayout.Label("Powered tender is available where the locomotive has an engine slot for it. Swapping vehicles is available in single player.");
            for (int id = 0; id < WheelArrangement.SupportedCount; id++)
            {
                if (!WheelArrangement.IsSupportedId(id)) continue;
                if (id == (int)WheelArrangementType.s264T) continue;
                var previous = settings.TenderFor(id);
                GUILayout.BeginHorizontal();
                GUILayout.Label(WheelArrangement.WheelArrangementNames[id], GUILayout.MinWidth(260));
                for (int i = 0; i < TenderLabels.Length; i++)
                {
                    var choice = (Settings.TenderChoice)i;
                    bool enabled = GUI.enabled;
                    bool available = Settings.IsTenderAvailable(id, choice);
                    GUI.enabled = enabled && available;
                    bool selected = GUILayout.Toggle(previous == choice, TenderLabels[i], GUILayout.Width(120));
                    GUI.enabled = enabled;
                    if (enabled && available && selected && previous != choice) settings.SetTender(id, choice);
                }
                GUILayout.EndHorizontal();
            }
        }
#endif

		static void OnGUI(UnityModManager.ModEntry modEntry)
		{
			settings.Draw(modEntry);
			//GUILayout.BeginVertical();
			//settings.spawnRandomWA = GUILayout.Toggle(settings.spawnRandomWA, "Spawn S282 with random wheel arrangement");

		}

		static void OnSaveGUI(UnityModManager.ModEntry modEntry)
		{
			settings.Save(modEntry);
		}
	}
}
