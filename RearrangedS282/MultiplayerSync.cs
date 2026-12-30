#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using DV.ThingTypes;
using DV.Utils;
using LocoMeshSplitter.MeshLoaders;
using Newtonsoft.Json;
using UnityEngine;
using UnityModManagerNet;

[assembly: InternalsVisibleTo("RearrangedS282.Multiplayer")]

namespace RearrangedS282
{
    // Multiplayer owns transport, port replication, movement and simulation authority.
    // This class owns only the extra arrangement state absent from native car packets.
    internal static partial class MultiplayerSync
    {
        internal const int Protocol = 3;
        internal const int MaxStateLength = 32768;
        internal const int MaxRetainedTombstones = 256;
        internal const int MaxRetainedStates = 8192;
        internal const float ReplicaReadyTimeout = 120f;
        private enum Role { Offline, Host, Client, Blocked }
        private static Role role;
        private static bool accepted, canChange, bridgeLoaded, bridgeStartupBlocked, hostWithoutBridge;
        // Why the optional bridge is not running; null while it runs or is not wanted.
        private static string bridgeFailure;
        private static bool multiplayerSearched;
        private static UnityModManager.ModEntry multiplayerMod;
        private static int bridgeAttempts;
        private static float nextTick, nextBridgeAttempt;
        private static string buildIdentity;
        private static long sessionEpoch, lastHostEpoch;
        private static int retainedTombstones;
        private static TrainCar applyingCar;
        private static CarSpawner observedSpawner;
        private static readonly Dictionary<string, NetworkArrangement> states = new Dictionary<string, NetworkArrangement>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Settings> profiles = new Dictionary<string, Settings>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Settings> preparing = new Dictionary<string, Settings>(StringComparer.Ordinal);
        // A host can start after the player has edited preferences without
        // reapplying the existing car. Preserve the profile actually installed.
        private static readonly Dictionary<TrainCar, InstalledProfile> lastApplied = new Dictionary<TrainCar, InstalledProfile>();
        private static readonly Dictionary<string, AppliedState> applied = new Dictionary<string, AppliedState>(StringComparer.Ordinal);
        private static readonly HashSet<string> failed = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> waitingSince = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings {
            TypeNameHandling = TypeNameHandling.None, MaxDepth = 8,
            MissingMemberHandling = MissingMemberHandling.Error
        };

        internal static string Status { get; set; }
        internal static long SessionEpoch => sessionEpoch;
        internal static bool IsHost => role == Role.Host;
        internal static bool IsClient => role == Role.Client || role == Role.Blocked;
        // A connected (or host-rejected) client. Not the lock held during an online
        // session whose optional bridge did not start: that player may be the host.
        internal static bool IsConfirmedClient => role == Role.Client || role == Role.Blocked && !bridgeStartupBlocked;
        internal static bool IsSimulationAuthority => role == Role.Offline || role == Role.Host || hostWithoutBridge;
        internal static bool ApplyingRemote => applyingCar != null;
        internal static bool InSession => role != Role.Offline;
        internal static Action<string> BroadcastState;
        internal static Action<string, int, long> SendRequest;
        internal static Action<string> ReportFailure;
        internal static Action DrawNetworkGUI;

