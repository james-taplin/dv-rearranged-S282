using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using DV;
using DV.CabControls;
using DV.CabControls.NonVR;
using DV.CabControls.Spec;
using DV.Simulation.Brake;
using LocoSim.DVExtensions.PortForward;
using DV.ThingTypes;
using DV.ServicePenalty;
using DV.Simulation.Cars;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using DV.Wheels;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using LocoSim.Implementations.Wheels;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Runs the production conversion's own geometry methods, in TrySwitchStage2's order, on the
// exact native S282 hierarchy and meshes, then exports what is drawn. Simulation, audio and
// controls are inert stand-ins: this shows geometry, not running behaviour or acceptance.
public static class ArrangementFitProbe
{
    public static IEnumerator Run(string output) => BodyRecipeProbe.RunArrangement(output);
}
// The shared native fixture file names the probe type whose folder holds the configuration.
public static class StirlingNativeProbe { }

public static partial class BodyRecipeProbe
{
    static void TankFit(TrainCar car,object runner,string donorPath,int engine)
    {
        var donor=new GameObject("S060 donor").transform;
        donor.gameObject.SetActive(false);
        using(var r=new BinaryReader(File.OpenRead(donorPath)))
        while(r.BaseStream.Position<r.BaseStream.Length)
        {
            var path=r.ReadString();var parent=donor;
            foreach(string name in path.Split('/'))parent=parent.Find(name)??Child(parent,name);
            int mat=r.ReadInt32(),count=r.ReadInt32(),indices=r.ReadInt32();
            var matrix=Matrix4x4.identity;
            for(int row=0;row<3;row++)for(int col=0;col<4;col++)matrix[row,col]=r.ReadSingle();
            parent.localPosition=matrix.GetColumn(3);parent.localRotation=matrix.rotation;parent.localScale=matrix.lossyScale;
            var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var t=new int[indices];
            Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int j=0;j<count;j++){v[j]=V();n[j]=V();uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());}
            for(int j=0;j<indices;j++)t[j]=r.ReadInt32();
            var mesh=new Mesh{name=parent.name,vertices=v,normals=n,uv=uv,triangles=t};
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterial=FitMaterial(mat.ToString());
        }
        foreach(string name in new[]{"WaterRefillTargetL","WaterRefillTargetR","CoalRefillTarget","coal pile trigger"})
        {
            var obj=Child(donor,name).gameObject;
            obj.AddComponent<BoxCollider>().isTrigger=true;
            if(name=="coal pile trigger")obj.AddComponent<ShovelCoalPile>();
            else obj.AddComponent<LocoResourceReceiver>();
        }
        Do(runner,"FitTankBody",donor,donor,engine);
        WindowsOpen(car);
        Check(Math.Abs(car.RearCouplerAnchor.localPosition.z+3.82f)<.001f,"264T rear anchor");
        Check(car.GetComponentsInChildren<LocoResourceReceiver>(true).Length>=3,"264T refill targets");
        var sim=car.SimController;
        var ports=new Dictionary<string,Port>();
        var consumers=new List<BroadcastPortValueConsumer>();
        foreach(var id in new[]{"tenderWater.AMOUNT","tenderWater.NORMALIZED","tenderWater.CAPACITY","tenderCoal.NORMALIZED","tenderCoal.CAPACITY","tenderWater.CONSUME_EXT_IN"})
        {
            var pair=id.Split('.');
            var def=new PortDefinition(PortType.EXTERNAL_IN,id.StartsWith("tenderCoal")?PortValueType.COAL:PortValueType.WATER,pair[1]);
            ports.Add(id,new Port(pair[0],def));
            if(!id.EndsWith("CONSUME_EXT_IN"))
            {
                var c=car.gameObject.AddComponent<BroadcastPortValueConsumer>();
                c.consumerPortId=id;consumers.Add(c);
            }
        }
        Set(sim.simFlow,"fullPortIdToPort",new System.Collections.ObjectModel.ReadOnlyDictionary<string,Port>(ports));
        sim.broadcastPortController=car.gameObject.AddComponent<BroadcastPortController>();
        sim.broadcastPortController.consumers=consumers.ToArray();
        foreach(var c in consumers)c.Init(car,sim.simFlow);
        sim.resourceContainerController=new ResourceContainerController(sim.simFlow,new ResourceMassPortReader[0]);
        var stores=car.GetComponent(T("TankSupplies"));
        void Invoke(string name,object arg)=>T("TankSupplies").GetMethod(name,F).Invoke(stores,new[]{arg});
        Invoke("Load",new JObject{["water"]=8500f,["coal"]=3100f});
        Invoke("Activate",null);
        var bins=sim.resourceContainerController.resourceContainers;
        Check(bins.Count==2&&sim.coalPile!=null,"two native containers and a shovel controller");
        var water=bins.Single(c=>c.resourceType==LocoSim.Resources.ResourceContainerType.WATER);
        var coal=bins.Single(c=>c.resourceType==LocoSim.Resources.ResourceContainerType.COAL);
        ports["tenderWater.CONSUME_EXT_IN"].Value=5;
        ports["tenderWater.CONSUME_EXT_IN"].Value=5;
        Check(ports["tenderWater.AMOUNT"].Value==8490,"consecutive boiler withdrawals");
        coal.consumeExtIn.ExternalValueUpdate(10);
        Check(Math.Abs(ports["tenderCoal.NORMALIZED"].Value-3090f/5000f)<.0001f,"coal meter");
        coal.refillExtIn.ExternalValueUpdate(2500);
        water.refillExtIn.ExternalValueUpdate(9000);
        var saved=new JObject();Invoke("Save",saved);
        Invoke("Load",saved["tankSupplies"]);
        Check(bins.Count==0&&sim.coalPile==null,"clean tank removal");
        Invoke("Activate",null);
        Check(ports["tenderWater.AMOUNT"].Value==WaterRoom(car) && ports["tenderCoal.NORMALIZED"].Value==1,"onboard save and refill");
        // Changing to the other tank engine: its own capacity, the water aboard kept as far as it fits, and no bill for the rest.
        {
            var fitted=car.GetComponent(T("BodyLengthRestoration"));var now=Get(fitted,"applied");var fees=Get(stores,"fees");
            float Used(){var w=(ResourceContainer)Get(stores,"water");return (float)T("TankFees").GetMethod("Start",F).Invoke(fees,new object[]{w})-w.amountReadOut.Value;}
            float room=WaterRoom(car),used=Used();
            Set(fitted,"applied",Call("BodyLengthRecipe","Native",engine==60?59:60));float other=WaterRoom(car);
            Invoke("Activate",null);
            Check(other!=room&&bins.Count==2&&ports["tenderWater.CAPACITY"].Value==other&&ports["tenderWater.AMOUNT"].Value==Math.Min(room,other),"changing tank engine takes the other's capacity: "+ports["tenderWater.CAPACITY"].Value);
            Check(Used()==used,"and bills nothing");
            ports["tenderWater.CONSUME_EXT_IN"].Value=5;Check(ports["tenderWater.AMOUNT"].Value==Math.Min(room,other)-5,"and still feeds the boiler");
            Set(fitted,"applied",now);Invoke("Activate",null);
            Check(ports["tenderWater.CAPACITY"].Value==room&&bins.Count==2,"and back");
            bins.Single(c=>c.resourceType==LocoSim.Resources.ResourceContainerType.WATER).refillExtIn.ExternalValueUpdate(6000);
        }
        // A failed conversion returns to the 2-8-2: links and stores let go, amounts kept for a rollback.
        T("TankSupplies").GetMethod("Suspend",F).Invoke(stores,null);
        Check(bins.Count==0&&sim.coalPile==null&&ports["tenderWater.AMOUNT"].Value==0,"stock 2-8-2 no longer draws on the tanks");
        ports["tenderWater.CONSUME_EXT_IN"].Value=5;ports["tenderWater.CONSUME_EXT_IN"].Value=0;
        Invoke("Activate",null);
        Check(ports["tenderWater.AMOUNT"].Value==WaterRoom(car)&&sim.coalPile!=null,"rollback rebinds the same supplies");
        T("TankBody").GetMethod("LateUpdate",F).Invoke(car.GetComponentInChildren(T("TankBody"),true),null);
        Check(car.GetComponentInChildren<ShovelCoalPile>()!=null,"shovel trigger active");
        TankPaint(car);
        TankContacts(car,engine);
        TankTender(car,sim,ports,stores);
        TankBrake(car,donor);
    }
    // James, 29 Dec 2026: the review fixes and the S060 handbrake.
    static void TankPaint(TrainCar car)
    {
        var kit=(Component)car.GetComponentInChildren(T("TankBody"),true);
        var source=car.transform.Find("LocoS282A_Body/Static_LOD0").GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="s282a_body").GetComponent<Renderer>();
        var old=source.sharedMaterial;
        var parts=kit.GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterial==old).ToArray();
        var others=kit.GetComponentsInChildren<Renderer>(true).Except(parts).ToDictionary(r=>r,r=>r.sharedMaterial);
        Check(parts.Length>=4,"tank platework, bunker and lids wear the locomotive's paint");
        void Frame()=>T("TankBody").GetMethod("LateUpdate",F).Invoke(kit,null);
        var theme=new Material(old){name="repainted after conversion"};
        source.sharedMaterial=theme;Frame();
        Check(parts.All(r=>ReferenceEquals(r.sharedMaterial,theme)),"a repaint reaches the tanks and bunker");
        Check(others.All(o=>ReferenceEquals(o.Key.sharedMaterial,o.Value)),"coal and S060 fittings keep their own materials");
        source.sharedMaterial=old;Frame();
        Check(parts.All(r=>ReferenceEquals(r.sharedMaterial,old)),"the original paint returns");
        // The outer roof ends in one straight edge: nothing at the eaves stays behind when it is lengthened.
        foreach(var f in kit.transform.root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&(f.name=="s282a_cab"||f.name=="s282a_cab_LOD1")))
        {
            var edge=f.sharedMesh.vertices.Select(v=>kit.transform.root.InverseTransformPoint(f.transform.TransformPoint(v))).Where(v=>v.y>3.30f&&v.z<-1.25f).ToArray();
            Check(edge.Length>0&&edge.Any(v=>Mathf.Abs(v.x)>1.57f&&v.y<3.33f)&&edge.Max(v=>v.z)-edge.Min(v=>v.z)<.005f,"the cab roof's rear edge is straight down to the eaves: "+f.name+" "+edge.Length+" "+(edge.Length>0?edge.Min(v=>v.z)+" "+edge.Max(v=>v.z):""));
        }
        // The truck's frame lost its crossbeam: whatever that opened has a back as well as a front.
        int Open(Mesh m)
        {
            var at=m.vertices.Select(v=>Vector3Int.RoundToInt(v*10000f)).ToArray();var t=m.triangles;var edges=new HashSet<(Vector3Int,Vector3Int)>();
            for(int i=0;i<t.Length;i+=3)for(int k=0;k<3;k++)edges.Add((at[t[i+k]],at[t[i+(k+1)%3]]));
            // Only the side frames' own edges: native |x| past the cut.
            return edges.Count(e=>e.Item1!=e.Item2&&Mathf.Min(Mathf.Abs(e.Item1.x),Mathf.Abs(e.Item2.x))>9110&&!edges.Contains((e.Item2,e.Item1)));
        }
        foreach(var f in kit.transform.root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="[Rearranged Easy Rider bogie frame]"))
            Check(Open(f.sharedMesh)<=Open(truckMesh),"the trimmed truck frame has no more open edges than the native one: "+Open(f.sharedMesh)+" of "+Open(truckMesh));
        // The flat sheets take the tender's paint when the skin has it, on its own part of the texture.
        var names=new[]{"264T side tanks","264T rear panniers","264T bunker","264T upper rear lamp"};
        var sheets=names.Select(k=>kit.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name==k)).ToArray();
        bool Within(MeshFilter f,Rect q)=>f.sharedMesh.uv.All(u=>u.x>q.xMin-1e-4f&&u.x<q.xMax+1e-4f&&u.y>q.yMin-1e-4f&&u.y<q.yMax+1e-4f);
        Rect strip=Rect.MinMaxRect(.207f,.37f,.241f,.59f),roof=Rect.MinMaxRect(.625f,.40f,.71f,.47f);
        Check(sheets.All(f=>Within(f,roof)),"without tender paint the sheets wear the plain middle of the cab roof");
        var stub=new Harmony("fit.tenderpaint");var panel=T("TenderPaint").GetMethod("Panel",F);
        stub.Patch(panel,prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("GivePanel",F)));
        tenderStub=new Material(old){name="tender paint"};source.sharedMaterial=theme;Frame();
        Check(sheets.All(f=>ReferenceEquals(f.GetComponent<Renderer>().sharedMaterial,tenderStub)&&Within(f,strip)),"tanks, panniers and bunker take the tender's paint");
        Check(parts.Where(r=>sheets.All(f=>f.gameObject!=r.gameObject)).All(r=>ReferenceEquals(r.sharedMaterial,theme)),"doors, frames and lids stay in the engine's paint");
        tenderStub=null;source.sharedMaterial=old;Frame();
        Check(sheets.All(f=>ReferenceEquals(f.GetComponent<Renderer>().sharedMaterial,old)&&Within(f,roof)),"and go back to the engine's paint when there is none");
        stub.Unpatch(panel,HarmonyPatchType.Prefix,"fit.tenderpaint");
        // Painted numbers on the cab side start above v .567; the door stays below them.
        foreach(var f in kit.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("264T cab door")))
            Check(f.sharedMesh.uv.Where(u=>u.x>.75f&&u.x<.92f&&u.y<.6f).All(u=>u.y>.5505f&&u.y<.5665f),f.name+" keeps clear of the painted number");
    }
    static Material tenderStub;
    static bool GivePanel(ref Material __result,ref bool owned){__result=tenderStub;owned=false;return false;}
    static void TankContacts(TrainCar car,int id)
    {
        var root=car.interior.Find("[Rearranged 264T walkable]");
        Check(root!=null&&root.gameObject.layer==car.interior.Find("[walkable]").gameObject.layer,"tank contacts are on the walking layer");
        Check(root.GetComponent<CharacterReparentTarget>()?.target==car.interior,"tank contacts carry a player with the locomotive");
        Check(car.interior.Find("[walkable]").GetComponentsInChildren<Collider>(true).All(c=>!c.transform.IsChildOf(root)),"native walking contacts are left alone");
        Physics.SyncTransforms();
        var boxes=root.GetComponents<BoxCollider>();
        // Distance from a car-space point to the nearest tank contact.
        float Gap(float x,float y,float z)
        {var p=car.interior.TransformPoint(new Vector3(x,y,z));return boxes.Min(b=>(b.ClosestPoint(p)-p).magnitude);}
        float Player(float x,float z)=>new[]{1.7f,2.1f,2.5f,2.9f}.Min(y=>Gap(x,y,z));
        Check(Gap(0f,1.5f,-1.7f)==0f&&Gap(0f,2.9f,-1.7f)==0f&&Gap(1f,2f,-1.7f)==0f&&Gap(-1f,2f,-1.7f)==0f,"the cab back is solid");
        Check(Gap(0f,2f,-3f)==0f&&Gap(1.3f,2f,-3f)==0f&&Gap(1f,3f,-3f)==0f,"the bunker is solid");
        Check(new[]{-1.45f,1.45f}.All(x=>Gap(x,1.5f,-3f)==0f),"rear panniers are solid");
        // James's red outline: the outer face, the sloping top, the deep rear well and the drop between the drivers.
        var tanks=root.Find("Side tanks").GetComponent<MeshCollider>();
        float Ray(Vector3 from,Vector3 along)
        {var r=new Ray(car.interior.TransformPoint(from),car.interior.TransformDirection(along));return tanks.Raycast(r,out var hit,9f)?hit.distance:-1f;}
        foreach(float s in new[]{-1f,1f})
        {
            foreach(var p in id==60?new[]{(1.53f,.6f),(1.53f,1.7f),(1.53f,3.5f),(1.53f,5.3f),(1.53f,6.5f),(2f,3f),(2.5f,6.8f),(1.89f,6.87f)}
                :new[]{(1.3f,1f),(2f,1f),(2f,3f),(1.5f,4.2f),(2.5f,6.8f),(1.85f,5.1f),(1.9f,6.6f),(1.87f,6.87f)})
                Check(Math.Abs(Ray(new Vector3(s*5f,p.Item1,p.Item2),Vector3.left*s)-(5f-1.49f))<.002f,"tank side is solid at "+p);
            // The 2-8-2T: his second red line, flat with the front corner cut off.
            foreach(var p in id==60?new[]{(1.5f,.6f),(1.5f,1.7f),(1.5f,3.5f),(1.5f,5.3f),(1.6f,6.7f),(1.8f,6.87f)}:new[]{(1.5f,3f),(1.5f,5.5f),(1.75f,5.1f),(1.84f,6.6f)})
                Check(Ray(new Vector3(s*5f,p.Item1,p.Item2),Vector3.left*s)<0f,"running gear stays open at "+p);
            Check(Math.Abs(Ray(new Vector3(s*1.3f,5f,.775f),Vector3.down)-(5f-2.81f))<.002f&&Math.Abs(Ray(new Vector3(s*1.3f,5f,6.88f),Vector3.down)-(5f-2.68f))<.002f,"tank top follows the slope");
        }
        // No running board is left beside the tanks, drawn or walkable; the length ahead of them stays.
        foreach(int lod in new[]{0,1})
            Check(car.transform.Find("LocoS282A_Body/Static_LOD"+lod).GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="s282a_running_boards").All(r=>!r.enabled),"full running boards are gone, LOD"+lod);
        var front=car.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="264T front footplate");
        var ends=front.sharedMesh.triangles.Select(i=>car.transform.InverseTransformPoint(front.transform.TransformPoint(front.sharedMesh.vertices[i])).z).ToArray();
        Check(ends.Min()>6.88f&&ends.Max()>10.3f,"front footplate starts at the tanks");
        foreach(string group in new[]{"[walkable]","[items]"})
        {
            var c=BodyContact(car,group);
            if(c==null)continue;
            // DV only wakes these groups near the player.
            var asleep=new List<GameObject>();
            for(var t=c.transform;t!=null&&!c.gameObject.activeInHierarchy;t=t.parent)if(!t.gameObject.activeSelf){t.gameObject.SetActive(true);asleep.Add(t.gameObject);}
            Physics.SyncTransforms();
            float Down(float z){var r=new Ray(car.interior.TransformPoint(new Vector3(1.1f,2.24f,z)),Vector3.down);return c.Raycast(r,out var hit,.12f)?hit.distance:-1f;}
            var found=new[]{1f,3f,5f,6.8f,7f,9f,10.2f}.Select(Down).ToArray();
            string state=" active "+c.gameObject.activeInHierarchy+" "+c.bounds;
            foreach(var o in asleep)o.SetActive(false);
            Check(found.Take(4).All(d=>d<0f)&&found.Skip(4).All(d=>d>=0f),group+" running board contact ends at the tanks: "+string.Join(", ",found)+state);
        }
        Check(Gap(0f,2.05f,-1.7f)>.2f&&Gap(.4f,2.05f,-1.6f)>.08f,"the coal opening stays open");
        // Player radius about .3 m: driver and fireman positions, and both doorways above the cab ladders.
        Check(Player(0f,-1.1f)>.3f&&Player(.9f,-.9f)>.3f&&Player(-.9f,-.9f)>.3f,"standing room in the cab");
        Check(Player(1.45f,-1.15f)>.3f&&Player(-1.45f,-1.15f)>.3f,"both cab doorways stay open");
    }
    static MeshCollider BodyContact(TrainCar car,string group)=>
        ((Transform)Call("BodyLengthLayout","Resolve",car.transform,"[colliders]/"+group+"/MeshCollider"))?.GetComponent<MeshCollider>();
    static void TankTender(TrainCar car,SimController sim,Dictionary<string,Port> ports,object stores)
    {
        const string water="tenderWater.AMOUNT",level="tenderWater.NORMALIZED",draw="tenderWater.CONSUME_EXT_IN";
        var tags=new Dictionary<string,string>{[water]="TENDER_WATER_AMOUNT",[level]="TENDER_WATER_NORMALIZED",["tenderWater.CAPACITY"]="TENDER_WATER_CAPACITY",
            ["tenderCoal.NORMALIZED"]="TENDER_COAL_NORMALIZED",["tenderCoal.CAPACITY"]="TENDER_COAL_CAPACITY"};
        foreach(var c in sim.broadcastPortController.consumers){c.connectionTag=tags[c.consumerPortId];c.connection=PortForwardConnectionType.COUPLED_REAR;}
        // A native tender: its own containers, five gauges out and one demand in.
        var go=new GameObject("S282B stand-in");go.SetActive(false);
        var tender=go.AddComponent<TrainCar>();var tenderSim=go.AddComponent<SimController>();
        tender.logicCar=Blank<DV.Logic.Job.Car>();typeof(DV.Logic.Job.Car).GetField("carGuid",F).SetValue(tender.logicCar,"tender");
        var front=new GameObject("front").AddComponent<Coupler>();front.transform.SetParent(go.transform);front.train=tender;front.isFrontCoupler=true;
        ResourceContainer Bin(LocoSim.Resources.ResourceContainerType type,PortValueType value,float capacity,float amount)
        {
            PortDefinition D(PortType kind,PortValueType v,string key)=>new PortDefinition(kind,v,key);
            return new ResourceContainer(type.ToString(),type,amount,capacity,D(PortType.EXTERNAL_IN,value,"REFILL_EXT_IN"),D(PortType.EXTERNAL_IN,value,"CONSUME_EXT_IN"),
                D(PortType.READONLY_OUT,value,"AMOUNT"),D(PortType.READONLY_OUT,value,"NORMALIZED"),D(PortType.READONLY_OUT,value,"CAPACITY"));
        }
        var tenderWater=Bin(LocoSim.Resources.ResourceContainerType.WATER,PortValueType.WATER,30000,25000);
        var tenderCoal=Bin(LocoSim.Resources.ResourceContainerType.COAL,PortValueType.COAL,10000,9000);
        var tenderPorts=new Dictionary<string,Port>{["water.AMOUNT"]=tenderWater.amountReadOut,["water.NORMALIZED"]=tenderWater.normalizedReadOutPort,["water.CAPACITY"]=tenderWater.capacityReadOutPort,
            ["coal.NORMALIZED"]=tenderCoal.normalizedReadOutPort,["coal.CAPACITY"]=tenderCoal.capacityReadOutPort,["water.CONSUME_EXT_IN"]=tenderWater.consumeExtIn};
        var own=tenderPorts.Values.ToDictionary(p=>p,p=>Get(p,"ValueUpdatedInternally")); // the containers' handlers, before anything couples
        tenderSim.broadcastPortController=go.AddComponent<BroadcastPortController>();
        BroadcastPortValueProvider Provider(TrainCar owner,Port port,string tag,PortForwardConnectionType side)
        {
            var p=owner.gameObject.AddComponent<BroadcastPortValueProvider>();
            p.connectionTag=tag;p.connection=side;Set(p,"providerPort",port);Set(p,"car",owner);return p;
        }
        tenderSim.broadcastPortController.providers=tags.Select(t=>Provider(tender,tenderPorts[t.Key.Substring(6,1).ToLower()+t.Key.Substring(7)],t.Value,PortForwardConnectionType.COUPLED_FRONT)).ToArray();
        var demand=go.AddComponent<BroadcastPortValueConsumer>();
        demand.consumerPortId="water.CONSUME_EXT_IN";demand.connectionTag="TENDER_WATER_CONSUME";demand.connection=PortForwardConnectionType.COUPLED_FRONT;
        Set(demand,"consumerPort",tenderWater.consumeExtIn);Set(demand,"Car",tender);
        tenderSim.broadcastPortController.consumers=new[]{demand};
        sim.broadcastPortController.providers=new[]{Provider(car,ports[draw],"TENDER_WATER_CONSUME",PortForwardConnectionType.COUPLED_REAR)};
        var rear=car.rearCoupler;
        void Raise(string handler,Func<Coupler,Coupler,EventArgs> args)
        {
            foreach(var pair in new[]{new{own=rear,other=front},new{own=front,other=rear}})
                foreach(var p in pair.own.train.SimController.broadcastPortController.providers)
                    typeof(BroadcastPortValueProvider).GetMethod(handler,F).Invoke(p,new object[]{car,args(pair.own,pair.other)});
        }
        void Couple(){rear.coupledTo=front;front.coupledTo=rear;Raise("OnCoupled",(a,b)=>new CoupleEventArgs(a,b,false));}
        void Uncouple(){rear.coupledTo=front.coupledTo=null;Raise("OnUncoupled",(a,b)=>new UncoupleEventArgs(a,b,false,false));}
        void Invoke(string name,params object[] args)=>T("TankSupplies").GetMethod(name,F).Invoke(stores,args);
        var harmony=new Harmony("s282.tank.fixture");

        // A save resumed with the tender coupled: DV couples first, the tanks are filled in afterwards.
        void Resume(){Invoke("ResetCar");Couple();Invoke("Load",new JObject{["water"]=9000f,["coal"]=3000f,["waterStart"]=12000f,["coalStart"]=5000f});Invoke("Activate",new object[]{null});}
        Resume();Uncouple();
        Check(ports[water].Value==0f,"control: without the guard, uncoupling the tender empties the boiler's supply reading");
        bool threw=false;try{tenderWater.refillExtIn.ExternalValueUpdate(1f);}catch(NullReferenceException){threw=true;}
        Check(threw,"control: and leaves the tender's water raising errors");
        foreach(var p in own)Set(p.Key,"ValueUpdatedInternally",p.Value);
        tenderWater.refillExtIn.Value=0f;tenderWater.consumeExtIn.Value=0f;tenderWater.amountReadOut.Value=25000f;
        harmony.CreateClassProcessor(T("TankLinks").GetNestedType("Supplies",F)).Patch();
        Resume();
        Check(ports[water].Value==9000f&&Math.Abs(ports["tenderCoal.NORMALIZED"].Value-3000f/5000f)<.0001f,"resumed with the tender coupled, the gauges read the tanks");
        ports[draw].Value=50f;
        Check(ports[water].Value==8950f&&tenderWater.amountReadOut.Value==25000f,"the boiler draws once, from the tanks only: "+ports[water].Value+" "+tenderWater.amountReadOut.Value);
        Uncouple();
        Check(ports[water].Value==8950f&&ports[level].Value>0f,"uncoupling the tender keeps the supply");
        ports[draw].Value=50f;
        Check(ports[water].Value==8900f,"the boiler still draws after uncoupling");
        Couple();ports[draw].Value=50f;Uncouple();
        Check(ports[water].Value==8850f&&tenderWater.amountReadOut.Value==25000f,"coupling to a tender later changes nothing");

        // Fees: the native trackers, holding only what each vehicle has when DV creates it.
        SimulatedCarDebtTracker Tracker(SimController owner,params ResourceContainer[] bins)
        {
            var t=Blank<SimulatedCarDebtTracker>();
            Set(t,"resourceToResourceContainers",bins.ToDictionary(b=>b.resourceType==LocoSim.Resources.ResourceContainerType.WATER?ResourceType.Water:ResourceType.Coal,b=>new List<ResourceContainer>{b}));
            Set(t,"debtData",new CarDebtData("x",default(TrainCarType),bins.Select(b=>new DebtComponent(b.capacity,b.resourceType==LocoSim.Resources.ResourceContainerType.WATER?ResourceType.Water:ResourceType.Coal)).ToArray()));
            Set(owner,"debt",t);return t;
        }
        float Owed(SimulatedCarDebtTracker t,ResourceType type){t.UpdateDebtValues();return t.GetTrackedDebts().Where(d=>d.Type==type).Sum(d=>Math.Max(0f,d.StartToEndDiff));}
        var tenderBill=Tracker(tenderSim,tenderWater,tenderCoal);
        var engineBill=Tracker(sim);
        Invoke("Load",new object[]{null});
        T("TankSupplies").GetMethod("Create",F).Invoke(stores,new object[]{0f,0f,null,null});
        Check(Owed(tenderBill,ResourceType.Water)==5000f&&Owed(engineBill,ResourceType.Water)==0f,"before the transfer only the tender's own use is owed");
        // The transfer itself, as Activate makes it.
        var fees=Get(stores,"fees");
        foreach(var pair in new[]{new{to=(ResourceContainer)Get(stores,"water"),from=tenderWater,m=WaterRoom(car)},new{to=(ResourceContainer)Get(stores,"coal"),from=tenderCoal,m=5000f}})
        {pair.from.consumeExtIn.ExternalValueUpdate(pair.m);pair.to.refillExtIn.ExternalValueUpdate(pair.m);T("TankFees").GetMethod("Moved",F).Invoke(fees,new object[]{tender,pair.to,pair.m});}
        Check(Owed(tenderBill,ResourceType.Water)==5000f&&Owed(tenderBill,ResourceType.Coal)==1000f&&Owed(engineBill,ResourceType.Water)==0f&&Owed(engineBill,ResourceType.Coal)==0f,"moving supplies aboard bills nobody: "+Owed(tenderBill,ResourceType.Water)+" "+Owed(tenderBill,ResourceType.Coal)+" "+Owed(engineBill,ResourceType.Water)+" "+Owed(engineBill,ResourceType.Coal)+" tender "+tenderWater.amountReadOut.Value+" "+tenderCoal.amountReadOut.Value+" bills "+string.Join(",",tenderBill.GetTrackedDebts().Concat(engineBill.GetTrackedDebts()).Select(d=>d.Type+":"+d.StartValue+">"+d.EndValue)));
        Invoke("Activate",new object[]{null});ports[draw].Value=700f;((ResourceContainer)Get(stores,"coal")).consumeExtIn.ExternalValueUpdate(40f);
        Check(Owed(engineBill,ResourceType.Water)==700f&&Owed(engineBill,ResourceType.Coal)==40f&&Owed(tenderBill,ResourceType.Water)==5000f,"what the engine burns is on its own fees");
        // Save both, and rebuild DV's trackers as a load does.
        var saved=new JObject();Invoke("Save",saved);var tenderSaved=new JObject();T("TankFees").GetMethod("SaveTender",F).Invoke(null,new object[]{tender,tenderSaved});
        tenderBill=Tracker(tenderSim,tenderWater,tenderCoal);engineBill=Tracker(sim);
        Check(Owed(tenderBill,ResourceType.Water)==5000f+WaterRoom(car),"control: DV's own reload would bill the tender for the transfer");
        T("TankFees").GetMethod("LoadTender",F).Invoke(null,new object[]{tender,tenderSaved});
        Invoke("Load",saved["tankSupplies"]);Invoke("Activate",new object[]{null});
        Check(Owed(tenderBill,ResourceType.Water)==5000f&&Owed(engineBill,ResourceType.Water)==700f&&Owed(engineBill,ResourceType.Coal)==40f,"both bills survive a save and reload");
        Invoke("Suspend");
        Check(Owed(engineBill,ResourceType.Water)==700f,"changing back does not write off the engine's fees");
        Invoke("Activate",new object[]{null});
        Check(engineBill.GetTrackedDebts().Length==2,"each resource is billed once");
        var plain=new JObject();var other=new GameObject("other");other.SetActive(false);T("TankFees").GetMethod("SaveTender",F).Invoke(null,new object[]{other.AddComponent<TrainCar>(),plain});
        Check(!plain.HasValues,"other vehicles' saves are untouched");
        // A conversion that falls back to the 2-8-2 with its tender coupled gets the native links back.
        Couple();
        Check(ports[water].Value==WaterRoom(car)-700f,"coupled as a tank engine, still on its own tanks");
        var body=car.GetComponent(T("BodyLengthRestoration"));var applied=Get(body,"applied");
        Set(body,"applied",null);Invoke("Suspend");
        Check(ports[water].Value==tenderWater.amountReadOut.Value,"a 2-8-2 left on its tender draws from it again");
        float before=tenderWater.amountReadOut.Value;ports[draw].Value=0f;ports[draw].Value=60f;
        Check(tenderWater.amountReadOut.Value==before-60f,"and its demand reaches the tender");
        Uncouple();ports[draw].Value=0f;Set(body,"applied",applied);Invoke("Activate",new object[]{null});
        rear.coupledTo=null;
    }
    static float WaterRoom(TrainCar car)=>(int)Get(car.GetComponent(T("BodyLengthRestoration")),"Arrangement")==60?15300f:14000f;
    // No cab sheet may cross either square window, from its sill to its head.
    static void WindowsOpen(TrainCar car)
    {
        int sheets=0,crossed=0;var where=new List<string>();
        foreach(var f in car.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.sharedMesh&&x.name.StartsWith("s282a_cab")&&x.GetComponent<MeshRenderer>()?.enabled==true))
        {
            sheets++;var m=f.sharedMesh;var M=car.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;var v=m.vertices.Select(M.MultiplyPoint3x4).ToArray();var t=m.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];if(Mathf.Min(a.z,b.z,c.z)<.35f||Mathf.Max(a.z,b.z,c.z)>.65f)continue;
                foreach(float x in new[]{-1.24f,-1.075f,-.92f,.92f,1.075f,1.24f})foreach(float y in new[]{2.90f,3.10f,3.32f})
                {
                    float S(Vector3 p,Vector3 q)=>(q.x-p.x)*(y-p.y)-(q.y-p.y)*(x-p.x);float u=S(a,b),w=S(b,c),k=S(c,a);
                    if(u>0&&w>0&&k>0||u<0&&w<0&&k<0){crossed++;where.Add(f.name+" "+x+","+y);}
                }
            }
        }
        Check(sheets>0&&crossed==0,"the square cab windows are open: "+sheets+" sheets, crossed at "+string.Join("; ",where));
    }
    static void TankBrake(TrainCar car,Transform donor)
    {
        Type brake=T("TankHandbrake");car.carLivery.id="LocoS282A";
        var type=ScriptableObject.CreateInstance<TrainCarType_v2>();type.brakes=new TrainCarType_v2.BrakesSetup();type.brakes.hasHandbrake=false;car.carLivery.parentType=type;
        car.brakeSystem=car.brakeSystem??car.gameObject.AddComponent<BrakeSystem>();car.brakeSystem.hasHandbrake=false;
        brake.GetMethod("Register",F).Invoke(null,new object[]{new Harmony("s282.tank.handbrake.fixture")});
        var panel=new S282VirtualHandbrake(car);float shown=-1f;panel.ControlUpdated+=v=>shown=v;
        panel.Set(1f);
        Check(panel.Value==0f&&car.brakeSystem.handbrakePosition==0f,"the 2-8-2 keeps no handbrake of its own");
        brake.GetMethod("Prepare",F).Invoke(null,new object[]{car,new JObject{["arrangement"]=58}});
        Check(!car.brakeSystem.hasHandbrake,"other saved arrangements get none");
        brake.GetMethod("Prepare",F).Invoke(null,new object[]{car,new JObject{["arrangement"]=59}});
        Check(!car.brakeSystem.hasHandbrake,"stock fallback gets no tank handbrake");
        car.carLivery.id="RearrangedS282_TankEngine";
        brake.GetMethod("Prepare",F).Invoke(null,new object[]{car,new JObject{["arrangement"]=59}});
        car.brakeSystem.SetHandbrakePosition(.6f);
        Check(car.brakeSystem.handbrakePosition==.6f&&panel.Value==.6f,"a saved position is restored and shown");
        void Set59(bool on)=>brake.GetMethod("Set",F).Invoke(null,new object[]{car,on});
        Set59(true);
        panel.Set(1f);
        Check(car.brakeSystem.handbrakePosition==1f&&shown==1f,"the driving panel works the locomotive's own brake");
        Set59(false);
        Check(!car.brakeSystem.hasHandbrake&&car.brakeSystem.handbrakePosition==0f&&panel.Value==0f,"changing back releases and removes it");
        Set59(true);
    }

    // The native Lever settings read from the S060's own prefabs (29 Dec 2026).
    static Lever NativeLever(Transform t,float mass,float drag,int notches,Vector3 axis,float min,float max,float damper,float scrollSpring,GameObject collider)
    {
        var l=t.gameObject.AddComponent<Lever>();
        l.colliderGameObjects=new[]{collider};l.rigidbodyMass=mass;l.rigidbodyDrag=drag;l.scrollWheelHoverScroll=1f;l.scrollWheelSpring=scrollSpring;
        l.useSteppedJoint=true;l.steppedValueUpdate=true;l.notches=notches;l.jointAxis=axis;l.useSpring=true;l.jointSpring=100f;l.jointDamper=damper;
        l.useLimits=true;l.jointLimitMin=min;l.jointLimitMax=max;return l;
    }
    static Transform NativeBox(Transform parent,string name,int layer,Vector3 at,Quaternion turn,Vector3 size)
    {var t=Child(parent,name);t.gameObject.layer=layer;t.localPosition=at;t.localRotation=turn;t.gameObject.AddComponent<BoxCollider>().size=size;return t;}
    static void Raise(TrainCar car,string name,GameObject value)
    {
        Set(car,name=="ExternalInteractableLoaded"?"loadedExternalInteractables":"loadedInterior",value);
        ((Delegate)typeof(TrainCar).GetField(name,F).GetValue(car))?.DynamicInvoke(value);
    }
    // DV's own control, hinge, grab and scroll code running on the fitted parts.
    // The native inner firebox arrives with the cab interior. Load it as the game does, through BodyLengthCab,
    // and compare it with the fitted ashpan: no corner may stand outside the drawn plates.
    static void InnerFirebox(TrainCar car,int id,string path)
    {
        var source=JObject.Parse(File.ReadAllText(path));
        var interior=new GameObject("LocoS282A_Interior test");interior.transform.SetParent(car.transform,false);
        var fire=new GameObject("Indicators").transform;fire.SetParent(interior.transform,false);
        var coal=new GameObject("I_FireboxCoal").transform;coal.SetParent(fire,false);
        var chamber=new GameObject("Firebox").AddComponent<MeshFilter>();chamber.transform.SetParent(coal,false);
        var native=new Mesh{name="native inner firebox",vertices=source["vertices"].Select(p=>new Vector3((float)p[0],(float)p[1],(float)p[2])).ToArray(),triangles=source["triangles"].Select(i=>(int)i).ToArray()};
        native.RecalculateNormals();native.RecalculateBounds();chamber.sharedMesh=native;
        var cab=car.GetComponent(T("BodyLengthCab"));Check(cab!=null,"The resized cab is managed");
        float shift=(float)Get(cab,"shift");interior.transform.localPosition=Vector3.forward*shift;
        (typeof(TrainCar).GetField("<loadedInterior>k__BackingField",F)??typeof(TrainCar).GetField("_loadedInterior",F)).SetValue(car,interior);Check(car.loadedInterior==interior,"The test cab interior is loaded");Call(T("BodyLengthCab"),"Scan",(object)cab);
        Check((chamber.sharedMesh!=native)==(id!=58),"Only the raised ashpan refits the inner firebox");
        float floor=chamber.sharedMesh.bounds.min.y;
        // Lowest ashpan plate under the chamber, from the drawn body.
        var body=car.transform.Find("LocoS282A_Body/Static_LOD0").GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="s282a_body");
        var toCar=car.transform.worldToLocalMatrix*body.transform.localToWorldMatrix;var v=body.sharedMesh.vertices;
        float pan=body.sharedMesh.triangles.Distinct().Select(i=>toCar.MultiplyPoint3x4(v[i])).Where(p=>Mathf.Abs(p.x)>.40f&&Mathf.Abs(p.x)<.445f&&p.z>1.1f+shift&&p.z<1.8f+shift).Min(p=>p.y);
        Check(floor>=pan&&floor<pan+.02f,"Inner firebox floor "+floor+" sits just inside the ashpan floor "+pan);
        var after=chamber.sharedMesh.vertices;
        for(int i=0;i<after.Length;i++)Check(native.vertices[i].y<.8f||(after[i]-native.vertices[i]).sqrMagnitude<1e-8f,"The firebox above the ashpan stays native");
        chamber.name="INNER chamber";chamber.gameObject.AddComponent<MeshRenderer>();
        firebox=()=>{Call(T("BodyLengthCab"),"RestorePoses",(object)cab);Check(chamber.sharedMesh==native,"Returning to stock restores the native inner firebox");};
    }
    static Action firebox;
    static IEnumerator TankControls(TrainCar car)
    {
        var donor=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.name=="S060 donor");
        typeof(VRManager).GetField("vrEnabled",F|BindingFlags.Static).SetValue(null,(bool?)false);
        new GameObject("controls").AddComponent<ControlsInstantiator>();
        var frame=car.interior.gameObject.GetComponent<Rigidbody>()??car.interior.gameObject.AddComponent<Rigidbody>();frame.isKinematic=true;
        var flat=Quaternion.Euler(90f,0f,0f);
        foreach(string side in new[]{"L","R"})
        {
            float s=side=="L"?-1f:1f;
            var door=Child(Child(Child(donor,"Interactables"),"Doors"),"Door"+side);door.localPosition=new Vector3(s*1.225f,2.012f,-3.394f);
            var leaf=Child(door,"C_Door"+side);
            foreach(string n in new[]{"model","model/LOD1","s060_ext_door_"+side})
            {
                var part=n.Contains("/")?Child(leaf.Find("model"),"LOD1"):Child(leaf,n);
                part.gameObject.AddComponent<MeshFilter>();part.gameObject.AddComponent<MeshRenderer>();
            }
            var grab=NativeBox(leaf,"collider",13,new Vector3(s*.006f,.002f,.293f),flat,new Vector3(.03f,.58f,.78f));
            Child(leaf,"interaction point").localPosition=new Vector3(.01f,.096f,0f);
            NativeBox(leaf,"WALKABLE",11,new Vector3(s*.006f,.002f,.293f),flat,new Vector3(.03f,.58f,.78f));
            NativeLever(leaf,50f,4f,5,new Vector3(0f,-s,0f),0f,80f,0f,150f,grab.gameObject);
            leaf.gameObject.AddComponent<InteractablePortFeeder>();
        }
        // Derail Valley's own layer rules, from its globalgamemanagers (29 Dec 2026).
        var rules=new uint[]{0xcc8026cc,0xc00000c8,0xcc0039c9,0xffffffff,0xcc0000c8,0xc00000c8,0xffffffff,0xffffffff,0xcc0006cc,0xc0000bc9,0xc0a005c9,0xc00002cc,0xcc8010cc,0xc88020cd,0xc08000c8,0xc00000c8,
            0xc00000c8,0xc00000c8,0xc00000c8,0xc00000c8,0xc00000c8,0xc00004c8,0xc08000c8,0xccc074c9,0xc10000c8,0xc20000c8,0xcc8011dd,0xcc8031dd,0xc00000c8,0xc00000c8,0xffffffff,0xffffffff};
        for(int i=0;i<32;i++)for(int j=i;j<32;j++)Physics.IgnoreLayerCollision(i,j,(rules[i]>>j&1)==0);
        foreach(var t in car.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="[collision]"))foreach(var c in t.GetComponentsInChildren<Transform>(true))c.gameObject.layer=10; // as TrainCarColliders does
        var kit=(Component)car.GetComponentInChildren(T("TankBody"),true);
        var parked=new[]{"L","R"}.ToDictionary(k=>k,k=>kit.transform.Find("264T cab door "+k).GetComponent<MeshRenderer>());
        Check(parked.Values.All(r=>r.enabled),"both doors are drawn while DV has no controls loaded");
        IEnumerator Frames(int count){for(int i=0;i<count;i++){yield return new WaitForFixedUpdate();yield return null;}}
        var external=Child(car.interior,"[external interactables]").gameObject;
        Raise(car,"ExternalInteractableLoaded",external);
        var wait=Frames(12);while(wait.MoveNext())yield return wait.Current;
        Transform Leaf(string k)=>external.transform.Find("[Rearranged 264T door "+k+"]/Door"+k+"(Clone)/C_Door"+k);
        foreach(string k in new[]{"L","R"})
        {
            var leaf=Leaf(k);
            Check(leaf!=null&&leaf.GetComponent<LeverNonVR>()!=null&&leaf.GetComponent<DV.Interaction.GrabHandlerHingeJoint>()!=null,"door "+k+" has DV's own lever and grab handler");
            Check(leaf.GetComponent<HingeJoint>()?.connectedBody==frame,"door "+k+" hangs on the cab");
            Check(leaf.GetComponentsInChildren<Renderer>().Length==1&&leaf.GetComponentInChildren<Renderer>().GetComponent<MeshFilter>().sharedMesh==parked[k].GetComponent<MeshFilter>().sharedMesh,"hovering highlights the whole of door "+k);
            Check(!parked[k].enabled,"door "+k+" is drawn once");
            var hinge=leaf.GetComponent<HingeJoint>();var hits=Physics.OverlapBox(leaf.Find("WALKABLE").position,new Vector3(.02f,.9f,.28f),leaf.rotation).Select(c=>c.name+"/"+c.gameObject.layer+"/"+c.transform.root.name);
            Check(Quaternion.Angle(leaf.rotation,car.interior.rotation)<1.5f,"door "+k+" starts shut: "+Quaternion.Angle(leaf.rotation,car.interior.rotation)+" hinge "+hinge.angle+" axis "+hinge.axis+" target "+hinge.spring.targetPosition+" limits "+hinge.limits.min+" "+hinge.limits.max+" value "+leaf.GetComponent<ControlImplBase>().Value+" gravity "+leaf.GetComponent<Rigidbody>().useGravity+" near "+string.Join(",",hits));
        }
        // Car-space distance from a point to a door's walking box.
        float Block(string k,float x,float z)
        {
            Physics.SyncTransforms();var p=car.interior.TransformPoint(new Vector3(x,2.3f,z));
            return (Leaf(k).Find("WALKABLE").GetComponent<BoxCollider>().ClosestPoint(p)-p).magnitude;
        }
        Check(Block("L",-1.442f,-1.2f)==0f&&Block("R",1.442f,-1.2f)==0f,"shut doors are solid");
        // The native player (radius .15, height 1.48, skin .08) stepping off the ladder onto the cab floor, with
        // the native rear door posts where the shorter boiler puts them. Returns the lanes that are clear.
        var posts=Child(car.interior,"native door posts");
        foreach(float side in new[]{-1f,1f}){var post=NativeBox(posts,"post",11,new Vector3(side*1.462f,2.367f,-.836f),Quaternion.identity,new Vector3(.1f,2.15f,.088f));}
        int Lanes(float side)
        {
            Physics.SyncTransforms();int clear=0;
            for(float z=-1.45f;z<=-.95f;z+=.01f)
            {
                bool free=true;
                for(float x=1.9f;x>=.7f&&free;x-=.05f)
                    free=!Physics.CheckCapsule(car.interior.TransformPoint(new Vector3(side*x,1.37f+.08f+.23f,z)),car.interior.TransformPoint(new Vector3(side*x,1.37f+1.56f-.15f,z)),.23f,1<<11,QueryTriggerInteraction.Ignore);
                if(free)clear++;
            }
            return clear;
        }
        Check(Lanes(-1f)==0&&Lanes(1f)==0,"nobody walks through a shut door");
        foreach(string k in new[]{"L","R"})for(int i=0;i<8;i++){Leaf(k).GetComponent<IScrollable>().Scroll(ScrollAction.ScrollUp);wait=Frames(4);while(wait.MoveNext())yield return wait.Current;}
        wait=Frames(150);while(wait.MoveNext())yield return wait.Current;
        foreach(string k in new[]{"L","R"})
        {
            float s=k=="L"?-1f:1f;var leaf=Leaf(k);
            float turned=Quaternion.Angle(leaf.rotation,car.interior.rotation);
            var tip=car.interior.InverseTransformPoint(leaf.TransformPoint(new Vector3(0f,0f,.577f)));
            Check(turned>83f&&turned<87f,"scrolling swings door "+k+" open: "+turned);
            Check(Mathf.Abs(tip.x)<1f&&tip.x*s>0f,"door "+k+" opens into the cab: "+tip.ToString("F3"));
            Check(leaf.GetComponent<ControlImplBase>().Value>.95f,"door "+k+" reports open");
            Check(Lanes(s)>=3,"the player can walk in through open door "+k+": lanes "+Lanes(s)+" turned "+turned);
            var mesh=leaf.Find("model").GetComponent<MeshFilter>().sharedMesh;
            var world=mesh.vertices.Select(v=>car.interior.InverseTransformPoint(leaf.TransformPoint(v))).ToArray();
            Check(world.Min(v=>v.z)> -1.55f&&world.Min(v=>Mathf.Abs(v.x))>.75f,"open door "+k+" clears the bunker wall, wheel and coal opening: "+world.Min(v=>v.z).ToString("F3")+" "+world.Min(v=>Mathf.Abs(v.x)).ToString("F3"));
        }
        // Repainting, then DV unloading the controls as the player walks away and loading them again.
        var theme=new Material(parked["L"].sharedMaterial);var source=car.transform.Find("LocoS282A_Body/Static_LOD0").GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="s282a_body").GetComponent<Renderer>();
        var old=source.sharedMaterial;source.sharedMaterial=theme;
        wait=Frames(3);while(wait.MoveNext())yield return wait.Current;
        Check(ReferenceEquals(Leaf("L").GetComponentInChildren<Renderer>().sharedMaterial,theme),"the live doors take new paint");
        source.sharedMaterial=old;wait=Frames(3);while(wait.MoveNext())yield return wait.Current;
        Raise(car,"ExternalInteractableLoaded",null);
        Check(external.transform.Cast<Transform>().All(t=>!t.gameObject.activeSelf)&&parked.Values.All(r=>r.enabled&&Quaternion.Angle(r.transform.localRotation,Quaternion.identity)>70f),"from a distance the doors stay drawn as they were left");
        yield return null;
        Raise(car,"ExternalInteractableLoaded",external);
        wait=Frames(200);while(wait.MoveNext())yield return wait.Current;
        Check(new[]{"L","R"}.All(k=>Quaternion.Angle(Leaf(k).rotation,car.interior.rotation)>70f),"and are still open when the player returns");
        Leaf("R").GetComponent<ControlImplBase>().SetValue(0f);
        wait=Frames(200);while(wait.MoveNext())yield return wait.Current;
        Check(Quaternion.Angle(Leaf("R").rotation,car.interior.rotation)<2f&&Block("R",1.442f,-1.2f)<.01f,"a door shuts again");

        // The S060's wheel, from the local export, driving and following this locomotive's brake.
        var brake=T("TankHandbrake");var mount=donor.Find("Back/Handbrake");
        Check(mount!=null,"S060 handbrake input");
        var hub=new Vector3(-.522f,2.535f,-3.41f);mount.localPosition=hub;
        foreach(var leaf in mount.GetComponentsInChildren<MeshFilter>(true))leaf.transform.localPosition-=hub;
        var native=mount.Find("C_handbrake");
        NativeLever(native,200f,1f,24,Vector3.forward,-165f,165f,10f,100f,NativeBox(native,"collider",13,new Vector3(0f,0f,.055f),Quaternion.identity,new Vector3(.4f,.4f,.06f)).gameObject);
        native.gameObject.AddComponent<HandbrakeFeeder>();
        car.brakeSystem.SetHandbrakePosition(0f);
        var cab=Child(car.transform,"[S282 cab stand-in]");
        var feeder=brake.GetMethod("Fit",F).Invoke(null,new object[]{cab.gameObject,car.interior,donor}) as HandbrakeFeeder;
        Check(feeder!=null&&cab.GetComponent<HandbrakeFeedersController>()?.entries.Single()==feeder,"DV's own controller finds the wheel");
        var ring=cab.GetComponentInChildren<MeshFilter>(true);
        var corners=ring.sharedMesh.vertices.Select(v=>car.transform.InverseTransformPoint(ring.transform.TransformPoint(v))).ToArray();
        float back=corners.Min(v=>v.z),face=corners.Max(v=>v.z),low=corners.Min(v=>v.y),high=corners.Max(v=>v.y);
        Check(back> -1.53f&&back< -1.49f&&face< -1.38f&&low>2.52f&&high<3.2f,"the wheel stands on the bunker wall above the coal opening: "+back+" "+face+" "+low+" "+high);
        wait=Frames(20);while(wait.MoveNext())yield return wait.Current;
        for(int i=0;i<30;i++){feeder.GetComponent<IScrollable>().Scroll(ScrollAction.ScrollUp);wait=Frames(3);while(wait.MoveNext())yield return wait.Current;}
        wait=Frames(100);while(wait.MoveNext())yield return wait.Current;
        Check(car.brakeSystem.handbrakePosition>.95f,"turning the wheel applies the brake: "+car.brakeSystem.handbrakePosition);
        car.brakeSystem.SetHandbrakePosition(0f);
        wait=Frames(200);while(wait.MoveNext())yield return wait.Current;
        Check(feeder.control.Value<.05f&&car.brakeSystem.handbrakePosition<.05f,"releasing the brake turns the wheel back");

        // Leaving the tank engine takes the live doors with it.
        kit.gameObject.SetActive(false);
        Check(external.transform.Cast<Transform>().All(t=>!t.gameObject.activeSelf),"changing back removes the live doors");
        kit.gameObject.SetActive(true);
        Check(external.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==2&&parked.Values.All(r=>!r.enabled),"switching the bodywork back on hangs both doors again");
        Raise(car,"ExternalInteractableLoaded",null);
    }

    static Mesh truckMesh;
    static bool TruckFrame(object __instance, Transform bogie, float halfWheelbase, float radius, float centreZ, ref Transform __result)
    {
        var clone = Child(bogie, "[Rearranged Easy Rider bogie frame]");
        clone.gameObject.AddComponent<MeshFilter>().sharedMesh = truckMesh;
        clone.gameObject.AddComponent<MeshRenderer>().sharedMaterial = FitMaterial("black");
        ((List<GameObject>)Get(__instance, "inspectionOwned")).Add(clone.gameObject);
        float width = (float)T("WheelRearranger").GetField("InspectionTruckFrameWidthScale", F).GetValue(null);
        clone.localScale = new Vector3(width, radius / .456f, halfWheelbase / .995f);
        clone.localPosition += Vector3.forward * centreZ;
        __result = clone;
        return false;
    }
    static bool Skip() => false;

    static T Blank<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    // The inert components the setup reads. The car object stays inactive, so none wakes.
    static void AddStandIns(TrainCar car)
    {
        var root = car.transform;
        var engine = Blank<ReciprocatingSteamEngine>();
        typeof(SimComponent).GetField("id", F).SetValue(engine, T("ArticulatedSimulation").GetField("MainEngineId", F).GetValue(null));
        engine.numCylinders = 2; engine.cylinderBore = .66f; engine.pistonStroke = .76f;
        // The native constructor's derived two-cylinder state.
        var cylinder = typeof(ReciprocatingSteamEngine).GetNestedType("CylinderData", F); var pair = Array.CreateInstance(cylinder, 2);
        for (int i = 0; i < 2; i++) pair.SetValue(FormatterServices.GetUninitializedObject(cylinder), i);
        foreach (var (name, value) in new (string, object)[] { ("cylinderData", pair), ("pistonRotationLead", .25f), ("chuffsPerCycle", 4), ("pistonArea", .342f), ("cylinderVolume", .26f) })
            typeof(ReciprocatingSteamEngine).GetField(name, F).SetValue(engine, value);
        var flow = Blank<SimulationFlow>();
        typeof(SimulationFlow).GetField("OrderedSimComps", F).SetValue(flow, new List<SimComponent> { engine });
        var controller = car.gameObject.AddComponent<SimController>();
        controller.simFlow = flow;
        car.gameObject.AddComponent<BrakesOverheatingController>().brakeRenderers = new Renderer[0];

        var animators = new List<PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair>();
        foreach (var side in new[] { "L", "R" })
        {
            var drive = root.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain " + side);
            animators.Add(new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair
                { animator = drive.gameObject.GetComponent<Animator>() ?? drive.gameObject.AddComponent<Animator>(), startTimeOffset = side == "L" ? 0f : .25f });
        }
        var rotation = root.Find("[wheel rotation]").gameObject;
        rotation.AddComponent<PoweredWheelRotationViaAnimation>().animatorSetups = animators.ToArray();
        var axles = new[] { "Axle_F", "Axle_R" }.SelectMany(a => root.Find(a + "/bogie_car").Cast<Transform>()).ToArray();
        var powered = new List<PoweredWheel>();
        foreach (var axle in axles)
        {
            if (axle.Find("axleF_model") != null || axle.Find("axleR_model") != null) continue;
            powered.Add(axle.gameObject.AddComponent<PoweredWheel>());
        }
        foreach (var (model, radius) in new[] { ("axleF_model", .355f), ("axleR_model", .575f) })
        {
            var spin = rotation.AddComponent<WheelRotationViaCode>();
            spin.wheelRadius = radius; spin.transformsToRotate = axles.Where(a => a.Find(model) != null).ToArray();
        }
        var sparks = root.Find("LocoS282A_Particles/[wheel sparks]").gameObject;
        sparks.AddComponent<WheelslipSparksController>().wheelSparks = new WheelslipSparksController.WheelSparksDefinition[0];
        sparks.AddComponent<WheelSlideSparksController>().sparkAnchors = new Transform[0];
        var traction = root.Find("[sim]/traction").gameObject;
        controller.tractionPortsFeeder = traction.AddComponent<TractionPortsFeeder>();
        controller.drivingForce = traction.AddComponent<DrivingForce>();
        controller.wheelslipController = traction.AddComponent<WheelslipController>();
        Set(controller.wheelslipController, "numberOfPoweredAxlesPort", Blank<Port>());
        foreach (string axle in new[] { "Axle_F", "Axle_R" }) if (root.Find(axle).GetComponent<Bogie>() == null) root.Find(axle).gameObject.AddComponent<Bogie>();
        root.Find("[sim]/poweredAxles").gameObject.AddComponent<ConfigurablePortDefinition>();
        var body = root.Find("LocoS282A_Body");
        if (body.GetComponent<LODGroup>() == null)
        {
            var group = body.gameObject.AddComponent<LODGroup>();
            int Level(Transform part)
            {
                for (var t = part; t != body; t = t.parent) if (t.name.StartsWith("Static_LOD")) return t.name[10] - '0';
                return part.name.EndsWith("_LOD1") ? 1 : 0;
            }
            var levels = body.GetComponentsInChildren<Renderer>(true).ToLookup(r => Level(r.transform));
            group.SetLODs(Enumerable.Range(0, 4).Select(i => new LOD(.6f / (i + 1) / (i + 1), levels[i].ToArray())).ToArray());
        }
    }

    static void AddBrakeShoes(TrainCar car)
    {
        var splitter = lms.GetType("LocoMeshSplitter.MeshSplitters.S282A.S282ABrakeShoeMeshSplitter", true);
        var init = splitter.GetMethod("Init", F);
        if (init != null) init.Invoke(null, null);
        var shoes = (GameObject)splitter.GetProperty("BrakeShoes", F).GetValue(null);
        foreach (var side in new[] { "L", "R" })
        {
            var copy = UnityEngine.Object.Instantiate(shoes, car.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain " + side));
            foreach (var r in copy.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = FitMaterial("380");
            copy.SetActive(true);
        }
        car.transform.Find("LocoS282A_Body/Static_LOD0/s282_brake_shoes").gameObject.SetActive(false);
    }

    // One native keyframe (fifteen per turn) on both drives, a quarter turn apart, then the
    // production retargets' own frame update.
    static void Pose(TrainCar car, JObject animation, string clipName, int frame)
    {
        var clip = animation["clips"].First(c => (string)c["name"] == "LocoS282A_Drivetrain" + clipName);
        foreach (var (side, offset) in new[] { ("R", 0), ("L", 11) })
        {
            var drive = car.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain " + side);
            var values = clip["frames"][(frame + offset) % 15]["values"];
            foreach (var bind in clip["bindings"])
            {
                var part = drive.Find((string)bind["path"]); if (part == null) continue;
                var keys = bind["indices"].Select((i, k) => (float?)values[(string)i] ?? (float)bind["first"][k]).ToArray();
                if ((int)bind["attribute"] == 1) part.localPosition = new Vector3(keys[0], keys[1], keys[2]);
                else if ((int)bind["attribute"] == 2) part.localRotation = new Quaternion(keys[0], keys[1], keys[2], keys[3]).normalized;
                else part.localScale = new Vector3(keys[0], keys[1], keys[2]);
            }
        }
        foreach (string name in new[] { "PoweredWheelRotater", "DriveRetarget", "ThreeCylinderInsideMotion" })
        {
            var type = core.GetType("RearrangedS282." + name); if (type == null || !typeof(Component).IsAssignableFrom(type)) continue;
            foreach (var item in car.GetComponentsInChildren(type, false)) type.GetMethod("LateUpdate", F).Invoke(item, null);
        }
    }

    // A whole turn of the wheels at every cutoff position: nothing that moves may enter the side tanks.
    static JArray TankMotion(TrainCar car, JObject animation, int id)
    {
        const float margin=.01f;var shape=T("TankShape");
        float Line(Vector2[] line,float z)=>(float)shape.GetMethod("Height",F).Invoke(null,new object[]{line,z});
        // The very boxes the tanks are drawn from, sampled every centimetre.
        var boxes=((IEnumerable)Get(Call("TankShape","Of",id),"Boxes")).Cast<object>().Select(b=>
        {
            Vector2[] floor=(Vector2[])Get(b,"Item3"),roof=(Vector2[])Get(b,"Item4");float from=floor[0].x,to=floor.Last().x;int n=Mathf.CeilToInt((to-from)/.01f);
            float[] At(Vector2[] line)=>Enumerable.Range(0,n+1).Select(i=>Line(line,Mathf.Min(to,from+i*.01f))).ToArray();
            return (In:(float)Get(b,"Item1"),Out:(float)Get(b,"Item2"),From:from,To:to,Floor:At(floor),Roof:At(roof));
        }).ToArray();
        Check(boxes.Length==5,"the tank's boxes were read");
        // How far inside a tank (car metres, height only) a point is; below zero is clear.
        float Depth(Vector3 p)
        {
            float x=Mathf.Abs(p.x),most=-9f;
            foreach(var b in boxes)
            {
                if(x<b.In-margin||x>b.Out+margin||p.z<b.From-margin||p.z>b.To+margin)continue;
                int i=Mathf.Clamp(Mathf.FloorToInt((p.z-b.From)/.01f),0,b.Floor.Length-1),j=Mathf.Min(i+1,b.Floor.Length-1);
                most=Mathf.Max(most,Mathf.Min(p.y-Mathf.Min(b.Floor[i],b.Floor[j]),Mathf.Max(b.Roof[i],b.Roof[j])-p.y));
            }
            return most;
        }
        var moving=car.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponent<Renderer>()?.enabled==true&&f.sharedMesh!=null&&f.sharedMesh.isReadable&&
            f.gameObject.activeInHierarchy&&!f.name.Contains("LOD1")&&f.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith("MovingParts_LOD0")||t.name.StartsWith("bogie",StringComparison.OrdinalIgnoreCase)))
            .Select(f=>(f,f.sharedMesh.vertices,f.sharedMesh.triangles)).Where(f=>f.Item3.Length>0).ToArray();
        Check(moving.Length>20,"moving parts are drawn: "+moving.Length);
        var worst=new Dictionary<string,(float,string)>();
        foreach(string clip in animation["clips"].Select(c=>((string)c["name"]).Replace("LocoS282A_Drivetrain","")))
        for(int frame=0;frame<15;frame++)
        {
            Pose(car,animation,clip,frame);
            foreach(var (part,points,faces) in moving)
            {
                var to=car.transform.worldToLocalMatrix*part.transform.localToWorldMatrix;var v=points.Select(p=>to.MultiplyPoint3x4(p)).ToArray();
                float deepest=-9f;Vector3 at=default;
                void Try(Vector3 p){float d=Depth(p);if(d>deepest){deepest=d;at=p;}}
                for(int i=0;i<faces.Length;i+=3)
                {
                    Vector3 a=v[faces[i]],b=v[faces[i+1]],c=v[faces[i+2]];
                    if(Mathf.Max(a.y,Mathf.Max(b.y,c.y))<1.2f||Mathf.Max(Mathf.Abs(a.x),Mathf.Max(Mathf.Abs(b.x),Mathf.Abs(c.x)))<.59f)continue;
                    Try(a);Try(b);Try(c);
                    foreach(var (p,q) in new[]{(a,b),(b,c),(c,a)})for(float step=.02f/Mathf.Max(.02f,(q-p).magnitude),k=step;k<1f;k+=step)Try(Vector3.Lerp(p,q,k));
                }
                if(deepest>-9f&&(!worst.TryGetValue(part.name,out var old)||deepest>old.Item1))worst[part.name]=(deepest,clip+" "+frame+" "+at.ToString("F3"));
            }
        }
        foreach(var w in worst)Check(w.Value.Item1<-margin,"moving part clears the tanks: "+w.Key+" "+w.Value);
        Check(worst.Count>0,"something moves beneath the tanks");
        return new JArray(worst.OrderByDescending(w=>w.Value.Item1).Select(w=>w.Key+": "+(-1000f*w.Value.Item1).ToString("F0")+" mm at "+w.Value.Item2));
    }

    static object Do(object runner, string name, params object[] args)
    {
        Mark(name); return Call(T("WheelRearranger"), name, runner, args);
    }

    static JArray Point(Vector3 p) => new JArray(Math.Round(p.x, 4), Math.Round(p.y, 4), Math.Round(p.z, 4));

    // Every drawn detailed part with its car-space bounds, for clearances and link stations.
    static JArray Parts(TrainCar car)
    {
        var list = new JArray();
        foreach (var filter in car.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<Renderer>();
            if (renderer == null || !renderer.enabled || filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.sharedMesh.triangles.Length == 0) continue;
            bool active = true; string path = filter.name;
            for (var t = filter.transform; t != car.transform && t != null; t = t.parent) { if (!t.gameObject.activeSelf) active = false; if (t != filter.transform) path = t.name + "/" + path; }
            if (!active || path.Contains("_LOD1") || path.Contains("_LOD2") || path.Contains("_LOD3") || path.Contains("modelLOD1")) continue;
            var bounds = UsedBounds(filter.sharedMesh, filter.transform, car.transform);
            list.Add(new JObject { ["path"] = path, ["at"] = Point(car.transform.InverseTransformPoint(filter.transform.position)), ["min"] = Point(bounds.min), ["max"] = Point(bounds.max) });
        }
        return list;
    }

    public static IEnumerator RunArrangement(string output)
    {
        progressPath = Path.Combine(Path.GetDirectoryName(output), "progress.txt");
        string dir = Path.GetDirectoryName(typeof(ArrangementFitProbe).Assembly.Location);
        var config = JObject.Parse(File.ReadAllText(Path.Combine(dir, "recipe-config.json")));
        int id = (int)config["arrangement"]; bool three = (bool)config["threeCylinder"];
        var inspect = InspectBodyNative.Run(Path.Combine(Path.GetDirectoryName(output), "inspect.json")); while (inspect.MoveNext()) yield return inspect.Current;
        foreach (string dependency in new[] { "DVLangHelper.Data.dll", "DVLangHelper.Runtime.dll" }) Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName((string)config["cc"]), "DVLangHelper", dependency));
        Assembly.LoadFrom(Path.Combine((string)config["cc"], "CarChanger.Common.dll"));
        var cc = Assembly.LoadFrom(Path.Combine((string)config["cc"], "CarChanger.Game.dll"));
        core = Assembly.LoadFrom((string)config["core"]); lms = Assembly.LoadFrom(Path.Combine((string)config["lms"], "LocoMeshSplitter.dll"));
        data = JObject.Parse(File.ReadAllText((string)config["native"]));
        fitMaterialData = JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"], "native-materials.json")));
        T("Main").GetProperty("ModPath", F).GetSetMethod(true).Invoke(null, new object[] { (string)config["mod"] + Path.DirectorySeparatorChar });
        var logger = T("Main").GetProperty("Logger", F); logger.GetSetMethod(true).Invoke(null, new[] { Activator.CreateInstance(logger.PropertyType, new object[] { "ArrangementFit" }) });
        var paths = Activator.CreateInstance(T("MeshExportPaths"), F, null, new object[] { (string)config["mod"], Directory.GetParent((string)config["managed"]).FullName }, null);
        T("MeshFinder").GetField("exportPaths", F).SetValue(null, paths);
        var harmony = new Harmony("s282.arrangement.fit.fixture");
        harmony.Patch(T("S282Target").GetMethod("IsCanonical", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical", F)));
        harmony.Patch(T("WheelRearranger").GetMethod("AddInspectionTruckFrame", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("TruckFrame", F)));
        harmony.Patch(T("WheelRearranger").GetMethod("ApplyDriverQuartering", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        harmony.Patch(typeof(WheelslipSparksController.WheelSparksDefinition).GetMethod("Init", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        var template = Template(); AddNativeVisuals(template, JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"], "native-mesh-attributes.json"))));
        foreach (var path in JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"], "native-particle-paths.json")))["paths"])
        {
            var particle = template.transform.Find((string)path).gameObject.AddComponent<ParticleSystem>(); var main = particle.main; main.playOnAwake = false;
            var emission = particle.emission; emission.enabled = false;
        }
        Call("BodyLengthRecipe", "RegisterNative", template); var car = Rig(template); car.carLivery.prefab = template; SeedExplosion(car, cc);
        AddStandIns(car); AddBrakeShoes(car);
        var finder = T("MeshFinder").GetProperty("Instance", F).GetValue(null);
        truckMesh = (Mesh)Call(T("MeshFinder"), "ReadableRetargetMesh", finder, new Mesh { name = "bogie2_LOD0" });
        yield return null;

        var runner = car.gameObject.AddComponent(T("WheelRearranger")); Set(runner, "loco", car);
        // The layout code reads what is shown, so the car must be active. Its stand-ins never wake.
        foreach (var type in car.GetComponentsInChildren<MonoBehaviour>(true).Concat(car.interior.GetComponentsInChildren<MonoBehaviour>(true))
            .Where(c => c != null).Select(c => c.GetType()).Append(T("WheelRearranger")).Distinct())
            for (var t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                foreach (string message in new[] { "Awake", "OnEnable", "Start", "OnDisable", "Update", "FixedUpdate", "LateUpdate", "OnDestroy" })
                {
                    var method = t.GetMethod(message, F | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                    if (method != null && !method.IsAbstract && method.ReturnType == typeof(void) && !t.IsGenericType)
                        harmony.Patch(method, prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
                }
        // Loco Mesh Splitter's own component, without its game-only constructor, so it moves its parts itself.
        var loader = lms.GetType("LocoMeshSplitter.MeshLoaders.S282AMeshLoader", true);
        harmony.Patch(loader.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Single(), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        var gadgets = loader.GetField("cpm", F).FieldType;
        harmony.Patch(gadgets.GetMethod("ReloadAllGadgetMeshTransforms", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        var splitter = car.gameObject.AddComponent(loader); Set(splitter, "Car", car); Set(splitter, "cpm", car.gameObject.AddComponent(gadgets));
        foreach (int lod in new[] { 0, 1 }) Set(splitter, "SplitLocoBodyLOD" + lod, car.transform.Find("LocoS282A_Body/Static_LOD" + lod + "/s282a_split_body(Clone)"));
        Set(runner, "splitS282A", splitter);
        Mark("activate"); car.gameObject.SetActive(true);
        var field = T("Main").GetField("settings", F);
        var options = Activator.CreateInstance(field != null ? field.FieldType : T("Main").GetProperty("settings", F).PropertyType, true);
        if (field != null) field.SetValue(null, options); else T("Main").GetProperty("settings", F).GetSetMethod(true).Invoke(null, new[] { options });
        options = T("WheelRearranger").GetProperty("ArrangementSettings", F).GetValue(runner);
        Check(options != null, "Default arrangement settings exist");
        if (three) Set(options, "threeCylinderArrangements", new[] { id });
        bool noTruck = (bool?)config["removeTruck"] == true;
        if (noTruck) { Set(options, "removedTrailingTruckArrangements", new[] { id }); Check((bool)options.GetType().GetMethod("RemoveTrailingTruck", F).Invoke(options, new object[] { id }), "the trailing truck option is offered"); }
        foreach (string step in new[] { "SetupBody", "SetupLubrication", "SetupAir", "SetupFrontBogie", "SetupRearBogie", "SetupDrivers", "CacheDriverLayouts",
            "CacheDrivenSprings", "CacheConnectingRodSpacing", "CacheOilCupMounts", "CacheCylinderCasings", "CacheSteamConnections",
            "SetupPacificHudsonValveGear", "SetupArticulatedGeometry" }) Do(runner, step);
        yield return null;

        var recipe = Call("BodyLengthRecipe", "Native", id); object layout = null, body = null;
        if (recipe != null)
        {
            Call("BodyLengthRestoration", "RestoreEarly", car, recipe); yield return null;
            layout = Get(recipe, "Layout"); body = Call("BodyLengthPresentation", "Begin", car, layout);
        }
        // In game arrangements 59 and 60 are only ever fitted to its own vehicle, whose cab front takes the S060 windows.
        bool tank=id==59||id==60;if(tank)car.carLivery.id="RearrangedS282_TankEngine";
        Do(runner, "PrepareThreeCylinder", id);
        Do(runner, "ApplyLegacyGeometry", id);
        float radius = (float)Get(car.SimController.drivingForce, "wheelRadius");
        Do(runner, "ApplyScaledLeadBogie", id);
        Do(runner, "ApplyLargeDriverClearance", id, radius);
        Do(runner, "ApplyHighSpeedDriverScale", id, radius);
        Do(runner, "ApplyHighSpeedLead", id);
        Do(runner, "ApplyExpressSetback", id);
        Do(runner, "ApplyAdriaticGeometry", id);
        Do(runner, "ApplyDriverLayout", id);
        Do(runner, "SeatAdriaticDriverFittings", id);
        Do(runner, "ApplyConnectingRodSpacing", id, Do(runner, "CentreFourCoupledCylinders", id));
        Do(runner, "ApplyNativeCylinders", id);
        Do(runner, "ApplyTwelveSmallCylinderAdvance", id);
        Mark("ApplyPacificHudsonValveGear");
        T("WheelRearranger").GetMethod("ApplyPacificHudsonValveGear", F).Invoke(runner, new object[] { true, false });
        Do(runner, "AlignAdditionalPoweredAxles", id);
        Do(runner, "ApplyCylinderCasings", id);
        Do(runner, "ApplyFranklinDriverPins", id);
        if (noTruck)
        {
            Set(runner, "trailingTruckRemoved", true); Do(runner, "RemoveSelectedTrailingTruck");
            int left = car.Bogies.Sum(b => { var root = b.transform.Find("bogie_car"); return Enumerable.Range(0, root.childCount).Count(i => root.GetChild(i).name.StartsWith("[axle]") && root.GetChild(i).gameObject.activeInHierarchy); });
            var wheels = (int[])T("WheelRearranger").GetMethod("EffectiveLocomotiveWheels", F).Invoke(runner, new object[] { id });
            Check(wheels.Last() == 0 && left == wheels.Sum() / 2, "with the truck removed the physical axles match: " + left);
        }
        Do(runner, "ApplySteamConnections", id);
        if (body != null) Do(runner, "FinishBodyFittings", body, layout);

        Do(runner, "ApplyDrivenSprings", id);
        Set(runner, "currentWA", Enum.ToObject(T("WheelArrangementType"), id));
        Do(runner, "ClearDriverGuidePlates", id);
        if (tank)
        {   // Its leading driver stands inside the bracket: the bars keep their working length, outside the wheel.
            var guides = car.GetComponentsInChildren<MeshFilter>().Where(m => m.name.StartsWith("s282a_crosshead_guide")).ToArray();
            Check(guides.Length > 0, "tank engine crosshead guides are drawn");
            foreach (var guide in guides)
            {
                var points = guide.sharedMesh.vertices;
                var drawn = guide.sharedMesh.triangles.Select(i => car.transform.InverseTransformPoint(guide.transform.TransformPoint(points[i]))).ToArray();
                if (drawn.Length == 0) continue;
                Check(drawn.Max(p => p.z) - drawn.Min(p => p.z) > 1.39f, "crosshead guide keeps its working length: " + guide.name);
                Check(drawn.Min(p => Math.Abs(p.x)) > .92f, "crosshead guide stands outside the leading driver: " + guide.name);
            }
        }
        Do(runner, "ApplyHiddenNativeLinkages", id);
        Do(runner, "ApplyReverserLinks", id);
        if (three) Do(runner, "ApplyThreeCylinder", id, 0f);
        int frame = (int)config["crankFrame"];
        if (frame >= 0)
        {
            var animation = JObject.Parse(File.ReadAllText((string)config["animation"]));
            // All fifteen positions must solve; the last one is drawn.
            for (int i = 1; i <= 15; i++) { Mark("Pose " + (frame + i) % 15); Pose(car, animation, (string)config["clip"], (frame + i) % 15); }
        }
        if(tank)TankFit(car,runner,(string)config["tankDonor"],id);
        if(tank){Mark("tank controls");var controls=TankControls(car);while(controls.MoveNext())yield return controls.Current;}
        JArray motion=null;
        if(tank){Mark("tank motion");var turn=JObject.Parse(File.ReadAllText((string)config["animation"]));motion=TankMotion(car,turn,id);Pose(car,turn,(string)config["clip"],Math.Max(frame,0));}
        if(id==58||tank)InnerFirebox(car,id,(string)config["firebox"]);
        ExportFit(car, Path.Combine(Path.GetDirectoryName(output), "native-fit.json"));
        firebox?.Invoke();
        File.WriteAllText(output, new JObject { ["passed"] = true, ["tankMotion"] = motion, ["arrangement"] = id, ["threeCylinder"] = three, ["checks"] = checks, ["crankFrame"] = frame,
            ["driverRadius"] = (float)Get(car.SimController.drivingForce, "wheelRadius"), ["workingBoreScales"] = new JArray(((System.Collections.IDictionary)Get(runner, "workingBoreScales")).Values.Cast<object>().Select(v => (float)v)),
            ["scope"] = "Production geometry methods on the exact native mesh hierarchy; inert simulation. Not gameplay.", ["parts"] = Parts(car) }.ToString());
    }
}
