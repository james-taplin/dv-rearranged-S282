using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using RearrangedS282;
internal static class Fleet303
{
    static bool Accept(int id,JObject row){try{Stage2RuntimeChecks.ValidateBodyPhysics(id,row);return true;}catch(InvalidOperationException){return false;}}
    static JObject Good(int id)=>new JObject{
        ["arrangementId"]=id,["massEnabled"]=true,["massArrangement"]=id,["dryMassKg"]=110000f,["geometryDeltaKg"]=-1000f,["ratedMassKg"]=123000f,
        ["physicalRecipe"]=BodyPhysicsProfile.NeedsBody(id),["presentationComplete"]=true,["deltaM"]=BodyPhysicsProfile.Delta(id),["pilotM"]=BodyPhysicsProfile.PilotOffset(id),
        ["boiler"]=new JObject{["stockDiameterM"]=1.7f,["stockLengthM"]=8.8f,["capacityMultiplier"]=.85f,["diameterM"]=id==36?1.3f:1.7f,["lengthM"]=8.8f+BodyPhysicsProfile.Delta(id),["volumeLitres"]=BodyPhysicsProfile.VolumeLitres(id==36?1.3f:1.7f,8.8f+BodyPhysicsProfile.Delta(id),.85f)},
        ["superSingle"]=id==36,["singleMotions"]=id==36?2:0,["singleRenderers"]=id==36?20:0,["driverDiameterM"]=2f*StirlingLayout.DriverRadius};
    internal static void Run(Action<bool,string> check)
    {
        // Exhaust all eligibility patterns for up to four loaded locomotives.
        // Candidate ordering must never hide a valid distinct pair.
        for(int n=0;n<=4;n++)for(int a=0;a<(1<<n);a++)for(int b=0;b<(1<<n);b++)
        {
            var subjects=Enumerable.Range(0,n).Select(i=>(a&(1<<i))!=0).ToArray();
            var controls=Enumerable.Range(0,n).Select(i=>(b&(1<<i))!=0).ToArray();
            var pair=Stage2RuntimeChecks.SelectStructuralPair(subjects,controls);
            bool exists=Enumerable.Range(0,n).Any(i=>subjects[i]&&Enumerable.Range(0,n).Any(j=>j!=i&&controls[j]));
            check((pair.Subject>=0)==exists,"Pair selection finds every available distinct pair");
            if(exists)check(pair.Subject!=pair.Control&&subjects[pair.Subject]&&controls[pair.Control],"Selected pair respects eligibility");
        }
        check(WheelArrangement.WheelArrangementNames[36]=="2-2-2 Super Single","Public name retains existing ID36");
        foreach(int id in Enumerable.Range(0,51))
        {
            check(Accept(id,Good(id)),"Fleet body profile accepted "+id);
            var layout=WheelArrangement.LocomotiveWheels(id);
            var mechanics=new JObject{["axles"]=layout.Sum()/2,["entityAxles"]=layout.Sum()/2,
                ["powered"]=layout.Skip(1).Take(layout.Length-2).Sum()/2,["poweredPort"]=layout.Skip(1).Take(layout.Length-2).Sum()/2,
                ["articulated"]=WheelArrangement.IsArticulatedId(id),["quartering"]=new JObject{["passed"]=true},
                ["rearDriverFollowers"]=new JObject{["passed"]=true},["physicsCalibration"]=new JObject{["dimensionsConsistent"]=true},
                ["tractionEnabled"]=id!=33,["engineBrakingReaderBound"]=id!=33};
            bool Mechanics(JObject value){try{Stage2RuntimeChecks.ValidateSelectedMechanics(id,value);return true;}catch(InvalidOperationException){return false;}}
            check(Mechanics(mechanics),"Selected mechanics valid "+id);
            foreach(string key in new[]{"axles","entityAxles","powered","poweredPort","articulated","quartering","rearDriverFollowers","physicsCalibration"})
            {var broken=(JObject)mechanics.DeepClone();broken.Remove(key);check(!Mechanics(broken),"Missing mechanics rejected "+key);}
            foreach(string key in new[]{"axles","entityAxles","powered","poweredPort"})
            {var broken=(JObject)mechanics.DeepClone();broken[key]=(int)broken[key]+1;check(!Mechanics(broken),"Wrong mechanics rejected "+key);}
            foreach(string key in new[]{"quartering","rearDriverFollowers","physicsCalibration"})
            {var broken=(JObject)mechanics.DeepClone();broken[key][key=="physicsCalibration"?"dimensionsConsistent":"passed"]=false;check(!Mechanics(broken),"Failed mechanics rejected "+key);}

            foreach(string field in new[]{"arrangementId","massEnabled","massArrangement","dryMassKg","ratedMassKg","geometryDeltaKg","deltaM","pilotM","physicalRecipe","boiler","superSingle","singleMotions"})
            {var row=Good(id);row.Remove(field);check(!Accept(id,row),"Missing fleet evidence rejected "+field);}
            foreach(string field in new[]{"diameterM","lengthM","volumeLitres"})
            {var row=Good(id);row["boiler"][field]=(float)row["boiler"][field]+1;check(!Accept(id,row),"Wrong native boiler cache rejected "+field);}
            foreach(float bad in new[]{float.NaN,float.PositiveInfinity,-1f})
            {var row=Good(id);row["dryMassKg"]=bad;check(!Accept(id,row),"Nonfinite/negative mass rejected");}
            foreach(bool tender in new[]{false,true})
            {
                if(tender&&!PoweredTenderPolicy.Supports(id))continue;
                var wheels=WheelArrangement.LocomotiveWheels(id);var engines=wheels.Skip(1).Take(wheels.Length-2).Where(n=>n>0).Select(n=>n/2).ToList();
                if(tender)engines.Add(4);
                var sites=new List<BigEndOilingPlan.BigEnd>();
                foreach(bool left in new[]{true,false})for(int group=0;group<engines.Count;group++)
                {
                    for(int axle=0;axle<engines[group];axle++)sites.Add(new BigEndOilingPlan.BigEnd(left,-group*10-axle,group==0&&axle==0));
                    sites.Add(new BigEndOilingPlan.BigEnd(left,-group*10,group==0,true));
                }
                var plan=BigEndOilingPlan.Allocate(sites,out int dropped);
                check(dropped==0,"Catalogue bearings and crossheads all fit "+id+" tender="+tender);
                check(plan.Where(i=>i>=0).Distinct().Count()==plan.Count(i=>i>=0),"Unique circuit for each added cup");
                check(plan.Count(i=>i>=0)+sites.Count(s=>s.NativeCup)==2*(engines.Sum()+engines.Count),"Exact cup count, both sides");
                check(plan.All(i=>i<BigEndOilingPlan.TotalPoints),"Circuit capacity is respected");
            }
        }
        foreach(bool left in new[]{true,false})for(int slot=0;slot<9;slot++)
        {int old=slot<7?6+(left?0:7)+slot:20+(left?0:2)+slot-7;check(BigEndOilingPlan.PointIndex(left,slot)==old,"Shipped cup save indices are preserved");}
        var missing=Good(36);missing.Remove("singleRenderers");check(!Accept(36,missing),"Missing Single renderer evidence rejected");
    }
}
