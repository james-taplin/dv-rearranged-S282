using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HarmonyLib;
using UnityEngine;

// Actual assembly/reflection boundary checks, not a network simulator.
public static class NativePhysicalProbe
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static Assembly core,bridge,mp,api,lite;
    static Type sync,bridgeType,bogieType,partType;
    static int checks;
    static readonly JArray cases=new JArray();
    static readonly string guid="33333333-3333-3333-3333-333333333333";
    static readonly string tender="44444444-4444-4444-4444-444444444444";
    static object Field(Type t,string name,object instance=null)=>t.GetField(name,All).GetValue(instance);
    static void Set(Type t,string name,object value,object instance=null)=>t.GetField(name,All).SetValue(instance,value);
    static object Read(object value,string name)=>value.GetType().GetField(name,All)?.GetValue(value)??value.GetType().GetProperty(name,All)?.GetValue(value,null);
    static object Call(Type t,string method,params object[] args)=>t.GetMethods(All).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(null,args);
    static void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
    static string Key(object part)=>(string)Call(bridgeType,"PartKey",part);
    static Type MP(string name)=>mp.GetType("Multiplayer."+name,true);
    static void Role(string role,bool accepted=true,long epoch=100)
    {
        Set(sync,"role",Enum.Parse(sync.GetField("role",All).FieldType,role));
        Set(sync,"accepted",accepted);Set(sync,"sessionEpoch",epoch);
    }
    static object New(Type type,params object[] args)=>Activator.CreateInstance(type,All,null,args,null);
    static object Bogie(string flags,double span,ushort track)
    {
        var flagType=bogieType.GetField("DataFlags").FieldType;
        return New(bogieType,Enum.Parse(flagType,flags),span,track);
    }
    static object WireBogie(object bogie)
    {
        var wt=lite.GetType("LiteNetLib.Utils.NetDataWriter",true);
        var writer=Activator.CreateInstance(wt);
        Call(bogieType,"Serialize",writer,bogie);
        var bytes=(byte[])wt.GetMethod("CopyData",Type.EmptyTypes).Invoke(writer,null);
        var rt=lite.GetType("LiteNetLib.Utils.NetDataReader",true);
        var reader=Activator.CreateInstance(rt,new object[]{bytes});
        return Call(bogieType,"Deserialize",reader);
    }
    static object Part(object first,object second)
    {
        var part=Activator.CreateInstance(partType);
        foreach(var pair in new Dictionary<string,object>{["NetId"]=(ushort)45,["LiveryId"]="LocoS282A",["CarId"]="L-036",["CarGuid"]=guid,
            ["Position"]=new Vector3(1.25f,-2.5f,345.125f),["Rotation"]=new Quaternion(.1f,.2f,.3f,.9f),["Bogie1"]=first,["Bogie2"]=second})Set(partType,pair.Key,pair.Value,part);
        return part;
    }
    static string RawBogieKey(object part)
    {
        // Negative control: the initial uncanonicalized key used these raw fields.
        using(var bytes=new MemoryStream())using(var writer=new BinaryWriter(bytes))using(var sha=SHA256.Create())
        {
            writer.Write((string)Read(part,"CarGuid"));writer.Write((string)Read(part,"CarId"));writer.Write((ushort)Read(part,"NetId"));
            var p=(Vector3)Read(part,"Position");var q=(Quaternion)Read(part,"Rotation");
            writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);writer.Write(q.x);writer.Write(q.y);writer.Write(q.z);writer.Write(q.w);
            foreach(string name in new[]{"Bogie1","Bogie2"}){var b=Read(part,name);writer.Write((ushort)Read(b,"TrackNetId"));writer.Write((double)Read(b,"PositionAlongTrack"));}
            writer.Flush();return BitConverter.ToString(sha.ComputeHash(bytes.ToArray())).Replace("-","");
        }
    }
    static void KeyChecks()
    {
        var fixedBogie=Bogie("IncludesTrackData",57.5,3);
        string normal=null,reverse=null;
        foreach(string flags in new[]{"IncludesTrackData","IncludesTrackData, TrackReversed","HasDerailed","HasDerailed, TrackReversed","None","TrackReversed"})
        {
            var b=Bogie(flags,123.5,9);var wire=WireBogie(b);var before=Part(b,fixedBogie);var after=Part(wire,WireBogie(fixedBogie));
            var key=Key(before);Check(key.Length==64&&key.All(Uri.IsHexDigit),flags+" SHA256 key format");
            Check(key==Key(after),flags+" actual native BogieData wire roundtrip key");
            Check((byte)Convert.ChangeType(Read(b,"DataFlags"),typeof(byte))==(byte)Convert.ChangeType(Read(wire,"DataFlags"),typeof(byte)),flags+" native flags retained");
            if(!(bool)Read(b,"IncludesTrackData"))Check((ushort)Read(wire,"TrackNetId")==0,flags+" unsent track canonicalized");
            if((bool)Read(b,"HasDerailed"))Check((double)Read(wire,"PositionAlongTrack")==-1d,flags+" unsent span canonicalized");
            if(flags=="IncludesTrackData")normal=key;if(flags=="IncludesTrackData, TrackReversed")reverse=key;
            if(!(bool)Read(b,"IncludesTrackData"))Check(RawBogieKey(before)!=RawBogieKey(after),flags+" raw-key negative control reproduces lost-wire-field mismatch");
            cases.Add(new JObject{["case"]=flags,["keyRoundtrip"]=true});
        }
        Check(normal!=reverse,"Track reversal is part of exact key");
        var original=Part(fixedBogie,Bogie("IncludesTrackData",58,3));var moved=Part(fixedBogie,Bogie("IncludesTrackData",58,3));
        Set(partType,"Position",new Vector3(1.25f,-2.5f,345.126f),moved);
        Check(Key(original)!=Key(moved),"Native pose difference changes key");
        Check(Key(original)!=Key(Part(Bogie("IncludesTrackData",58,3),fixedBogie)),"Bogie order changes key");
    }
    static void RetainedPacketChecks()
    {
        Role("Client");Call(bridgeType,"ClearNativeSpawns");
        var pt=MP("Networking.Packets.Clientbound.Train.ClientboundSpawnTrainSetPacket");var packet=Activator.CreateInstance(pt);
        var a=Array.CreateInstance(partType,1);a.SetValue(Part(Bogie("IncludesTrackData",2,3),Bogie("HasDerailed",44,5)),0);
        pt.GetProperty("SpawnParts").SetValue(packet,a,null);pt.GetProperty("AutoCouple").SetValue(packet,true,null);
        var clientToken=new object();Check(!(bool)Call(bridgeType,"ReceivingNativeSpawn",clientToken,packet),"Native S282 packet defers before profiles");
        var queue=Field(bridgeType,"nativeSpawns");var pending=queue.GetType().GetMethod("Peek").Invoke(queue,null);var copy=Read(pending,"Packet");
        var copyParts=(Array)Read(copy,"SpawnParts");
        Check(!ReferenceEquals(packet,copy)&&!ReferenceEquals(a,copyParts),"Retained packet and parts array independently copied");
        var retained=Key(copyParts.GetValue(0));a.SetValue(Part(Bogie("IncludesTrackData",777,3),Bogie("HasDerailed",44,5)),0);
        pt.GetProperty("AutoCouple").SetValue(packet,false,null);
        Check(Key(copyParts.GetValue(0))==retained&&(bool)Read(copy,"AutoCouple"),"Reusable native packet mutation cannot change retained pose or flag");
        Check(ReferenceEquals(Read(pending,"Client"),clientToken),"Replay retains native handler instance");
        Call(bridgeType,"ClearNativeSpawns");Role("Offline");
        Check((bool)Call(bridgeType,"ReceivingNativeSpawn",clientToken,packet),"Offline native spawn bypasses client deferral");
        cases.Add(new JObject{["case"]="native retained packet",["passed"]=true});
    }
    static JObject State(long epoch=100,long revision=4)
    {
        var settings=Activator.CreateInstance(core.GetType("RearrangedS282.Settings",true));
        var conventional=core.GetType("RearrangedS282.ConventionalArrangementState",true);
        var physical=new JObject{["version"]=Convert.ToInt32(Field(conventional,"SaveVersion")),["arrangement"]=12};
        return new JObject{["CarGuid"]=guid,["Arrangement"]=12,["Epoch"]=epoch,["Revision"]=revision,
            ["SettingsJson"]=JsonConvert.SerializeObject(settings),["PhysicalJson"]=physical.ToString(Formatting.None)};
    }
    static void InstallState(JObject state)
    {
        var states=(IDictionary)Field(sync,"states");states.Clear();
        var type=core.GetType("RearrangedS282.NetworkArrangement",true);states.Add(guid,JsonConvert.DeserializeObject(state.ToString(),type));
    }
    static void MaterializationFences()
    {
        var state=State();InstallState(state);var json=state.ToString(Formatting.None);
        Role("Offline");Check(!(bool)Call(sync,"CanMaterialize",json,guid),"Offline cannot materialize network profile");
        Role("Host");Check(!(bool)Call(sync,"CanMaterialize",json,guid),"Host cannot materialize client profile");
        Role("Client",false);Check(!(bool)Call(sync,"CanMaterialize",json,guid),"Unaccepted client cannot materialize profile");
        Role("Client");Check((bool)Call(sync,"CanMaterialize",json,guid),"Accepted current-epoch exact profile accepted");
        var old=(JObject)state.DeepClone();old["Epoch"]=99;Check(!(bool)Call(sync,"CanMaterialize",old.ToString(),guid),"Old epoch profile refused");
        old["Epoch"]=101;Check(!(bool)Call(sync,"CanMaterialize",old.ToString(),guid),"Future epoch profile waits for accepted state");
        old["Epoch"]=100;old["Revision"]=3;Check((bool)Call(sync,"CanMaterialize",old.ToString(),guid),"Older revision with identical physical snapshot accepted deliberately");
        bool refused=false;try{Call(sync,"CanMaterialize",json,tender);}catch(TargetInvocationException ex){refused=ex.InnerException is InvalidDataException;}
        Check(refused,"Companion cannot restore another GUID");
        cases.Add(new JObject{["case"]="physical materialization fences",["passed"]=true});
    }
    sealed class InterfaceProxy:RealProxy
    {
        public readonly Dictionary<string,Delegate> callbacks=new Dictionary<string,Delegate>();
        public readonly List<object[]> sent=new List<object[]>();
        public readonly List<string> events=new List<string>();
        public object players;
        public byte id=7;
        public bool host;
        public InterfaceProxy(Type type):base(type){}
        public override IMessage Invoke(IMessage message)
        {
            var call=(IMethodCallMessage)message;object result=null;
            if(call.MethodName=="RegisterSerializablePacket")callbacks[((MethodInfo)call.MethodBase).GetGenericArguments()[0].Name]=(Delegate)call.Args[0];
            else if(call.MethodName=="SendSerializablePacketToPlayer"){sent.Add((object[])call.Args.Clone());events.Add(call.Args[0].GetType().Name);}
            else if(call.MethodName=="get_Players")result=players;
            else if(call.MethodName=="get_PlayerId")result=id;
            else if(call.MethodName=="get_IsHost")result=host;
            else if(call.MethodName=="get_IsLoaded")result=false;
            else if(call.MethodName=="get_Username"||call.MethodName=="get_DisplayName")result="controlled peer";
            return new ReturnMessage(result,null,0,call.LogicalCallContext,call);
        }
    }
    static object WirePacket(object packet)
    {
        var type=packet.GetType();
        using(var memory=new MemoryStream())
        {
            using(var writer=new BinaryWriter(memory,System.Text.Encoding.UTF8,true))type.GetMethod("Serialize").Invoke(packet,new object[]{writer});
            memory.Position=0;var copy=Activator.CreateInstance(type);using(var reader=new BinaryReader(memory))type.GetMethod("Deserialize").Invoke(copy,new object[]{reader});
            Check((bool)Read(copy,"Valid"),type.Name+" actual binary packet roundtrip valid");return copy;
        }
    }
    static object SpawnPacket(string key,string json,long epoch=100,long ticket=41)
    {
        var type=bridge.GetType("RearrangedS282.Multiplayer.SpawnProfilePacket",true);var packet=Activator.CreateInstance(type);
        Set(type,"Key",key,packet);Set(type,"Json",json,packet);Set(type,"Ticket",ticket,packet);
        var epochField=type.GetField("Epoch",All);Check(epochField!=null,"Spawn companion has explicit epoch");epochField.SetValue(packet,epoch);
        return WirePacket(packet);
    }
    static object Packet(string name,long epoch=100,long revision=4)
    {
        var type=bridge.GetType("RearrangedS282.Multiplayer."+name,true);var packet=Activator.CreateInstance(type);
        Set(type,"Guid",guid,packet);Set(type,"Revision",revision,packet);
        var epochField=type.GetField("Epoch",All);Check(epochField!=null,name+" contains explicit epoch fence");epochField.SetValue(packet,epoch);
        if(name=="BodyRebuildPacket")Set(type,"TenderGuid",tender,packet);
        using(var memory=new MemoryStream())
        {
            using(var writer=new BinaryWriter(memory,System.Text.Encoding.UTF8,true))type.GetMethod("Serialize").Invoke(packet,new object[]{writer});
            memory.Position=0;var copy=Activator.CreateInstance(type);using(var reader=new BinaryReader(memory))type.GetMethod("Deserialize").Invoke(copy,new object[]{reader});
            Check((bool)Read(copy,"Valid"),name+" actual binary packet roundtrip valid");return copy;
        }
    }
    static void AuthorityFences()
    {
        Role("Host");InstallState(State());var verified=Field(bridgeType,"verified");verified.GetType().GetMethod("Add").Invoke(verified,new object[]{(byte)7});
        var proxy=new InterfaceProxy(api.GetType("MPAPI.Interfaces.IServer",true));var server=proxy.GetTransparentProxy();Set(bridgeType,"server",server);
        Call(bridgeType,"StartPhysicalHost");var peer=new InterfaceProxy(api.GetType("MPAPI.Interfaces.IPlayer",true)).GetTransparentProxy();
        var handler=proxy.callbacks["SpawnAckPacket"];var acks=(IDictionary)Field(bridgeType,"spawnAcks");
        handler.DynamicInvoke(Packet("SpawnAckPacket",99),peer);Check(acks.Count==0,"Old epoch ack cannot unlock physical conversion");
        handler.DynamicInvoke(Packet("SpawnAckPacket",100,3),peer);Check(acks.Count==0,"Old revision ack cannot unlock physical conversion");
        handler.DynamicInvoke(Packet("SpawnAckPacket"),peer);Check(acks.Count==1,"Current accepted peer ack recorded");
        acks.Clear();Set(bridgeType,"server",new InterfaceProxy(api.GetType("MPAPI.Interfaces.IServer",true)).GetTransparentProxy());
        handler.DynamicInvoke(Packet("SpawnAckPacket"),peer);Check(acks.Count==0,"Old server callback cannot acknowledge replacement session");
        Set(bridgeType,"server",null);Role("Client");Call(bridgeType,"ClearNativeSpawns");InstallState(State());
        var intents=(IDictionary)Field(bridgeType,"rebuildIntents");
        Call(bridgeType,"ReceiveRebuildIntent",Packet("BodyRebuildPacket",99));Check(intents.Count==0,"Old epoch intent cannot retain native attachments");
        Call(bridgeType,"ReceiveRebuildIntent",Packet("BodyRebuildPacket"));Check(intents.Contains(guid)&&intents.Contains(tender),"Current intent retains exact loco and tender identities");
        Call(bridgeType,"ClearNativeSpawns");cases.Add(new JObject{["case"]="ack and rebuild intent authority fences",["passed"]=true});
    }
    static void CompactionRecovery()
    {
        Role("Host");InstallState(State());
        var playerType=api.GetType("MPAPI.Interfaces.IPlayer",true);
        var peerProxy=new InterfaceProxy(playerType);var peer=peerProxy.GetTransparentProxy();
        var other=new InterfaceProxy(playerType){id=8}.GetTransparentProxy();
        var host=new InterfaceProxy(playerType){id=9,host=true}.GetTransparentProxy();
        var peers=Array.CreateInstance(playerType,3);peers.SetValue(peer,0);peers.SetValue(other,1);peers.SetValue(host,2);
        var serverProxy=new InterfaceProxy(api.GetType("MPAPI.Interfaces.IServer",true)){players=peers};
        Set(bridgeType,"server",serverProxy.GetTransparentProxy());
        Call(bridgeType,"StartPhysicalHost");var verified=Field(bridgeType,"verified");verified.GetType().GetMethod("Clear").Invoke(verified,null);verified.GetType().GetMethod("Add").Invoke(verified,new object[]{(byte)7});
        var key=new string('A',64);var oldJson=State().ToString(Formatting.None);
        var oldProfile=SpawnPacket(key,oldJson);var oldIntent=Packet("BodyRebuildPacket");
        var hostProfiles=(IDictionary)Field(bridgeType,"hostSpawnProfiles");hostProfiles.Add(key,oldProfile);
        var stale=State();stale["CarGuid"]=tender;
        hostProfiles.Add(new string('B',64),SpawnPacket(new string('B',64),stale.ToString(Formatting.None),100,42));
        var hostIntents=(IDictionary)Field(bridgeType,"hostRebuildIntents");hostIntents.Add(guid,oldIntent);
        var removedIntent=Packet("BodyRebuildPacket");Set(removedIntent.GetType(),"Guid",tender,removedIntent);hostIntents.Add(tender,removedIntent);
        var published=new List<JObject>();
        Set(sync,"BroadcastState",(Action<string>)(json=>{var state=JObject.Parse(json);published.Add(state);serverProxy.events.Add((bool?)state["Reset"]==true?"reset":"state");}));
        Call(sync,"CompactHostState");
        Check((long)sync.GetProperty("SessionEpoch",All).GetValue(null,null)==101,"Actual compaction advances host epoch");
        Check(published.Count==2&&published.All(s=>(long)s["Epoch"]==101),"Actual compaction publishes new reset and live snapshot");
        Check(serverProxy.events.SequenceEqual(new[]{"reset","state","SpawnProfilePacket","BodyRebuildPacket"}),"Native companions renew only after new authoritative state publication");
        Check(serverProxy.sent.Count==2&&serverProxy.sent.All(s=>ReferenceEquals(s[1],peer)),"Renewal sends only to current verified nonhost peer");
        Check(hostProfiles.Count==1&&hostIntents.Count==1,"Renewal prunes absent/removed identities");
        var renewedProfile=WirePacket(serverProxy.sent[0][0]);var renewedIntent=WirePacket(serverProxy.sent[1][0]);
        Check((long)Read(renewedProfile,"Epoch")==101&&(long)Read(renewedProfile,"Ticket")==41&&(long)JObject.Parse((string)Read(renewedProfile,"Json"))["Epoch"]==101,"Renewed same-ticket companion updates packet and payload epoch");
        Check((long)Read(renewedIntent,"Epoch")==101&&(long)Read(renewedIntent,"Revision")==4,"Active intent renews epoch without changing conversion revision");
        // Recreate an in-flight client cohort which had the old companion/intent
        // before the reset. Native deletion/spawning itself remains unexecuted.
        Set(bridgeType,"server",null);Role("Client");Call(bridgeType,"ClearNativeSpawns");InstallState(State());
        oldProfile=SpawnPacket(key,oldJson);oldIntent=Packet("BodyRebuildPacket");
        Call(bridgeType,"ReceiveSpawnProfile",oldProfile);Call(bridgeType,"ReceiveRebuildIntent",oldIntent);
        Role("Client",true,101);InstallState(State(101));
        Check(!(bool)Call(sync,"CanMaterialize",(string)Read(oldProfile,"Json"),guid),"Compaction never relaxes old epoch physical fence");
        Call(bridgeType,"ReceiveSpawnProfile",renewedProfile);Call(bridgeType,"ReceiveRebuildIntent",renewedIntent);
        var profiles=(IDictionary)Field(bridgeType,"spawnProfiles");var intents=(IDictionary)Field(bridgeType,"rebuildIntents");
        Check(profiles.Count==1&&(long)Read(profiles[key],"Epoch")==101&&(long)Read(profiles[key],"Ticket")==41,"Same-ticket newer epoch replaces in-flight buffered companion");
        Check((bool)Call(sync,"CanMaterialize",(string)Read(profiles[key],"Json"),guid),"Renewed in-flight profile passes strict current epoch barrier");
        Check((long)Read(intents[guid],"Epoch")==101&&(long)Read(intents[tender],"Epoch")==101,"Renewed intent replaces both in-flight loco and tender aliases");
        Call(bridgeType,"ReceiveSpawnProfile",oldProfile);Call(bridgeType,"ReceiveRebuildIntent",oldIntent);
        Check((long)Read(profiles[key],"Epoch")==101&&(long)Read(intents[guid],"Epoch")==101,"Late old epoch retransmits cannot roll back renewed buffers");
        var consumed=Field(bridgeType,"consumedTickets");consumed.GetType().GetMethod("Add").Invoke(consumed,new object[]{41L});
        Call(bridgeType,"ReceiveSpawnProfile",SpawnPacket(key,State(102).ToString(Formatting.None),102));
        Check((long)Read(profiles[key],"Epoch")==101,"Consumed ticket cannot reopen after epoch renewal");
        Call(bridgeType,"ClearNativeSpawns");
        var completed=(IDictionary)Field(bridgeType,"completedRebuilds");completed.Add(guid,4L);
        Call(bridgeType,"ReceiveRebuildIntent",Packet("BodyRebuildPacket",101));
        Check(intents.Count==0,"Epoch refresh cannot reintroduce a completed conversion intent");
        Call(bridgeType,"ReceiveRebuildIntent",Packet("BodyRebuildPacket",101,5));
        Check(intents.Count==2,"A genuinely newer conversion remains eligible after completion fence");
        Set(sync,"BroadcastState",null);Call(bridgeType,"ClearNativeSpawns");Role("Offline");
        cases.Add(new JObject{["case"]="actual compaction renewal of in-flight companion and intent",["passed"]=true});
    }
    public static IEnumerator Run(string output)
    {
        var config=JObject.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(NativePhysicalProbe).Assembly.Location),"mp-config.json")));
        var dirs=new[]{Path.GetDirectoryName((string)config["core"]),Path.GetDirectoryName((string)config["bridge"]),(string)config["nativeMp"],(string)config["managed"],Path.Combine((string)config["managed"],"UnityModManager")}
            .Concat(Directory.GetDirectories((string)config["mods"])).ToArray();
        AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{string file=new AssemblyName(e.Name).Name+".dll";var path=dirs.Select(d=>Path.Combine(d,file)).FirstOrDefault(File.Exists);return path==null?null:Assembly.LoadFrom(path);};
        core=Assembly.LoadFrom((string)config["core"]);bridge=Assembly.LoadFrom((string)config["bridge"]);
        var logger=core.GetType("RearrangedS282.Main",true).GetProperty("Logger",All);
        logger.GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(logger.PropertyType,new object[]{"MultiplayerPhysicalFixture"})});
        mp=Assembly.LoadFrom(Path.Combine((string)config["nativeMp"],"Multiplayer.dll"));api=Assembly.LoadFrom(Path.Combine((string)config["nativeMp"],"MultiplayerAPI.dll"));lite=Assembly.LoadFrom(Path.Combine((string)config["nativeMp"],"LiteNetLib.dll"));
        sync=core.GetType("RearrangedS282.MultiplayerSync",true);bridgeType=bridge.GetType("RearrangedS282.Multiplayer.Bridge",true);
        bogieType=MP("Networking.Data.Train.BogieData");partType=MP("Networking.Data.Train.TrainsetSpawnPart");
        KeyChecks();RetainedPacketChecks();MaterializationFences();NativeClientWorldReplacement();
        if((bool?)config["includeAuthority"]==true){AuthorityFences();CompactionRecovery();}
        File.WriteAllText(output,new JObject{["passed"]=true,["complete"]=true,["compatibilityPassed"]=true,["checks"]=checks,["cases"]=cases,
            ["scope"]="Actual configured core/bridge and archived native Multiplayer 0.1.16 assembly methods via reflection. Actual BogieData serialization and native packet types; controlled core session fields and MPAPI interface proxies. No native SpawnCars, rail physics, native coupling, real peer transport, inventory replication or gameplay claim. Native InitializeExistingLogicCar-before-Couple ordering inspected separately."}.ToString(Formatting.Indented));
        yield break;
    }
    static void NativeClientWorldReplacement()
    {
        Role("Client");
        var saved=new JObject{["carsData"]=new JArray(new JObject{["carGuid"]=guid,["type"]=1,
            ["simCarState"]=new JObject{["RearrangedS282"]=new JObject{["version"]=1,["arrangement"]=39,["bodyLength"]=new JObject{["revision"]=999}}}})};
        var original=saved.DeepClone();var loader=core.GetType("RearrangedS282.BodyLengthLoad+LoadingAll",true);
        var prefix=loader.GetMethod("Prefix",All);var capability=sync.GetField("NativeClientReplacesSavedWorld",All);
        capability.SetValue(null,(Func<bool>)(()=>true));var args=new object[]{saved,false,null};
        Check((bool)prefix.Invoke(null,args),"Native MP client discard path keeps its native load prefix in control");
        Check(args[2]==null,"Native MP client discard does not create a physical save-restoration batch");
        Check(JToken.DeepEquals(original,saved),"Native MP client entry does not rewrite local saved profiles");
        capability.SetValue(null,(Func<bool>)(()=>false));args=new object[]{saved,false,null};
        Check(!(bool)prefix.Invoke(null,args)&&!(bool)args[1],"A client without native saved-world replacement cannot run a standalone physical load");
        capability.SetValue(null,null);Role("Offline");
        var nativePrefix=mp.GetType("Multiplayer.Patches.World.CarsSaveManager_Patch",true).GetMethod("Load_Prefix",All);
        Set(bridgeType,"nativeWorldLoadPrefix",nativePrefix);
        bool refused=false;try{Call(bridgeType,"RequireNativeWorldLoadHook");}catch(TargetInvocationException ex){refused=ex.InnerException is InvalidOperationException;}
        Check(refused,"Missing exact native client load hook refuses the bypass contract");
        var patches=new Harmony("s282.native.client.load.contract.fixture");
        patches.Patch(AccessTools.Method(typeof(CarsSaveManager),nameof(CarsSaveManager.Load)),prefix:new HarmonyMethod(nativePrefix));
        Call(bridgeType,"RequireNativeWorldLoadHook");Check(true,"Actual registered native load prefix satisfies the exact-method guard");
        patches.UnpatchAll(patches.Id);Set(bridgeType,"nativeWorldLoadPrefix",null);
        cases.Add(new JObject{["case"]="native client saved-world replacement entry",["checks"]=6});
    }
}
