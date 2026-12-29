using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DV;
using DV.ThingTypes;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using UnityEngine;

static class Program {
    static int checks;
    static void Check(bool value,string label) { if(!value)throw new Exception("FAIL: "+label); checks++; }
    static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static object Hook(string nested,string method,params object[] args)=>typeof(ConventionalSpawn).GetNestedType(nested,Private).GetMethod(method,Private).Invoke(null,args);
    static TrainCar Car() { var car=new GameObject().AddComponent<TrainCar>(); car.gameObject.AddComponent<LocoMeshSplitter.MeshLoaders.S282AMeshLoader>(); return car; }
    static JObject Data()=>new(){["foreign"]=new JObject{["state"]="keep"},[ConventionalArrangementState.SaveKey]=new JObject{["version"]=1,["arrangement"]=34}};
    static JObject Save(TrainCar car,JObject data=null) { data??=new JObject(); var saver=car.gameObject.GetComponent<SimCarStateSave>()??car.gameObject.AddComponent<SimCarStateSave>(); Hook("SavingCarState","Postfix",saver,data); return data; }
    static void Start(TrainCar car)=>Hook("NewLogicCar","Postfix",car);
    static ConventionalArrangementState State(ConventionalSpawn owner)=>(ConventionalArrangementState)typeof(ConventionalSpawn).GetField("state",Private).GetValue(owner);

