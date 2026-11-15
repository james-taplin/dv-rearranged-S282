#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RearrangedS282
{
    internal static partial class MultiplayerSync
    {
        internal static Func<TrainCar,string> CheckPhysicalChange;
        internal static Action<TrainCar> RebuildPhysicalReplicas;
        internal static Action<string,long> AcknowledgePhysical;
        internal static Action HostEpochChanged;
        // Runtime capability, retained across session resets. Native MP clients
        // discard their local saved world instead of restoring it.
        internal static Func<bool> NativeClientReplacesSavedWorld;
        private static readonly Dictionary<TrainCar,string> physicalReplicas=new Dictionary<TrainCar,string>();
        private static void ClearPhysicalSession()
        {physicalReplicas.Clear();CheckPhysicalChange=null;RebuildPhysicalReplicas=null;AcknowledgePhysical=null;HostEpochChanged=null;}
        internal static string PhysicalChangeReadiness(TrainCar car)
            => !IsHost?null:CheckPhysicalChange?.Invoke(car)??(RebuildPhysicalReplicas==null?"Multiplayer physical restoration is not ready.":null);
        internal static void PhysicalCommitted(TrainCar car)
        {
            if(!IsHost)return;
            // Native replica teardown/spawn retains the host car and restores
            // client geometry before native saved couplings. No replica moves
            // the host's tender or normalizes boiler contents independently.
            try{RebuildPhysicalReplicas?.Invoke(car);}
            catch(Exception ex){Status="Physical conversion committed but native replica rebuilding failed; stop and reconnect guests.";Main.Logger.LogException(Status,ex);}
        }
        private static string CapturePhysical(TrainCar car,int id)
        {
            JToken data=new JObject { ["version"]=ConventionalArrangementState.SaveVersion,["arrangement"]=id };
            data=BodyLengthRestoration.SaveApplied(car,data);
            data=BodyBoilerPhysics.Save(car,data);data=BodyMassPhysics.Save(car,data);
            return data.ToString(Formatting.None);
        }
        private static bool ValidPhysical(string json,int id)
        {
            if(string.IsNullOrEmpty(json)||json.Length>8192)return false;
            var data=JObject.Parse(json);
            if(data.Properties().Any(p=>!new[]{"version","arrangement","bodyLength",BodyBoilerPhysics.SaveMember,BodyMassPhysics.SaveMember}.Contains(p.Name))||
                data["arrangement"]?.Type!=JTokenType.Integer||(int)data["arrangement"]!=id||
                data["version"]?.Type!=JTokenType.Integer||(int)data["version"]!=ConventionalArrangementState.SaveVersion)return false;
            BodyBoilerPhysics.ValidatePayload(data);BodyMassPhysics.ValidatePayload(data);BodyLengthRecipe.Read(data);
            return true;
        }
        private static bool ValidBoiler(string physical,string json)
        {
            if(JObject.Parse(physical)[BodyBoilerPhysics.SaveMember]==null)return json==null;
            if(string.IsNullOrEmpty(json)||json.Length>2048)return false;
            BodyBoilerPhysics.ValidateReplicaState(JObject.Parse(json));return true;
        }
        internal static string SpawnProfile(TrainCar car)
        {
            if(!IsHost||!ValidCar(car))throw new InvalidOperationException("Only the host can capture a native S282 spawn profile.");
            if(!states.TryGetValue(car.CarGUID,out var state)||state.Removed)
            {OnApplied(car,ConventionalSpawn.SelectedId(car));state=states[car.CarGUID];}
            var snapshot=JsonConvert.DeserializeObject<NetworkArrangement>(JsonConvert.SerializeObject(state,JsonSettings),JsonSettings);
            snapshot.BoilerJson=BodyBoilerPhysics.CaptureReplicaState(car);
            return JsonConvert.SerializeObject(snapshot,JsonSettings);
        }
        internal static bool CanMaterialize(string json,string guid)
        {
            if(role!=Role.Client||!accepted||sessionEpoch<=0)return false;
            var state=JsonConvert.DeserializeObject<NetworkArrangement>(json,JsonSettings);
            if(state==null||state.Reset||state.Removed||state.Epoch<=0||state.Revision<=0||state.CarGuid!=guid||
                !WheelArrangement.IsSupportedId(state.Arrangement)||!ValidProfile(state.SettingsJson)||!ValidPhysical(state.PhysicalJson,state.Arrangement)||!ValidBoiler(state.PhysicalJson,state.BoilerJson))
                throw new InvalidDataException("Native spawn profile does not match the accepted session and locomotive.");
            // Older revisions may supply the same immutable physical geometry;
            // latest settings still apply through Tick. Epochs must match exactly.
            if(state.Epoch!=sessionEpoch||!states.TryGetValue(guid,out var current)||current.Removed||
                !JToken.DeepEquals(JObject.Parse(current.PhysicalJson),JObject.Parse(state.PhysicalJson)))return false;
            return true;
        }
        internal static void Materialize(TrainCar car,string json)
        {
            if(!S282Target.IsCanonical(car)||!CanMaterialize(json,car.CarGUID))throw new InvalidDataException("Native network S282 has no matching physical profile.");
            var state=JsonConvert.DeserializeObject<NetworkArrangement>(json,JsonSettings);
            var data=JObject.Parse(state.PhysicalJson);
            var saved=new JObject { ["carGuid"]=car.CarGUID,["type"]=(int)DV.ThingTypes.TrainCarType.LocoSteamHeavy,
                ["simCarState"]=new JObject { [ConventionalArrangementState.SaveKey]=data } };
            using(var restore=new BodyLengthLoad.SingleRestore(saved))
            {
                BodyBoilerPhysics.RestoreBeforeNative(car,data);BodyBoilerPhysics.RestoreReplicaContents(car,data,state.BoilerJson);BodyMassPhysics.RestoreSelection(car,data);
                if(!BodyLengthLoad.RestoreEarly(car,data))throw new InvalidDataException(BodyLengthLoad.LastError);
                restore.Verify();
            }
            profiles[car.CarGUID]=DeserializeSettings(state.SettingsJson);
            physicalReplicas[car]=state.PhysicalJson;
        }
        private static bool HasMaterializedPhysical(TrainCar car,NetworkArrangement state)
            => physicalReplicas.TryGetValue(car,out var json)&&JToken.DeepEquals(JObject.Parse(json),JObject.Parse(state.PhysicalJson));
        internal static void NativeSpawnFailed(string reason)=>FailSession("Native S282 spawn restoration failed: "+reason+". Reconnect before driving.");
        internal static bool NativeRemoved(string guid)=>states.TryGetValue(guid,out var state)&&state.Removed;
        internal static bool RebuildKnown(string guid,long revision)=>states.TryGetValue(guid,out var state)&&!state.Removed&&state.Revision>=revision;
        internal static string RefreshSpawnEpoch(string json)
        {
            var snapshot=JsonConvert.DeserializeObject<NetworkArrangement>(json,JsonSettings);
            if(!IsHost||!states.TryGetValue(snapshot.CarGuid,out var live)||live.Removed||
                !JToken.DeepEquals(JObject.Parse(live.PhysicalJson),JObject.Parse(snapshot.PhysicalJson)))return null;
            snapshot.Epoch=sessionEpoch;return JsonConvert.SerializeObject(snapshot,JsonSettings);
        }
    }
}
#endif
