using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282.Multiplayer
{
    public static partial class Bridge
    {
        private sealed class PendingSpawn
        {
            internal object Client,Packet;
            internal float Since;
        }
        private static readonly Queue<PendingSpawn> nativeSpawns=new Queue<PendingSpawn>();
        private static readonly Dictionary<string,SpawnProfilePacket> spawnProfiles=new Dictionary<string,SpawnProfilePacket>();
        private static readonly Dictionary<string,SpawnProfilePacket> hostSpawnProfiles=new Dictionary<string,SpawnProfilePacket>();
        private static readonly HashSet<long> consumedTickets=new HashSet<long>();
        private static readonly Dictionary<byte,Dictionary<string,long>> spawnAcks=new Dictionary<byte,Dictionary<string,long>>();
        private static readonly Dictionary<string,string> materializing=new Dictionary<string,string>();
        private static readonly HashSet<string> spawningGuids=new HashSet<string>();
        private static readonly Dictionary<string,BodyRebuildPacket> rebuildIntents=new Dictionary<string,BodyRebuildPacket>();
        private static readonly Dictionary<string,BodyRebuildPacket> hostRebuildIntents=new Dictionary<string,BodyRebuildPacket>();
        private static readonly Dictionary<string,long> completedRebuilds=new Dictionary<string,long>();
        private static readonly Dictionary<string,ReplicaCustomization> retainedCustomization=new Dictionary<string,ReplicaCustomization>();
        private static readonly Queue<PendingSpawn> nativeDeletes=new Queue<PendingSpawn>();
        private static readonly List<TrainCar> spawningCars=new List<TrainCar>();
        private static MethodInfo nativeSpawnHandler,nativeSendSpawns,nativeDeleteReplica,nativeDeleteHandler,nativeWorldLoadPrefix,nativeTryGet,nativeLookup;
        internal const string PhysicalHarmonyId="RearrangedS282.Multiplayer.Physical";
        private static Type nativeLifecycle,nativeTrainCar;
        private static bool replaying;
        private static long nextSpawnTicket;
        private static object Read(object value,string name)
            => AccessTools.Field(value.GetType(),name)?.GetValue(value)??AccessTools.Property(value.GetType(),name)?.GetValue(value,null);
        private static Array Parts(object packet)=>(Array)Read(packet,"SpawnParts");
        private static string GuidOf(object part)=>(string)Read(part,"CarGuid");
        private static bool IsS282(object part)=>(string)Read(part,"LiveryId")=="LocoS282A";
        private static string PartKey(object part)
        {
            // Correlate the immutable native spawn geometry, not arrival order.
            // Profiles can overtake native reliable packets in the API transport.
            using(var bytes=new MemoryStream())
            using(var writer=new BinaryWriter(bytes))
            using(var sha=SHA256.Create())
            {
                writer.Write(GuidOf(part));writer.Write((string)Read(part,"CarId"));writer.Write(Convert.ToUInt16(Read(part,"NetId")));
                var p=(Vector3)Read(part,"Position");var q=(Quaternion)Read(part,"Rotation");
                writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);writer.Write(q.x);writer.Write(q.y);writer.Write(q.z);writer.Write(q.w);
                foreach(string name in new[]{"Bogie1","Bogie2"})
                {
                    var b=Read(part,name);bool derailed=(bool)Read(b,"HasDerailed"),track=(bool)Read(b,"IncludesTrackData");
                    writer.Write(Convert.ToByte(Read(b,"DataFlags")));
                    writer.Write(track?Convert.ToUInt16(Read(b,"TrackNetId")):(ushort)0);
                    writer.Write(derailed?-1d:Convert.ToDouble(Read(b,"PositionAlongTrack")));
                }
                writer.Flush();return BitConverter.ToString(sha.ComputeHash(bytes.ToArray())).Replace("-","");
            }
        }
        private static void InitializePhysicalBridge()
        {
            nativeLifecycle=AccessTools.TypeByName("Multiplayer.Components.Networking.NetworkLifecycle");
            nativeTrainCar=AccessTools.TypeByName("Multiplayer.Components.Networking.Train.NetworkedTrainCar");
            var clientType=AccessTools.TypeByName("Multiplayer.Networking.Managers.Client.NetworkClient");
            var serverType=AccessTools.TypeByName("Multiplayer.Networking.Managers.Server.NetworkServer");
            var packetType=AccessTools.TypeByName("Multiplayer.Networking.Packets.Clientbound.Train.ClientboundSpawnTrainSetPacket");
            nativeSpawnHandler=AccessTools.Method(clientType,"OnClientboundSpawnTrainSetPacket");
            nativeDeleteHandler=AccessTools.Method(clientType,"OnClientboundDestroyTrainCarPacket");
            nativeSendSpawns=AccessTools.Method(serverType,"SendSpawnTrainset");nativeDeleteReplica=AccessTools.Method(serverType,"SendDestroyTrainCar");
            var capture=AccessTools.Method(packetType,"FromTrainSet");
            nativeWorldLoadPrefix=AccessTools.Method(AccessTools.TypeByName("Multiplayer.Patches.World.CarsSaveManager_Patch"),"Load_Prefix");
            nativeTryGet=nativeTrainCar==null?null:AccessTools.Method(nativeTrainCar,"TryGet",new[]{typeof(ushort),typeof(TrainCar).MakeByRefType()});
            nativeLookup=nativeTrainCar==null?null:AccessTools.Method(nativeTrainCar,"GetTrainCarFromTrainId");
            var deletePacketType=nativeDeleteHandler?.GetParameters().FirstOrDefault()?.ParameterType;
            // Every member used later by reflection is resolved here, before any patch is applied:
            // a renamed member must refuse startup, not throw later inside a native packet handler.
            if(nativeLifecycle==null||nativeTrainCar==null||nativeSpawnHandler==null||nativeDeleteHandler==null||nativeSendSpawns==null||
                nativeDeleteReplica==null||capture==null||nativeTryGet==null||nativeLookup==null||packetType==null||deletePacketType==null||
                AccessTools.Property(packetType,"SpawnParts")?.CanWrite!=true||AccessTools.Property(packetType,"AutoCouple")?.CanWrite!=true||
                AccessTools.Property(deletePacketType,"NetId")?.CanWrite!=true)
                throw new InvalidOperationException("DV Multiplayer has an unsupported native spawn lifecycle; physical synchronization cannot start.");
            if(AccessTools.Property(nativeLifecycle,"IsClientRunning")==null||AccessTools.Method(nativeLifecycle,"IsHost")==null)
                throw new InvalidOperationException("DV Multiplayer has an unsupported native saved-world replacement lifecycle.");
            RequireNativeWorldLoadHook();
            MultiplayerSync.NativeClientReplacesSavedWorld=NativeClientWorldReplacement;
            var harmony=new Harmony(PhysicalHarmonyId);
            try
            {
                harmony.Patch(capture,postfix:new HarmonyMethod(typeof(Bridge),nameof(CapturedNativeSpawn)));
                harmony.Patch(nativeSpawnHandler,prefix:new HarmonyMethod(typeof(Bridge),nameof(ReceivingNativeSpawn)));
                harmony.Patch(nativeDeleteHandler,prefix:new HarmonyMethod(typeof(Bridge),nameof(ReceivingNativeDelete)));
                harmony.Patch(AccessTools.Method(typeof(TrainCar),nameof(TrainCar.InitializeExistingLogicCar)),prefix:new HarmonyMethod(typeof(Bridge),nameof(InitializingReplica)),postfix:new HarmonyMethod(typeof(Bridge),nameof(InitializedReplica)));
            }
            catch{RemovePhysicalPatches();throw;}
        }
        // Init retries after a failure; never leave a partial patch set to be applied again.
        internal static void RemovePhysicalPatches()=>new Harmony(PhysicalHarmonyId).UnpatchAll(PhysicalHarmonyId);
        private static bool NativeClientWorldReplacement()
        {
            var lifecycle=AccessTools.Property(nativeLifecycle,"Instance").GetValue(null,null);
            if(!(bool)Read(lifecycle,"IsClientRunning")||(bool)AccessTools.Method(nativeLifecycle,"IsHost").Invoke(lifecycle,null))return false;
            RequireNativeWorldLoadHook();return true;
        }
        private static void RequireNativeWorldLoadHook()
        {
            var patches=Harmony.GetPatchInfo(AccessTools.Method(typeof(CarsSaveManager),nameof(CarsSaveManager.Load)));
            if(nativeWorldLoadPrefix==null||patches?.Prefixes.Any(p=>p.PatchMethod==nativeWorldLoadPrefix)!=true)
                throw new InvalidOperationException("DV Multiplayer's native saved-world replacement hook is missing; refusing unchecked client loading.");
        }
        private static void ClearNativeSpawns()
        {
            // Retained inactive native attachments stay for world teardown: a failed session
            // must reconnect, never save them as removed gadgets or destroy them here.
            retainedCustomization.Clear();rebuildIntents.Clear();completedRebuilds.Clear();nativeDeletes.Clear();spawningGuids.Clear();
            nativeSpawns.Clear();spawnProfiles.Clear();consumedTickets.Clear();materializing.Clear();spawningCars.Clear();replaying=false;
        }
        private static void StartPhysicalHost()
        {
            hostSpawnProfiles.Clear();hostRebuildIntents.Clear();spawnAcks.Clear();nextSpawnTicket=0;
            MultiplayerSync.CheckPhysicalChange=PhysicalReadiness;
            MultiplayerSync.RebuildPhysicalReplicas=RebuildReplicas;
            MultiplayerSync.HostEpochChanged=RenewPhysicalEpoch;
            var registeredServer=server;
            registeredServer.RegisterSerializablePacket<SpawnAckPacket>((packet,player)=>
            {
                if(!ReferenceEquals(server,registeredServer)||!packet.Valid||player==null||!verified.Contains(player.PlayerId)||packet.Epoch!=MultiplayerSync.SessionEpoch||packet.Revision<=0||packet.Revision!=MultiplayerSync.RevisionFor(packet.Guid))return;
                if(!spawnAcks.TryGetValue(player.PlayerId,out var acks))spawnAcks[player.PlayerId]=acks=new Dictionary<string,long>();
                acks[packet.Guid]=packet.Revision;
            });
        }
        private static string PhysicalReadiness(TrainCar car)
        {
            var tender=car.rearCoupler?.coupledTo?.train;
            foreach(var vehicle in new[]{car,tender}.Where(c=>c!=null))
                if(vehicle.GetComponent(nativeTrainCar)==null||Convert.ToUInt16(Read(vehicle.GetComponent(nativeTrainCar),"NetId"))==0)
                    return "Wait for the native locomotive and tender network identities before changing body length.";
            foreach(var player in server.Players.Where(p=>p!=null))
            {
                if(player.OccupiedCar==car||player.OccupiedCar==tender&&tender!=null)return "Everyone must step off the locomotive and tender before a multiplayer body conversion.";
                if(player.IsHost)continue;
                if(!verified.Contains(player.PlayerId)||!spawnAcks.TryGetValue(player.PlayerId,out var ack)||
                    !ack.TryGetValue(car.CarGUID,out long revision)||revision!=MultiplayerSync.RevisionFor(car.CarGUID))
                    return "Wait for every guest to finish synchronizing this locomotive before changing its body.";
            }
            return null;
        }
        private static void RebuildReplicas(TrainCar car)
        {
            var lifecycle=AccessTools.Property(nativeLifecycle,"Instance").GetValue(null,null);
            var nativeServer=Read(lifecycle,"Server");
            var cars=new List<TrainCar>{car};var tender=car.rearCoupler?.coupledTo?.train;if(tender!=null)cars.Add(tender);
            var replicas=cars.Select(vehicle=>vehicle.GetComponent(nativeTrainCar)).ToArray();
            if(replicas.Any(replica=>replica==null||Convert.ToUInt16(Read(replica,"NetId"))==0))throw new InvalidOperationException("A native replica identity is missing.");
            var intent=new BodyRebuildPacket{Guid=car.CarGUID,TenderGuid=tender?.CarGUID??"",Epoch=MultiplayerSync.SessionEpoch,Revision=MultiplayerSync.RevisionFor(car.CarGUID)};
            hostRebuildIntents[car.CarGUID]=intent;server.SendSerializablePacketToAll(intent,excludeSelf:true);
            foreach(var vehicle in cars)
            {
                var networked=vehicle.GetComponent(nativeTrainCar);
                if(networked==null)throw new InvalidOperationException("Native network identity is missing for "+vehicle.ID);
                nativeDeleteReplica.Invoke(nativeServer,new object[]{networked,null});
            }
            nativeSendSpawns.Invoke(nativeServer,new object[]{cars,false,true,null});
        }
        private static void CapturedNativeSpawn(object __result)
        {
            if(server==null||!MultiplayerSync.IsHost)return;
            foreach(var part in Parts(__result))
            {
                if(!IsS282(part))continue;
                string guid=GuidOf(part);var car=CarSpawner.Instance.AllCars.FirstOrDefault(c=>c.CarGUID==guid);
                if(car==null)throw new InvalidOperationException("Native S282 spawn has no host identity.");
                var packet=new SpawnProfilePacket{Key=PartKey(part),Epoch=MultiplayerSync.SessionEpoch,Ticket=checked(++nextSpawnTicket),Json=MultiplayerSync.SpawnProfile(car)};
                if(hostSpawnProfiles.Count>=MultiplayerSync.MaxRetainedStates&&!hostSpawnProfiles.ContainsKey(packet.Key))
                    hostSpawnProfiles.Remove(hostSpawnProfiles.OrderBy(p=>p.Value.Ticket).First().Key);
                hostSpawnProfiles[packet.Key]=packet;
                server.SendSerializablePacketToAll(packet,excludeSelf:true);
            }
        }
        private static void SendSpawnProfiles(MPAPI.Interfaces.IPlayer player)
        {
            foreach(var pair in hostSpawnProfiles.ToArray())
            {
                var json=MultiplayerSync.RefreshSpawnEpoch(pair.Value.Json);
                if(json==null){hostSpawnProfiles.Remove(pair.Key);continue;}
                pair.Value.Json=json;pair.Value.Epoch=MultiplayerSync.SessionEpoch;server.SendSerializablePacketToPlayer(pair.Value,player);
            }
            foreach(var pair in hostRebuildIntents.ToArray())
                if(MultiplayerSync.RebuildKnown(pair.Value.Guid,pair.Value.Revision))
                {pair.Value.Epoch=MultiplayerSync.SessionEpoch;server.SendSerializablePacketToPlayer(pair.Value,player);}
                else hostRebuildIntents.Remove(pair.Key);
        }
        private static void RenewPhysicalEpoch()
        {
            if(server==null)return;
            foreach(var player in server.Players.Where(p=>p!=null&&!p.IsHost&&verified.Contains(p.PlayerId)))SendSpawnProfiles(player);
        }
        private static void ReceiveSpawnProfile(SpawnProfilePacket packet)
        {
            if(!packet.Valid||packet.Key.Length!=64||packet.Epoch<MultiplayerSync.SessionEpoch||consumedTickets.Contains(packet.Ticket))return;
            if(spawnProfiles.Count>=MultiplayerSync.MaxRetainedStates&&!spawnProfiles.ContainsKey(packet.Key))
            {MultiplayerSync.NativeSpawnFailed("The native spawn-profile buffer exceeded its limit");return;}
            if(!spawnProfiles.TryGetValue(packet.Key,out var previous)||previous.Ticket<packet.Ticket||previous.Ticket==packet.Ticket&&previous.Epoch<packet.Epoch)
                spawnProfiles[packet.Key]=new SpawnProfilePacket{Epoch=packet.Epoch,Ticket=packet.Ticket,Key=packet.Key,Json=packet.Json};
        }
        private static bool ReceivingNativeSpawn(object __instance,object packet)
        {
            if(replaying||!MultiplayerSync.IsClient)return true;
            // Later sets queue behind a held S282 set, so native spawn order (and auto-coupling) is kept.
            if(nativeSpawns.Count==0&&!Parts(packet).Cast<object>().Any(IsS282))return true;
            if(nativeSpawns.Count>=256){MultiplayerSync.NativeSpawnFailed("Too many native spawn groups are waiting for profiles");return false;}
            // Native's packet instance is reused. Retain its immutable parts in
            // a new packet, and replay the complete handler including its load
            // counter only after the cohort's profiles are available.
            var copy=Activator.CreateInstance(packet.GetType());
            AccessTools.Property(packet.GetType(),"SpawnParts").SetValue(copy,Parts(packet).Clone(),null);
            AccessTools.Property(packet.GetType(),"AutoCouple").SetValue(copy,Read(packet,"AutoCouple"),null);
            nativeSpawns.Enqueue(new PendingSpawn{Client=__instance,Packet=copy,Since=Time.unscaledTime});return false;
        }
        private static void InitializedReplica(TrainCar __instance)
        {
            if(!replaying||!spawningGuids.Contains(__instance.CarGUID))return;
            if(!spawningCars.Contains(__instance))spawningCars.Add(__instance);
            if(materializing.TryGetValue(__instance.CarGUID,out var profile))
            {MultiplayerSync.Materialize(__instance,profile);completedRebuilds[__instance.CarGUID]=(long)JObject.Parse(profile)["Revision"];}
            if(retainedCustomization.TryGetValue(__instance.CarGUID,out var snapshot))
            {snapshot?.Restore(__instance);retainedCustomization.Remove(__instance.CarGUID);}
            rebuildIntents.Remove(__instance.CarGUID);
        }
        private static void InitializingReplica(TrainCar __instance,string __1)
        {if(replaying&&spawningGuids.Contains(__1)&&!spawningCars.Contains(__instance))spawningCars.Add(__instance);}
        private static TrainCar NativeCar(object packet)
        {
            var args=new object[]{Read(packet,"NetId"),null};return (bool)nativeTryGet.Invoke(null,args)?args[1] as TrainCar:null;
        }
        private static void ReceiveRebuildIntent(BodyRebuildPacket packet)
        {
            if(!packet.Valid||!System.Guid.TryParse(packet.Guid,out _)||packet.TenderGuid!=""&&!System.Guid.TryParse(packet.TenderGuid,out _))return;
            if(packet.Epoch<MultiplayerSync.SessionEpoch)return;
            if(completedRebuilds.TryGetValue(packet.Guid,out long completed)&&completed>=packet.Revision)return;
            if(rebuildIntents.TryGetValue(packet.Guid,out var old)&&
                (old.Epoch>packet.Epoch||old.Epoch==packet.Epoch&&old.Revision>=packet.Revision))return;
            if(rebuildIntents.Count>=MultiplayerSync.MaxRetainedStates){MultiplayerSync.NativeSpawnFailed("Too many native replica rebuild intents");return;}
            rebuildIntents[packet.Guid]=packet;if(packet.TenderGuid!="")rebuildIntents[packet.TenderGuid]=packet;
        }
        private static bool ReceivingNativeDelete(object __instance,object packet)
        {
            if(replaying||!MultiplayerSync.IsClient)return true;
            var car=NativeCar(packet);
            // A car not spawned yet may be in a held spawn set: keep the delete until that set
            // has replayed, or native would drop it now and the replay would resurrect the car.
            if(car==null&&nativeSpawns.Count==0&&nativeDeletes.Count==0)return true;
            if(car!=null&&car.carLivery?.id!="LocoS282A"&&!rebuildIntents.ContainsKey(car.CarGUID)&&nativeDeletes.Count==0)return true;
            if(nativeDeletes.Count>=256){MultiplayerSync.NativeSpawnFailed("Too many native deletions are waiting for profile ownership");return false;}
            var copy=Activator.CreateInstance(packet.GetType());AccessTools.Property(packet.GetType(),"NetId").SetValue(copy,Read(packet,"NetId"),null);
            nativeDeletes.Enqueue(new PendingSpawn{Client=__instance,Packet=copy,Since=Time.unscaledTime});return false;
        }
        private static void TickNativeDeletes()
        {
            while(nativeDeletes.Count>0)
            {
                var pending=nativeDeletes.Peek();var car=NativeCar(pending.Packet);
                if(Time.unscaledTime-pending.Since>MultiplayerSync.ReplicaReadyTimeout)throw new InvalidDataException("Native replica deletion readiness timed out");
                // Unknown car while spawn sets are held: let them replay first (TickNativeSpawns
                // continues after this returns), then delete the car they created.
                if(car==null&&nativeSpawns.Count>0)return;
                if(car!=null)
                {
                    rebuildIntents.TryGetValue(car.CarGUID,out var intent);
                    if(MultiplayerSync.NativeRemoved(car.CarGUID)||intent!=null&&MultiplayerSync.NativeRemoved(intent.Guid))
                        rebuildIntents.Remove(car.CarGUID);
                    else if(intent!=null)
                    {
                        if(intent.Epoch!=MultiplayerSync.SessionEpoch||!MultiplayerSync.RebuildKnown(intent.Guid,intent.Revision))return;
                        retainedCustomization[car.CarGUID]=ReplicaCustomization.Capture(car);
                    }
                    else if(car.carLivery?.id=="LocoS282A"&&!MultiplayerSync.NativeRemoved(car.CarGUID))
                    {
                        if(Time.unscaledTime-pending.Since>MultiplayerSync.ReplicaReadyTimeout)throw new InvalidDataException("Native S282 deletion has no matching removal or rebuild state");
                        return;
                    }
                }
                replaying=true;try{nativeDeleteHandler.Invoke(pending.Client,new[]{pending.Packet});}finally{replaying=false;}
                nativeDeletes.Dequeue();
            }
        }
        private static void TickNativeSpawns()
        {
            if(client==null||rejected||!MultiplayerSync.IsClient)return;
            try
            {
                TickNativeDeletes();if(nativeSpawns.Count==0)return;
                var pending=nativeSpawns.Peek();
                materializing.Clear();
                if(Time.unscaledTime-pending.Since>MultiplayerSync.ReplicaReadyTimeout)throw new InvalidDataException("Native spawn readiness timed out");
                var lookup=nativeLookup;
                foreach(var part in Parts(pending.Packet))
                {
                    var arguments=new object[]{Read(part,"CarId"),null};
                    if((bool)lookup.Invoke(null,arguments))return; // Native deferred destruction must finish first.
                }
                foreach(var part in Parts(pending.Packet))
                {
                    if(!IsS282(part))continue;
                    if(!spawnProfiles.TryGetValue(PartKey(part),out var profile)||!MultiplayerSync.CanMaterialize(profile.Json,GuidOf(part)))
                    {
                        if(Time.unscaledTime-pending.Since>MultiplayerSync.ReplicaReadyTimeout)throw new InvalidDataException("A matching host profile did not arrive before native coupling");
                        return;
                    }
                    materializing.Add(GuidOf(part),profile.Json);
                }
                spawningGuids.Clear();foreach(var part in Parts(pending.Packet))spawningGuids.Add(GuidOf(part));
                replaying=true;spawningCars.Clear();nativeSpawnHandler.Invoke(pending.Client,new[]{pending.Packet});
                foreach(var guid in materializing.Keys)
                    if(!spawningCars.Any(c=>c!=null&&c.CarGUID==guid))throw new InvalidDataException("Native spawn handler did not materialize every required S282");
                foreach(var part in Parts(pending.Packet))if(IsS282(part))
                {
                    string key=PartKey(part);var profile=spawnProfiles[key];
                    consumedTickets.Add(profile.Ticket);spawnProfiles.Remove(key);
                }
                if(consumedTickets.Count>MultiplayerSync.MaxRetainedStates*2)throw new InvalidDataException("Reconnect to renew the native spawn ticket window");
                nativeSpawns.Dequeue();spawningCars.Clear();
            }
            catch(Exception ex)
            {
                foreach(var car in spawningCars.Where(c=>c!=null).ToArray())
                    try
                    {
                        if(!string.IsNullOrEmpty(car.CarGUID))retainedCustomization[car.CarGUID]=ReplicaCustomization.Capture(car);
                        car.uniqueCar=false;
                        if(car.logicCar!=null)CarSpawner.Instance.DeleteCar(car);
                        else {if(car.interior!=null)UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);}
                    }
                    catch(Exception cleanup){Main.Logger.LogException("Native failed replica cleanup",cleanup);}
                ClearNativeSpawns();MultiplayerSync.NativeSpawnFailed(ex.InnerException?.Message??ex.Message);
            }
            finally{replaying=false;materializing.Clear();spawningGuids.Clear();}
        }
    }
}