    public static void Main(string[] args) {
        {
            var stock=Car();var state=Data();
            var payload=(JObject)state[ConventionalArrangementState.SaveKey];
            payload["arrangement"]=59;
            payload["tankSupplies"]=new JObject{["water"]=8123,["coal"]=1765};
            Hook("LoadingCarState","Postfix",stock,state);
            var saved=Save(stock)[ConventionalArrangementState.SaveKey];
            Check((int?)saved["arrangement"]==(int)WheelArrangementType.s282,"Missing tank vehicle selects stock");
            Check(JToken.DeepEquals(saved["tankSupplies"],payload["tankSupplies"]),"Dormant tank supplies survive stock fallback");
        }
        StockTruckOwnership();
        RandomTenderSelection();
        NativeReset();
        foreach(string kind in new[]{"generic heavy","custom steam","copied stock ID","demonstrator livery","missing livery","missing logic"}) {
            var car=Car();
            if(kind=="generic heavy")car.carLivery=new(){id="LocoSteamHeavy"};
            if(kind=="custom steam")car.carLivery=new(){id="CCL_CustomSteam"};
            if(kind=="copied stock ID")car.carLivery=new(){id="LocoS282A"};
            if(kind=="demonstrator livery")car.carLivery=new(){id="LocoS282A_Demonstrator"};
            if(kind=="unique stock")car.uniqueCar=true;
            if(kind=="missing livery")car.carLivery=null;
            if(kind=="missing logic")car.logicCar=null;
            var data=Data(); var before=data.DeepClone();
            Save(car,data);
            Check(car.GetComponent<ConventionalSpawn>()==null,kind+": saving does not attach an owner");
            Check(JToken.DeepEquals(data,before),kind+": save data unchanged");
            Hook("LoadingCarState","Postfix",car,data); Start(car); Hook("TrainCarStarted","Postfix",car);
            ConventionalSpawn.RecordApplied(car,35);
            Check(car.GetComponent<ConventionalSpawn>()==null,kind+": load/spawn/radio record cannot claim car");
            Check(car.GetComponent<WheelRearranger>()==null&&JToken.DeepEquals(data,before),kind+": no conversion or save mutation");
            Check((bool)Hook("ReturningToPool","Prefix",car),kind+": native teardown allowed");
        }
        Check(MultiplayerSync.Forgotten.Count==1&&MultiplayerSync.Forgotten.All(S282Target.IsNormal),"Only the normal native livery enters multiplayer pool cleanup, including a car whose logic is already detached");
        MultiplayerSync.Guest=true;
        var guest=Car();Hook("LoadingCarState","Postfix",guest,Data());Start(guest);Hook("TrainCarStarted","Postfix",guest);
        Check(guest.GetComponent<ConventionalSpawn>()==null&&guest.GetComponent<WheelRearranger>()==null,"Guest spawn and local save restoration defer entirely to authoritative state");
        ConventionalSpawn.RecordApplied(guest,48);var guestOwner=guest.GetComponent<ConventionalSpawn>();
        Check(State(guestOwner).AppliedId==48&&State(guestOwner).PendingId==null&&guestOwner.Started.Count==0,"Guest records an authoritative Express choice without starting local conversion");
        Check((int)Save(guest)[ConventionalArrangementState.SaveKey]["arrangement"]==48,"Guest accepted arrangement is recorded instead of stale local saved choice");
        foreach(int id in new[]{49,50}) {
            var replica=Car();Hook("LoadingCarState","Postfix",replica,Data());
            Check(replica.GetComponent<ConventionalSpawn>()==null,"Guest local save does not apply arrangement before host state "+id);
            ConventionalSpawn.RecordApplied(replica,id);var accepted=replica.GetComponent<ConventionalSpawn>();
            Check(State(accepted).AppliedId==id&&accepted.Started.Count==0&&(int)Save(replica)[ConventionalArrangementState.SaveKey]["arrangement"]==id,"Guest saves host-selected arrangement without local conversion "+id);
        }
        var guestGear=guest.gameObject.AddComponent<WheelRearranger>();
        Check((bool)Hook("ReturningToPool","Prefix",guest)&&guestGear.Reset==1&&!State(guestOwner).HasSelection&&MultiplayerSync.Forgotten.Contains(guest),"Guest pool return restores gear, clears saved ownership and forgets its network identity");
        MultiplayerSync.Guest=false;
        Check(!S282Target.IsNormal(null),"Null car excluded");
        var normal=Car(); Check(S282Target.IsNormal(normal),"Canonical non-unique S282 accepted");
        Check((int)Save(normal)[ConventionalArrangementState.SaveKey]["arrangement"]==10,"Normal save without spawn callback writes stock choice");
        var owner=normal.GetComponent<ConventionalSpawn>();
        ConventionalSpawn.RecordApplied(normal,35);
        Check((int)Save(normal)[ConventionalArrangementState.SaveKey]["arrangement"]==35,"Normal manual arrangement saved");
        BodyBoilerPhysics.FailSave=true;var refused=Save(normal)[ConventionalArrangementState.SaveKey] as JObject;BodyBoilerPhysics.FailSave=false;
        Check(refused!=null&&(int)refused["arrangement"]==35&&refused[BodyLengthRecipe.SaveMember]==null&&refused[BodyBoilerPhysics.SaveMember]==null&&refused[BodyMassPhysics.SaveMember]==null,
            "A refused physical payload keeps the world save and the arrangement, and drops every physical member");
        var reload=Car(); Hook("LoadingCarState","Postfix",reload,Save(normal)); var reloaded=reload.GetComponent<ConventionalSpawn>();
        Check(State(reloaded).PendingId==35,"Normal arrangement restored as pending");
        var queued=reloaded.Started.Single().Routine; queued.MoveNext(); queued.MoveNext();
        Check(reload.GetComponent<WheelRearranger>().Applied==1&&State(reloaded).PendingId==null,"Normal saved arrangement applied through real coroutine");
        foreach(int id in new[]{49,50}) {
            var car=Car(); ConventionalSpawn.RecordApplied(car,id);var saved=Save(car);
            Check((int)saved[ConventionalArrangementState.SaveKey]["arrangement"]==id,"New arrangement saved without renumbering: "+id);
            var fresh=Car();Hook("LoadingCarState","Postfix",fresh,saved);var pending=fresh.GetComponent<ConventionalSpawn>();
            Check(State(pending).PendingId==id,"New arrangement restored as pending: "+id);
            var coroutine=pending.Started.Single().Routine;coroutine.MoveNext();coroutine.MoveNext();
            Check(fresh.GetComponent<WheelRearranger>().Applied==1&&(int)fresh.GetComponent<WheelRearranger>().currentWA==id&&State(pending).PendingId==null,"New saved arrangement applied on reload: "+id);
        }
        // 2-6-4T: onboard supplies save, reload and leave with a pooled car; a stock fallback keeps dormant quantities.
        {
            var tank=Car();ConventionalSpawn.RecordApplied(tank,59);TankSupplies.For(tank).Load(new JObject{["water"]=8000f,["coal"]=2500f});
            var saved=Save(tank);var held=saved[ConventionalArrangementState.SaveKey][TankSupplies.Key];
            Check((int)saved[ConventionalArrangementState.SaveKey]["arrangement"]==59&&(float)held["water"]==8000f&&(float)held["coal"]==2500f,"Tank engine saves its water and coal");
            var again=Car();again.carLivery=new(){id="RearrangedS282_TankEngine"};Hook("LoadingCarState","Postfix",again,saved);
            Check(JToken.DeepEquals(again.GetComponent<TankSupplies>().Stored,held)&&State(again.GetComponent<ConventionalSpawn>()).PendingId==59,"Tank engine reloads its water and coal");
            var native=Car();BodyLengthLoad.Native.Add(native);Hook("LoadingCarState","Postfix",native,saved);BodyLengthLoad.Native.Clear();
            Check(JToken.DeepEquals(native.GetComponent<TankSupplies>().Stored,held),"A stock fallback retains dormant supplies");
            Hook("ReturningToPool","Prefix",again);Check(again.GetComponent<TankSupplies>().Stored==null,"Pooling clears the onboard supplies");
        }
        var future=new JObject{["version"]=999,["arrangement"]=999,["extra"]="keep"};
        Hook("LoadingCarState","Postfix",normal,new JObject{[ConventionalArrangementState.SaveKey]=future});
        Check(JToken.DeepEquals(Save(normal)[ConventionalArrangementState.SaveKey],future),"Normal future payload preserved verbatim");
        var nativeOnly=Car(); RearrangedS282.Main.settings.spawnRandomWA=true;
        Hook("LoadingCarState","Postfix",nativeOnly,new JObject());
        Check((int)Save(nativeOnly)[ConventionalArrangementState.SaveKey]["arrangement"]==10,"Old native save not retroactively randomized");
        var random=Car(); Start(random); var randomOwner=random.GetComponent<ConventionalSpawn>();
        Check(State(randomOwner).PendingId==34,"Normal new spawn still uses configured random pool");
        var interrupted=Car();Start(interrupted);var interruptedOwner=interrupted.GetComponent<ConventionalSpawn>();var deferred=interruptedOwner.Started.Single().Routine;
        deferred.MoveNext();MultiplayerSync.Guest=true;deferred.MoveNext();
        Check(interrupted.GetComponent<WheelRearranger>()==null&&State(interruptedOwner).PendingId==34,"An already queued local spawn cannot convert after entering guest mode");
        MultiplayerSync.Guest=false;
        random.uniqueCar=true; var late=randomOwner.Started.Single().Routine; late.MoveNext(); late.MoveNext();
        Check(random.GetComponent<WheelRearranger>()==null,"Identity change cancels queued conversion before geometry mutation");
        var unrelated=Data(); var copy=unrelated.DeepClone(); Save(random,unrelated);
        Check((int)unrelated[ConventionalArrangementState.SaveKey]["arrangement"]==34&&State(randomOwner).PendingId==34,"Temporary unique flag retains pending save ownership");
        ConventionalSpawn.RecordApplied(random,35); Check(State(randomOwner).AppliedId==35,"Existing owner can record an accepted arrangement despite flag changes");
        var pool=Car(); ConventionalSpawn.RecordApplied(pool,35); var poolOwner=pool.GetComponent<ConventionalSpawn>();
        var gear=pool.gameObject.AddComponent<WheelRearranger>();
        Check((bool)Hook("ReturningToPool","Prefix",pool)&&gear.Reset==1&&!State(poolOwner).HasSelection,"Owned normal pool return restores and clears selection");
        pool.CarGUID="B"; Start(pool);
        Check(State(poolOwner).Guid=="B"&&State(poolOwner).PendingId==34,"Reused normal car starts fresh GUID and selection");
        var canonical=Globals.G.Types.Normal; var types=Globals.G.Types;
        types.Available=false; Check(!S282Target.IsNormal(Car()),"Missing native registry entry fails closed"); types.Available=true;
        Globals.G=null; Check(!S282Target.IsNormal(normal),"Missing Globals fails closed"); Globals.G=new Globals{Types=types};
        var harmony=new HarmonyLib.Harmony();S282SpawnScope.Register(harmony);
        Check(harmony.SpawnTargets==3,"All three native spawn paths registered");
        var enter=typeof(S282SpawnScope).GetMethod("Enter",Private);var exit=typeof(S282SpawnScope).GetMethod("Exit",Private);
        var uniqueArgs=new object[]{true,null};enter.Invoke(null,uniqueArgs);
        Check(!S282Target.IsNormal(normal),"Unique spawn excluded during Awake before instance flag assignment");
        var unclaimed=Car();Start(unclaimed);Check((int)Save(unclaimed)[ConventionalArrangementState.SaveKey]["arrangement"]==10,"Unique spawn scope claims native persistence but never randomizes");
        var nested=new object[]{false,null};enter.Invoke(null,nested);
        Check(S282Target.IsNormal(normal),"Nested ordinary spawn uses its own native argument");
        exit.Invoke(null,new object[]{nested[1],null});Check(!S282Target.IsNormal(normal),"Nested scope restores unique parent");
        var failure=new Exception("native spawn failure");
        Check(ReferenceEquals(exit.Invoke(null,new object[]{uniqueArgs[1],failure}),failure)&&S282Target.IsNormal(normal),"Exception finalizer restores scope and preserves native failure");
        enter.Invoke(null,uniqueArgs);exit.Invoke(null,new object[]{null,null});
        Check(!S282Target.IsNormal(normal),"Skipped prefix finalizer cannot overwrite another spawn scope");
        exit.Invoke(null,new object[]{uniqueArgs[1],null});Check(S282Target.IsNormal(normal),"Ordinary eligibility restored after spawn completes");
        OwnedChecks();
        Console.WriteLine(checks);
        File.WriteAllText(args[0],new JObject{["passed"]=true,["checks"]=checks,["limitations"]="Managed train/registry/coroutine stand-ins; actual production ownership and save-hook bodies, no Unity runtime"}.ToString());
    }
    // MoreDemoLocos: after a reload the one restoration record follows its unfinished copy.
    static void RecordlessDemonstratorChecks() {
        var serviced=Car();serviced.uniqueCar=true;serviced.CarGUID="serviced";
        var wreck=Car();wreck.uniqueCar=true;wreck.CarGUID="copy";
        var garage=new DV.ThingTypes.GarageType_v2();
        var record=new DV.LocoRestoration.LocoRestorationController {locoLivery=wreck.carLivery,loco=wreck,saveData=new JObject{["loco"]="copy"},
            loadingDone=true,State=DV.LocoRestoration.LocoRestorationController.RestorationState.S0_Initialized,garageSpawner=new(){garageType=garage}};
        DV.LocoRestoration.LocoRestorationController.allLocoRestorationControllers.Add(record);
        Check(!S282Target.CanModify(serviced),"Unclaimed unique S282 is refused while the demonstrator was never serviced");
        LicenseManager.Instance.Unlocked.Add(garage);
        Check(S282Target.CanModify(serviced),"Serviced demonstrator whose record was taken over is accepted");
        Check(!S282Target.CanModify(wreck),"The record's own unfinished locomotive is still refused");
        record.loadingDone=false;Check(!S282Target.CanModify(serviced),"Nothing unclaimed is accepted while a restoration is loading");record.loadingDone=true;
        var scope=typeof(S282Target).GetField("UniqueSpawnInProgress",Private);
        scope.SetValue(null,true);Check(!S282Target.CanModify(serviced),"Nothing unclaimed is accepted during a unique spawn");scope.SetValue(null,false);
        LicenseManager.Instance.Unlocked.Clear();
        DV.LocoRestoration.LocoRestorationController.allLocoRestorationControllers.Clear();
        Check(!S282Target.CanModify(serviced),"Unclaimed unique S282 stays refused without any restoration controller");
    }
    static void RandomTenderSelection()
    {
        var previous=RearrangedS282.Main.settings;
        var settings=new Settings{spawnRandomWA=true,Choice=10,SelectedTender=Settings.TenderChoice.Short};
        RearrangedS282.Main.settings=settings;
        var shortSpawn=Car();
        Start(shortSpawn);
        var shortOwner=shortSpawn.GetComponent<ConventionalSpawn>();
        Check(shortOwner.Started.Count==1,"Random stock arrangement with Short bypasses the stock no-op path");
        var routine=shortOwner.Started.Single().Routine;
        BodyLengthTender.NotReady="waiting for a tender";
        routine.MoveNext();
        routine.MoveNext();
        Check(shortSpawn.GetComponent<WheelRearranger>().BodyTransactions.Count==0,"Random stock arrangement with Short waits for the native tender");
        BodyLengthTender.NotReady=null;
        routine.MoveNext();
        Check(shortSpawn.GetComponent<WheelRearranger>().BodyTransactions.SequenceEqual(new[]{true}),"Random stock arrangement applies Short after coupling readiness");

        settings.Choice=34;
        settings.SelectedTender=Settings.TenderChoice.Venti;
        BodyPhysicsProfile.LayoutWithBodyChange=34;
        var refused=Car();
        var gear=refused.gameObject.AddComponent<WheelRearranger>();
        gear.AllowTenderSwap=false;
        Start(refused);
        routine=refused.GetComponent<ConventionalSpawn>().Started.Single().Routine;
        routine.MoveNext();
        routine.MoveNext();
        Check(gear.BodyTransactions.SequenceEqual(new[]{true,false})&&gear.Applied==1,"Refused Venti swap still applies the existing body conversion");

        var loaded=Car();
        Hook("LoadingCarState","Postfix",loaded,Data());
        routine=loaded.GetComponent<ConventionalSpawn>().Started.Single().Routine;
        routine.MoveNext();
        routine.MoveNext();
        Check(loaded.GetComponent<WheelRearranger>().BodyTransactions.SequenceEqual(new[]{false}),"Reload restores the body without replacing the saved tender");

        MultiplayerSync.InSession=true;
        var host=Car();
        Start(host);
        routine=host.GetComponent<ConventionalSpawn>().Started.Single().Routine;
        routine.MoveNext();
        routine.MoveNext();
        Check(host.GetComponent<WheelRearranger>().BodyTransactions.SequenceEqual(new[]{false}),"Multiplayer host applies the body without swapping the tender");
        MultiplayerSync.InSession=false;
        BodyPhysicsProfile.LayoutWithBodyChange=null;
        RearrangedS282.Main.settings=previous;
    }
    // James, 28 Dec 2026: a saved loco whose body cannot be restored loads as the native 2-8-2 with the native tender.
    static void NativeReset()
    {
        (TrainCar Car,WheelRearranger Gear,System.Collections.IEnumerator Routine) Load(string tender)
        {
            var car=Car();var gear=car.gameObject.AddComponent<WheelRearranger>();
            if(tender!=null){var other=new GameObject().AddComponent<TrainCar>();other.carLivery=new(){id=tender};car.rearCoupler.coupledTo=new Coupler{train=other};}
            BodyLengthLoad.Native.Add(car);Hook("LoadingCarState","Postfix",car,Data());BodyLengthLoad.Native.Clear();
            var routine=car.GetComponent<ConventionalSpawn>().Started.Single().Routine;routine.MoveNext();routine.MoveNext();
            return (car,gear,routine);
        }
        bool Finished(TrainCar car){var s=State(car.GetComponent<ConventionalSpawn>());return s.PendingId==null&&s.AppliedId==10&&!s.NativeReset;}
        foreach(string livery in new[]{BodyLengthTender.ShortLivery,BodyLengthTender.LongLivery})
        {
            BodyLengthTender.NotReady="tender still settling";
            var (car,gear,routine)=Load(livery);
            Check(gear.NativeTenderSwaps==0&&!Finished(car),"Reset loco waits for its tender: "+livery);
            BodyLengthTender.NotReady=null;routine.MoveNext();
            Check(gear.NativeTenderSwaps==1&&gear.Applied==0&&Finished(car),"Reset loco takes the native tender and no arrangement: "+livery);
            Check((int)Save(car)[ConventionalArrangementState.SaveKey]["arrangement"]==10,"Reset loco saves as the 2-8-2: "+livery);
        }
        foreach(string livery in new[]{"LocoS282B","CCL_OtherTender",null})
        {
            var (car,gear,_)=Load(livery);
            Check(gear.NativeTenderSwaps==0&&gear.BodyTransactions.Count==0&&Finished(car),"Any other tender is left alone: "+(livery??"none"));
        }
        BodyLengthTender.NotReady="cars behind the tender";
        {
            var (car,gear,routine)=Load(BodyLengthTender.ShortLivery);
            Time.realtimeSinceStartup+=31;routine.MoveNext();
            Check(gear.NativeTenderSwaps==0&&Finished(car),"A tender that never becomes free is kept after the wait");
        }
        BodyLengthTender.NotReady=null;MultiplayerSync.InSession=true;
        {
            var (car,gear,_)=Load(BodyLengthTender.LongLivery);
            Check(gear.NativeTenderSwaps==0&&Finished(car),"Multiplayer host keeps the tender vehicle");
        }
        MultiplayerSync.InSession=false;
    }
    static void StockTruckOwnership()
    {
        var previous=RearrangedS282.Main.settings;RearrangedS282.Main.settings=new Settings{RemoveStockTruck=true};
        var untouched=Car();Start(untouched);
        Check(untouched.GetComponent<WheelRearranger>()==null,"Truck preference does not manage an untouched native stock spawn");
        var managed=Car();var wheels=managed.gameObject.AddComponent<WheelRearranger>();wheels.LocomotiveTrailingTruckRemoved=true;
        ConventionalSpawn.RecordApplied(managed,10);var saved=Save(managed);
        Check((bool?)saved[ConventionalArrangementState.SaveKey]["managedStock"]==true,"Explicit stock truck override persists its opt-in ownership");
        var reloaded=Car();Hook("LoadingCarState","Postfix",reloaded,saved);var owner=reloaded.GetComponent<ConventionalSpawn>();
        Check(owner.Started.Count>0,"Saved managed stock bypasses the untouched-stock no-op path");
        var routine=owner.Started.Last().Routine;routine.MoveNext();routine.MoveNext();
        Check(reloaded.GetComponent<WheelRearranger>()?.LocomotiveTrailingTruckRemoved==true,"Managed stock truck removal reapplies on safe reload");
        RearrangedS282.Main.settings.RemoveStockTruck=false;var gear=reloaded.GetComponent<WheelRearranger>();gear.TrySwitchStage2(10);ConventionalSpawn.RecordApplied(reloaded,10);
        Check(Save(reloaded)[ConventionalArrangementState.SaveKey]["managedStock"]==null,"Restoring native truck removes managed stock override marker");
        RearrangedS282.Main.settings=previous;
    }