        internal static string BuildIdentity
        {
            get
            {
                if (buildIdentity == null)
                {
                    using (var sha = SHA256.Create())
                    {
                        string Digest(string path) => File.Exists(path)
                            ? BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "") : "missing";
                        var parts = new List<string> { "RearrangedS282.dll:" + Digest(typeof(Main).Assembly.Location) };
                        foreach (string relative in new[] { "RearrangedS282.Multiplayer.dll", "assets/s282_drivetrain", "assets/franklin_casing.obj", "assets/steam_manifold.obj", "assets/steam_transfer.obj" })
                            parts.Add(relative + ":" + Digest(Path.Combine(Main.ModPath, relative)));
                        // Identical DLLs with stale or replaced meshes can still
                        // produce different running gear. Hash the runtime assets
                        // once too; paths/settings/docs never enter the identity.
                        string fingerprint = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("|", parts)))).Replace("-", "");
                        buildIdentity = Main.RunningVersion + ":" + fingerprint;
                    }
                }
                return buildIdentity;
            }
        }

        internal static void Initialize()
        {
            // Retry after UMM has finished loading its mods. No MPAPI type is resolved
            // at all in single player; the optional assembly is loaded explicitly.
            TryLoadBridge();
        }

        private static void ObserveCarDeletion()
        {
            var current = CarSpawner.Instance;
            if (ReferenceEquals(current, observedSpawner)) return;
            // This native event runs before both pool return and unpooled
            // destruction, including world unload. A destroyed old singleton
            // still has its managed event, so detach by reference identity.
            if (!ReferenceEquals(observedSpawner, null)) observedSpawner.CarAboutToBeDeleted -= Forget;
            observedSpawner = current;
            if (current != null) current.CarAboutToBeDeleted += Forget;
        }

        private static void TryLoadBridge()
        {
            if (bridgeLoaded) return;
            // UMM completes its mod list before loading any mod and never adds to
            // it later, so search once. Only Active can change while running.
            if (!multiplayerSearched)
            {
                multiplayerMod = UnityModManager.FindMod("Multiplayer");
                multiplayerSearched = true;
            }
            if (multiplayerMod == null) return;
            if (!multiplayerMod.Active)
            {
                // Failed optional startup must not leave ordinary single player
                // locked after Multiplayer is disabled. A loaded adapter handles
                // its real native server/client stop events itself.
                bridgeAttempts = 0;
                nextBridgeAttempt = 0;
                if (bridgeFailure != null)
                {
                    bridgeFailure = null;
                    EndSession();
                }
                return;
            }
            if (bridgeAttempts >= 15 || Time.unscaledTime < nextBridgeAttempt) { FollowSessionWithoutBridge(); return; }
            bridgeAttempts++;
            nextBridgeAttempt = Time.unscaledTime + 2f;
            try
            {
                var assembly = Assembly.LoadFrom(Path.Combine(Main.ModPath, "RearrangedS282.Multiplayer.dll"));
                assembly.GetType("RearrangedS282.Multiplayer.Bridge", true).GetMethod("Init", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
                bridgeLoaded = true;
                bridgeStartupBlocked = hostWithoutBridge = false;
                bridgeFailure = null;
            }
            catch (Exception ex)
            {
                string cause = BridgeFailureReason(ex);
                bridgeFailure = bridgeAttempts < 15 ? "Waiting for Multiplayer integration: " + cause + " Retrying."
                    : "Multiplayer integration could not start: " + cause + " See Player.log and restart after correcting the load error.";
                FollowSessionWithoutBridge();
                if (bridgeAttempts == 1 || bridgeAttempts == 15) Main.Logger.LogException(Status, ex);
            }
        }

        // Without its bridge the mod cannot share arrangements, so an online session stays
        // locked. Single player has nothing to share and keeps every feature.
        private static void FollowSessionWithoutBridge()
        {
            if (bridgeFailure == null) return;
            var session = NativeSession.Current();
            var wanted = session == NativeSession.Kind.None ? Role.Offline : Role.Blocked;
            if (role != wanted) ClearSession();
            role = wanted;
            bridgeStartupBlocked = wanted == Role.Blocked;
            hostWithoutBridge = session == NativeSession.Kind.Host;
            Status = bridgeFailure + (bridgeStartupBlocked ? " Arrangement changes are locked in this online session."
                : " Single player is not affected. Do not use rearranged S282s online until this is corrected.");
        }

        // DV Multiplayer's own view of the session, read by name because the core never
        // references its API. It also runs a server and client for single player.
        private static class NativeSession
        {
            internal enum Kind { None, Host, Client }
            private static Func<object> server, client, instance;
            private static PropertyInfo singlePlayer;
            private static int searchedAttempt;

            internal static Kind Current()
            {
                try
                {
                    // The API may load after this mod. Look again with each bridge attempt only.
                    if (server == null)
                    {
                        if (searchedAttempt == bridgeAttempts) return Kind.None;
                        searchedAttempt = bridgeAttempts;
                        var api = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "MultiplayerAPI")
                            .Select(a => a.GetType("MPAPI.MultiplayerAPI", false)).FirstOrDefault(t => t != null);
                        if (api == null) return Kind.None;
                        Func<object> Reader(string name) => (Func<object>)Delegate.CreateDelegate(typeof(Func<object>), api.GetProperty(name).GetGetMethod());
                        singlePlayer = api.GetProperty("Instance").PropertyType.GetProperty("IsSinglePlayer");
                        client = Reader("Client"); instance = Reader("Instance"); server = Reader("Server");
                    }
                    if (server() == null) return client() == null ? Kind.None : Kind.Client;
                    return instance() is object api2 && singlePlayer != null && (bool)singlePlayer.GetValue(api2) ? Kind.None : Kind.Host;
                }
                // An API this build cannot read says nothing about a session.
                catch (Exception) { return Kind.None; }
            }
        }

        private static string BridgeFailureReason(Exception error)
        {
            while ((error is TargetInvocationException || error is TypeInitializationException) && error.InnerException != null)
                error = error.InnerException;
            if (error is ReflectionTypeLoadException types && types.LoaderExceptions?.FirstOrDefault(e => e != null) is Exception loader)
                return BridgeFailureReason(loader);
            if (error is FileNotFoundException missing)
            {
                string name = missing.FileName ?? "";
                if (name.IndexOf("RearrangedS282.Multiplayer", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Missing RearrangedS282.Multiplayer.dll; reinstall the complete " + Main.RunningVersion + " ZIP.";
                if (name.IndexOf("MultiplayerAPI", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "MultiplayerAPI.dll is unavailable; check DV Multiplayer's installation and UMM load errors.";
            }
            if (error is InvalidOperationException && error.Message == "Multiplayer API is not ready.")
                return "DV Multiplayer's API is not ready; check its UMM load status and Player.log.";
            string detail = error.GetType().Name + ": " + error.Message.Replace('\r', ' ').Replace('\n', ' ');
            return detail.Length > 240 ? detail.Substring(0, 240) + "..." : detail;
        }

        internal static void BeginHost()
        {
            ClearSession();
            role = Role.Host;
            sessionEpoch = lastHostEpoch = Math.Max(DateTime.UtcNow.Ticks, checked(lastHostEpoch + 1));
            Status = "Hosting; all matching players can use their wheel-arranger radios.";
            foreach(var car in Cars().Where(ValidCar).ToArray())OnApplied(car,ConventionalSpawn.SelectedId(car));
        }

        internal static void BeginClient()
        {
            ClearSession();
            role = Role.Client;
            Status = "Connecting; arrangement changes are locked until the host accepts this build.";
        }

        internal static void EndSession()
        {
            ClearSession();
            role = Role.Offline;
            Status = null;
        }

        private static void ClearSession()
        {
            states.Clear(); profiles.Clear(); preparing.Clear(); applied.Clear(); failed.Clear();
            waitingSince.Clear();
            sessionEpoch = 0;
            retainedTombstones = 0;
            applyingCar = null;
            accepted = canChange = false;
            BroadcastState = null; SendRequest = null; ReportFailure = null;
            DrawNetworkGUI = null;
            nextTick = 0;
            bridgeStartupBlocked = hostWithoutBridge = false;
            ClearPhysicalSession();
        }

        internal static void AcceptClient(bool allowed, string message)
        {
            if (role != Role.Client) return;
            accepted = true;
            canChange = allowed;
            Status = message;
        }

        internal static void RejectClient(string message)
        {
            if (role != Role.Client && role != Role.Blocked) return;
            accepted = canChange = false;
            role = Role.Blocked;
            Status = message;
        }

        internal static bool DeferAutomatic(TrainCar car) => IsClient;

        internal static Settings SettingsFor(TrainCar car)
        {
            if (car != null && !string.IsNullOrEmpty(car.CarGUID))
            {
                if (preparing.TryGetValue(car.CarGUID, out var pending)) return pending;
                if (InSession && profiles.TryGetValue(car.CarGUID, out var profile)) return profile;
            }
            return Main.settings;
        }

        internal static bool BeforeSwitch(TrainCar car, int id)
        {
            if (IsClient) return accepted && ReferenceEquals(car, applyingCar);
            if (car != null && !string.IsNullOrEmpty(car.CarGUID))
                preparing[car.CarGUID] = CloneSettings(Main.settings);
            return true;
        }

        internal static void OnApplied(TrainCar car, int id)
        {
            if (!ValidCar(car) || !WheelArrangement.IsSupportedId(id)) return;
            ObserveCarDeletion();
            Settings profile;
            if (preparing.TryGetValue(car.CarGUID, out var candidate)) profile = candidate;
            else if (IsClient && profiles.TryGetValue(car.CarGUID, out var replica)) profile = replica;
            else if (lastApplied.TryGetValue(car, out var installed) && string.Equals(installed.Guid, car.CarGUID, StringComparison.Ordinal)) profile = installed.Settings;
            else
            {
                profile = CloneSettings(Main.settings);
                if (IsHost && id == (int)WheelArrangementType.s282)
                {
                    // Stock can spawn through the native no-op path without an
                    // installed profile. Current preferences may have changed
                    // since then; publish the car's selected tender, not those
                    // unapplied preferences. Do not mutate saved preferences.
                    var tenderChoices = profile.poweredTenderArrangements.Where(value => value != id);
                    bool selected = car.GetComponent<WheelRearranger>()?.PoweredTenderSelected ?? false;
                    profile.poweredTenderArrangements = (selected ? tenderChoices.Concat(new[] { id }) : tenderChoices).ToArray();
                    bool removed=car.GetComponent<WheelRearranger>()?.LocomotiveTrailingTruckRemoved==true;
                    profile.removedTrailingTruckArrangements=profile.removedTrailingTruckArrangements.Where(value=>value!=id).Concat(removed?new[]{id}:Array.Empty<int>()).ToArray();
                    bool three=car.GetComponent<WheelRearranger>()?.ThreeCylinderActive==true;
                    profile.threeCylinderArrangements=profile.threeCylinderArrangements.Where(value=>value!=id).Concat(three?new[]{id}:Array.Empty<int>()).ToArray();
                }
            }
            preparing.Remove(car.CarGUID);
            lastApplied[car] = new InstalledProfile { Guid = car.CarGUID, Settings = profile };
            if (!IsHost) return;
            profiles[car.CarGUID] = profile;
            var state = new NetworkArrangement { CarGuid = car.CarGUID, Arrangement = id,
                Epoch = sessionEpoch, Revision = checked(RevisionFor(car.CarGUID) + 1), SettingsJson = SerializeSettings(profile),PhysicalJson=CapturePhysical(car,id),BoilerJson=BodyBoilerPhysics.CaptureReplicaState(car) };
            if (states.TryGetValue(car.CarGUID, out var previous) && previous.Removed) retainedTombstones--;
            states[car.CarGUID] = state;
            Publish(state);
        }

        internal static void OnSwitchFailed(TrainCar car)
        {
            if (car == null || string.IsNullOrEmpty(car.CarGUID)) return;
            preparing.Remove(car.CarGUID);
            if (car.GetComponent<WheelRearranger>()?.LastSwitchRestoredStock == true)
            {
                var stock = CloneSettings(Main.settings);
                stock.poweredTenderArrangements = Array.Empty<int>();
                stock.removedTrailingTruckArrangements=Array.Empty<int>();
                stock.trailingBogieFrameArrangements=Array.Empty<int>();
                stock.threeCylinderArrangements=Array.Empty<int>();
                preparing[car.CarGUID] = stock;
                OnApplied(car, (int)WheelArrangementType.s282);
            }
        }

        internal static void Forget(TrainCar car)
        {
            if (car == null) return;
            lastApplied.Remove(car);
            physicalReplicas.Remove(car);
            if (string.IsNullOrEmpty(car.CarGUID)) return;
            string guid = car.CarGUID;
            applied.Remove(guid); failed.Remove(guid); preparing.Remove(guid); waitingSince.Remove(guid);
            if (IsHost && states.TryGetValue(guid, out var previous) && !previous.Removed)
            {
                var removed = new NetworkArrangement { CarGuid = guid, Epoch = sessionEpoch, Revision = checked(previous.Revision + 1), Removed = true };
                states[guid] = removed;
                profiles.Remove(guid);
                Publish(removed);
                if (++retainedTombstones >= MaxRetainedTombstones) CompactHostState();
            }
        }

        private static NetworkArrangement ResetMarker() => new NetworkArrangement { Epoch = sessionEpoch, Reset = true };

        private static void CompactHostState()
        {
            // Custom packets are reliably delivered but unordered. Advancing the
            // epoch makes delayed old updates harmless without retaining every
            // deleted GUID for the lifetime of a long-running session.
            var live = states.Values.Where(s => !s.Removed).ToArray();
            sessionEpoch = lastHostEpoch = checked(Math.Max(sessionEpoch, lastHostEpoch) + 1);
            states.Clear();
            retainedTombstones = 0;
            foreach (var state in live) { state.Epoch = sessionEpoch; states[state.CarGuid] = state; }
            Publish(ResetMarker());
            foreach (var state in live) Publish(state);
            try{HostEpochChanged?.Invoke();}
            catch(Exception ex){Main.Logger.LogException("Native spawn-profile epoch renewal failed; affected guests must reconnect.",ex);}
        }

        private static void Publish(NetworkArrangement state)
        {
            try { BroadcastState?.Invoke(JsonConvert.SerializeObject(state, JsonSettings)); }
            catch (Exception ex) { Main.Logger.LogException("Arrangement applied, but its multiplayer update could not be sent", ex); }
        }

        internal static long RevisionFor(string guid) => guid != null && states.TryGetValue(guid, out var state) ? state.Revision : 0;
        internal static IEnumerable<string> Snapshot() => sessionEpoch > 0
            ? new[] { ResetMarker() }.Concat(states.Values).Select(s => JsonConvert.SerializeObject(s, JsonSettings)).ToArray()
            : Array.Empty<string>();
        internal static IEnumerable<string> SnapshotFor(string guid) => guid != null && states.TryGetValue(guid, out var state)
            ? new[] { JsonConvert.SerializeObject(state, JsonSettings) } : Array.Empty<string>();

        internal static bool RequestChange(TrainCar car, int id, out string reason)
        {
            reason = null;
            if (id == (int)WheelArrangementType.s264T && !TankVehicle.Available)
            { reason = "The 2-6-4T requires Custom Car Loader and single player."; return false; }
            if (!ValidCar(car) || !S282Target.CanModify(car) || !WheelArrangement.IsSupportedId(id)) { reason = "Select an eligible S282; complete native restoration and servicing first."; return false; }
            if (IsClient)
            {
                if (!accepted || !canChange || SendRequest == null) { reason = "The host has locked arrangement changes for this player, or this build has not been accepted."; return false; }
                try { SendRequest(car.CarGUID, id, RevisionFor(car.CarGUID)); }
                catch (Exception ex) { Main.Logger.LogException("Could not request arrangement from host", ex); reason = "The request could not be sent to the host."; return false; }
                reason = "Arrangement requested from host; wait for approval and synchronization.";
                Status = reason;
                return true;
            }
            if (IsHost) return TryHostRequest(car.CarGUID, id, RevisionFor(car.CarGUID), out reason);
            reason = TankExchange.Refusal(car, id);
            if (reason != null) return false;
            bool result = (car.GetComponent<WheelRearranger>() ?? car.gameObject.AddComponent<WheelRearranger>()).TrySwitchRadioArrangement(id);
            if (result) { ConventionalSpawn.RecordApplied(car, id); TankExchange.Request(car, id); }
            else reason = car.GetComponent<WheelRearranger>()?.LastConventionalError ?? "Stop, repair and close the regulator; let driving force and wheel slip settle first.";
            return result;
        }

        internal static bool TryHostRequest(string guid, int id, long expectedRevision, out string reason)
        {
            reason = null;
            if (!IsHost || !WheelArrangement.IsSupportedId(id) || !ValidGuid(guid)) { reason = "Invalid arrangement request."; return false; }
            if (expectedRevision != RevisionFor(guid)) { reason = "This locomotive changed since your selection. Select it again."; return false; }
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
            if (Stage2RuntimeChecks.Running) { reason = "Wait for the host's structural test to finish."; return false; }
#endif
            var car = Cars().FirstOrDefault(c => ValidCar(c) && string.Equals(c.CarGUID, guid, StringComparison.Ordinal));
            if (car == null) { reason = "The host cannot find that S282."; return false; }
            if (!S282Target.CanModify(car)) { reason = "Complete native restoration and servicing before changing this S282."; return false; }
            bool result = (car.GetComponent<WheelRearranger>() ?? car.gameObject.AddComponent<WheelRearranger>()).TrySwitchRadioArrangement(id);
            if (result) ConventionalSpawn.RecordApplied(car, id);
            else reason = car.GetComponent<WheelRearranger>()?.LastConventionalError ?? "The host refused the change: stop, repair and close the regulator; let driving force and wheel slip settle first.";
            Status = result ? "Applied " + car.ID + ": " + WheelArrangement.WheelArrangementNames[id] : reason;
            return result;
        }

        internal static void ReceiveState(string json)
        {
            if (role != Role.Client || !accepted) return;
            try
            {
                if (string.IsNullOrEmpty(json) || json.Length > MaxStateLength) throw new InvalidDataException("Arrangement message is too large or empty.");
                var state = JsonConvert.DeserializeObject<NetworkArrangement>(json, JsonSettings);
                if (state == null || state.Epoch <= 0 || (state.Reset && (state.Removed || state.CarGuid != null || state.SettingsJson != null || state.Revision != 0)) ||
                    (!state.Reset && (!ValidGuid(state.CarGuid) || state.Revision <= 0 ||
                    (!state.Removed && (!WheelArrangement.IsSupportedId(state.Arrangement) || !ValidProfile(state.SettingsJson)||!ValidPhysical(state.PhysicalJson,state.Arrangement)||!ValidBoiler(state.PhysicalJson,state.BoilerJson))))
                    ))
                    throw new InvalidDataException("Invalid host arrangement state.");
                if (state.Epoch < sessionEpoch) return;
                if (state.Epoch > sessionEpoch)
                {
                    sessionEpoch = state.Epoch;
                    states.Clear(); profiles.Clear(); applied.Clear(); failed.Clear(); waitingSince.Clear();
                    retainedTombstones = 0;
                }
                // A state may overtake its reset marker. Repeating a reset for
                // the same epoch must never erase already-received newer data.
                if (state.Reset) return;
                if (state.Revision <= RevisionFor(state.CarGuid)) return;
                if (!states.ContainsKey(state.CarGuid) && states.Count >= MaxRetainedStates)
                    throw new InvalidDataException("The host exceeded the supported arrangement snapshot size; reconnect after reducing loaded S282s.");
                if (state.Removed && (!states.TryGetValue(state.CarGuid, out var prior) || !prior.Removed)) retainedTombstones++;
                else if (!state.Removed && states.TryGetValue(state.CarGuid, out var priorLive) && priorLive.Removed) retainedTombstones--;
                states[state.CarGuid] = state;
                failed.Remove(state.CarGuid);
                waitingSince.Remove(state.CarGuid);
                if (state.Removed) { applied.Remove(state.CarGuid); profiles.Remove(state.CarGuid); }
            }
            catch (Exception ex)
            {
                FailSession("Rejected invalid host arrangement data: " + ex.Message);
            }
        }

        internal static void Tick()
        {
            TryLoadBridge();
            // Do not query a native world singleton while UMM is loading in
            // the main menu. An installed profile implies an actual live car.
            if (IsHost || role == Role.Client && accepted || lastApplied.Count != 0) ObserveCarDeletion();
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + .5f;
            // 3.x removed the only fleet-wide option (cylinder sizing), so there is
            // no automatic same-arrangement reapply on a settings change any more.
            if (IsHost)
            {
                foreach (var car in Cars().Where(ValidCar).ToArray())
                    if (!states.TryGetValue(car.CarGUID, out var known) || known.Removed)
                        OnApplied(car, ConventionalSpawn.SelectedId(car));
                return;
            }
            if (role != Role.Client || !accepted) return;
            foreach (var car in Cars().Where(ValidCar).ToArray())
            {
                if (!states.TryGetValue(car.CarGUID, out var state) || state.Removed || failed.Contains(car.CarGUID)) continue;
                if (applied.TryGetValue(car.CarGUID, out var previous) && ReferenceEquals(previous.Car, car) && previous.Revision == state.Revision) continue;
                if(!HasMaterializedPhysical(car,state))continue;
                // An exploded car legitimately retains its host arrangement,
                // but the native model/material swap must finish repair before
                // rebuilding its running gear. Leave the newest revision queued
                // and do not count wreck time toward initialization failure.
                if (!S282Target.CanModify(car) || car.isExploded || car.GetComponent<ExplosionModelHandler>()?.usingExplodedModel == true)
                {
                    waitingSince.Remove(car.CarGUID);
                    continue;
                }
                try
                {
                    if (!ReadyForRemote(car, state.Arrangement))
                    {
                        if (!waitingSince.TryGetValue(car.CarGUID, out var since)) waitingSince[car.CarGUID] = Time.unscaledTime;
                        else if (Time.unscaledTime - since >= ReplicaReadyTimeout)
                            FailReplica(car, "Native simulation, bogies or split running gear did not become ready within two minutes.");
                        if (role != Role.Client || !accepted) break;
                        continue;
                    }
                    waitingSince.Remove(car.CarGUID);
                    profiles[car.CarGUID] = DeserializeSettings(state.SettingsJson);
                    applyingCar = car;
                    if ((car.GetComponent<WheelRearranger>() ?? car.gameObject.AddComponent<WheelRearranger>()).TrySwitchStage2(state.Arrangement))
                    {
                        ConventionalSpawn.RecordApplied(car, state.Arrangement);
                        BodyLengthRestoration.CompletePresentation(car,state.Arrangement);
                        applied[car.CarGUID] = new AppliedState { Car = car, Revision = state.Revision };
                        AcknowledgePhysical?.Invoke(car.CarGUID,state.Revision);
                        Status = "Synchronized " + car.ID + ": " + WheelArrangement.WheelArrangementNames[state.Arrangement] + (canChange ? ". Radio changes allowed." : ". Radio changes locked by host.");
                    }
                    else
                    {
                        FailReplica(car, car.GetComponent<WheelRearranger>().LastConventionalError ?? "The native running gear could not be initialized.");
                    }
                }
                catch (Exception ex) { FailReplica(car, ex.Message); }
                finally { applyingCar = null; }
                if (role != Role.Client || !accepted) break;
            }
        }

        private static void FailReplica(TrainCar car, string reason)
        {
            failed.Add(car.CarGUID);
            FailSession("Could not synchronize " + car.ID + ": " + reason + ". Send the host your Player.log; reload before driving this locomotive.");
        }

        private static void FailSession(string message)
        {
            if (role == Role.Blocked) return;
            RejectClient(message);
            Main.Logger.Error(message);
            try { ReportFailure?.Invoke(message.Length > 1000 ? message.Substring(0, 1000) : message); }
            catch (Exception ex) { Main.Logger.LogException("Could not report arrangement synchronization failure to the host", ex); }
        }

        private static IEnumerable<TrainCar> Cars() => CarSpawner.Instance != null ? CarSpawner.Instance.AllCars : Enumerable.Empty<TrainCar>();
        private static bool ValidGuid(string guid) => Guid.TryParse(guid, out _);
        private static bool ValidCar(TrainCar car) => S282Target.IsCanonical(car) && car.logicCar != null && ValidGuid(car.CarGUID);
        private static bool ReadyForRemote(TrainCar car, int id) => car.entity != null && car.entity.IsConverted && car.AreBogiesFullyInitialized() &&
            car.SimController?.simFlow != null && car.SimController.drivingForce != null && car.SimController.wheelslipController != null &&
            car.SimController.tractionPortsFeeder != null && car.SimController.poweredWheels?.poweredWheels != null &&
            car.SimController.simFlow.TryGetPort("throttle.EXT_IN", out _) &&
            car.adhesionController != null && (id == (int)WheelArrangementType.s282 && !DeserializeSettings(states[car.CarGUID].SettingsJson).PoweredTenderEnabled(id) && !DeserializeSettings(states[car.CarGUID].SettingsJson).RemoveTrailingTruck(id) ||
            car.GetComponent<S282AMeshLoader>() != null && car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)") != null);

        private static string SerializeSettings(Settings settings) => JsonConvert.SerializeObject(settings, JsonSettings);
        private static Settings DeserializeSettings(string json) => JsonConvert.DeserializeObject<Settings>(json, JsonSettings);
        private static Settings CloneSettings(Settings settings)
        {
            var clone = DeserializeSettings(SerializeSettings(settings ?? new Settings()));
            // XML settings can originate from a newer catalogue. Unknown/future
            // choices must not invalidate the whole network profile. Normalize
            // this copy only, preserving the user's own saved preferences.
            clone.poweredTenderArrangements = clone.poweredTenderArrangements?.Where(PoweredTenderPolicy.Supports).Distinct().ToArray() ?? Array.Empty<int>();
            clone.removedTrailingTruckArrangements=clone.removedTrailingTruckArrangements?.Where(TruckOptions.Supports).Distinct().ToArray()??Array.Empty<int>();
            clone.trailingBogieFrameArrangements=clone.trailingBogieFrameArrangements?.Where(TrailingBogieFrameOptions.Supports).Distinct().ToArray()??Array.Empty<int>();
            clone.threeCylinderArrangements=clone.threeCylinderArrangements?.Where(ThreeCylinderPolicy.Supports).Distinct().ToArray()??Array.Empty<int>();
            return clone;
        }
        private static bool ValidProfile(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length > 16384) return false;
            var settings = DeserializeSettings(json);
            return settings != null && Enum.IsDefined(typeof(Settings.X82Options), settings.x42Options) &&
                Enum.IsDefined(typeof(Settings.X102Options), settings.x62Options) && Enum.IsDefined(typeof(Settings.X82Options), settings.x82Options) &&
                Enum.IsDefined(typeof(Settings.X102Options), settings.x102Options) &&
                (settings.poweredTenderArrangements == null || settings.poweredTenderArrangements.Length <= WheelArrangement.SupportedCount &&
                    settings.poweredTenderArrangements.All(PoweredTenderPolicy.Supports)) &&
                (settings.removedTrailingTruckArrangements==null || settings.removedTrailingTruckArrangements.Length<=WheelArrangement.SupportedCount && settings.removedTrailingTruckArrangements.All(TruckOptions.Supports)) &&
                (settings.trailingBogieFrameArrangements==null || settings.trailingBogieFrameArrangements.Length<=WheelArrangement.SupportedCount && settings.trailingBogieFrameArrangements.All(TrailingBogieFrameOptions.Supports)) &&
                (settings.threeCylinderArrangements==null || settings.threeCylinderArrangements.Length<=WheelArrangement.SupportedCount && settings.threeCylinderArrangements.All(ThreeCylinderPolicy.Supports));
        }

        internal static void Draw()
        {
            if (!InSession && Status == null) return;
            GUILayout.Label("Multiplayer: " + Status);
            if (!InSession) return;
            GUILayout.Label("The host owns arrangement settings. Changes take effect when the arrangement is applied or reapplied. Every player needs the same Rearranged S282 version.");
            DrawNetworkGUI?.Invoke();
        }

        private sealed class AppliedState { internal TrainCar Car; internal long Revision; }
        private sealed class InstalledProfile { internal string Guid; internal Settings Settings; }
    }

    internal sealed class NetworkArrangement
    {
        public long Epoch;
        public bool Reset;
        public string CarGuid;
        public int Arrangement;
        public long Revision;
        public string SettingsJson;
        public string PhysicalJson;
        public string BoilerJson;
        public bool Removed;
    }
}
#endif