    static void OwnedChecks() {
        var moving=Car();moving.Speed=3;Hook("LoadingCarState","Postfix",moving,Data());var movingOwner=moving.GetComponent<ConventionalSpawn>();
        var movingRoutine=movingOwner.Started.Last().Routine;movingRoutine.MoveNext();movingRoutine.MoveNext();
        Check(moving.GetComponent<WheelRearranger>()==null&&(int)Save(moving)[ConventionalArrangementState.SaveKey]["arrangement"]==34,"Moving load retains saved choice without unsafe geometry edits");
        moving.Speed=0;var refused=moving.gameObject.AddComponent<WheelRearranger>();refused.AllowSwitch=false;movingRoutine.MoveNext();
        Check(refused.Applied==1&&State(movingOwner).PendingId==34&&(int)Save(moving)[ConventionalArrangementState.SaveKey]["arrangement"]==34,"A refused conversion retains saved intent and stops retrying geometry");
        moving.logicCar=null;
        Check((int)Save(moving)[ConventionalArrangementState.SaveKey]["arrangement"]==34,"Existing same-GUID save owner retains data even after logic detaches");
        var unique=Car();unique.uniqueCar=true;Start(unique);
        Check(S282Target.IsCanonical(unique)&&!S282Target.CanModify(unique),"Unknown unique native S282 prepares/saves but cannot be manually converted");
        Check((int)Save(unique)[ConventionalArrangementState.SaveKey]["arrangement"]==10&&unique.GetComponent<WheelRearranger>()==null,"Unique new spawn stays stock even with random spawning enabled");
        var payload=Data();var original=payload.DeepClone();Hook("LoadingCarState","Postfix",unique,payload);
        var owner=unique.GetComponent<ConventionalSpawn>();var queued=owner.Started.Last().Routine;queued.MoveNext();queued.MoveNext();
        Check(State(owner).PendingId==34&&unique.GetComponent<WheelRearranger>()==null,"Incomplete unique restoration keeps saved intent without changing running gear");
        Check(JToken.DeepEquals(payload,original)&&(int)Save(unique)[ConventionalArrangementState.SaveKey]["arrangement"]==34,"Unique pending save retains arrangement and leaves input document unchanged");
        unique.uniqueCar=false;queued.MoveNext();
        Check(unique.GetComponent<WheelRearranger>()?.currentWA==(WheelArrangementType)34&&(int)Save(unique)[ConventionalArrangementState.SaveKey]["arrangement"]==34,"Late LocoOwnership flag validation applies the original arrangement, never writes default 10");
        var controller=new DV.LocoRestoration.LocoRestorationController {locoLivery=unique.carLivery,loco=unique,saveData=new JObject{["loco"]=unique.CarGUID},loadingDone=true};
        DV.LocoRestoration.LocoRestorationController.allLocoRestorationControllers.Add(controller);
        foreach(int stage in Enumerable.Range(0,11)) {
            controller.State=(DV.LocoRestoration.LocoRestorationController.RestorationState)stage;
            Check(S282Target.CanModify(unique)==(stage>=9),"Native restoration stage gate "+stage+" even after ownership clears unique flag");
        }
        controller.loadingDone=false;Check(!S282Target.CanModify(unique),"Restoration still loading cannot be converted");controller.loadingDone=true;
        controller.loco=null;unique.uniqueCar=true;Check(S282Target.CanModify(unique),"Garage recall resolves completed restoration by saved GUID");
        var cache=Save(unique);var dormant=cache.DeepClone();Hook("ReturningToPool","Prefix",unique);
        Check(!State(owner).HasSelection&&JToken.DeepEquals(cache,dormant),"Deletion clears instance ownership without modifying native dormant cached state");
        for(int cycle=0;cycle<2;cycle++) {
            var recalled=Car();recalled.uniqueCar=true;Hook("LoadingCarState","Postfix",recalled,cache);
            var recalledOwner=recalled.GetComponent<ConventionalSpawn>();var routine=recalledOwner.Started.Last().Routine;routine.MoveNext();routine.MoveNext();
            cache=Save(recalled);
            Check(State(recalledOwner).PendingId==null&&(int)cache[ConventionalArrangementState.SaveKey]["arrangement"]==34,"Same-GUID unique cache/load cycle "+cycle);
        }
        var unknown=new JObject{["version"]=99,["arrangement"]=999,["extra"]="retain"};
        Hook("LoadingCarState","Postfix",unique,new JObject{[ConventionalArrangementState.SaveKey]=unknown});
        Check(JToken.DeepEquals(Save(unique)[ConventionalArrangementState.SaveKey],unknown),"Unique future arrangement payload retained verbatim");
        var cleanup=Car();ConventionalSpawn.RecordApplied(cleanup,34);var gear=cleanup.gameObject.AddComponent<WheelRearranger>();cleanup.uniqueCar=true;
        Hook("ReturningToPool","Prefix",cleanup);Check(gear.Reset==1,"Flag change cannot disable existing running-gear cleanup");
        DV.LocoRestoration.LocoRestorationController.allLocoRestorationControllers.Clear();
        RecordlessDemonstratorChecks();
    }
}
