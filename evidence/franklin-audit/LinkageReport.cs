using System;
using System.Collections.Generic;
using System.Linq;
using DV.Wheels;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using UnityEngine;

internal static class LinkageReportFixture
{
    internal static int Run()
    {
        int checks=0;
        void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
        bool Valid(JArray rows,int count,int[] wheels)=>rows.Count==count && rows.All(r=>
            new[]{"enabled","mesh","detailLod"}.All(f=>(bool)r["mainRod"][f]) &&
            new[]{"boneActive","mesh","detailHidden","coarseHidden","connectingRodHidden"}.All(f=>(bool)r["unusedEccentric"][f]) &&
            r["driverPins"] is JArray pins && pins.Count==wheels.Length &&
            pins.Select(p=>(int)p["wheel"]).OrderBy(n=>n).SequenceEqual(wheels) &&
            pins.All(p=>new[]{"enabled","mesh","detailLod"}.All(f=>(bool)p[f])));
        Transform Child(Transform parent,string name){var go=new GameObject(name);go.transform.SetParent(parent);return go.transform;}
        foreach(int id in new[]{31,32,38,40,47}) foreach(bool tender in new[]{false,true})
        {
            var car=new GameObject("car");var rotation=car.Add<PoweredWheelRotationViaAnimation>();
            var native=new RuntimeAnimatorController{State=DriveQuartering.NativeState};
            Animator Drive(string name,RuntimeAnimatorController controller){var t=Child(car.transform,name);var a=t.gameObject.Add<Animator>();a.runtimeAnimatorController=controller;return a;}
            var left=Drive("front left",native);var right=Drive("front right",native);
            rotation.animatorSetups=new[]{new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair{animator=left,startTimeOffset=.75f},new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair{animator=right,startTimeOffset=0f}};
            var owner=new WheelRearranger(car,left,right);
            int count=id==31||id==32?4:6;
            int[] wheels=id==38||id==40?new[]{2}:new[]{1,2};
            bool ValidRows()=>Valid(owner.FranklinLinkageReport(),count,wheels);
            var franklin=id==32?AssetBundleLoader.FranklinBAnimCtrl4444:AssetBundleLoader.FranklinBAnimCtrl;
            left.runtimeAnimatorController=right.runtimeAnimatorController=franklin;
            var drives=new List<Animator>{left,right};
            while(drives.Count<count)drives.Add(Drive("engine "+drives.Count,franklin));
            var all=drives.ToList();
            if(tender){all.Add(Drive("native tender left",native));all.Add(Drive("native tender right",native));}
            rotation.animatorSetups=all.Select((a,i)=>new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair{animator=a,startTimeOffset=i%2==0?.75f:0f}).ToArray();
            owner.Arrangement(id);
            var renderers=new List<MeshRenderer>();
            var mains=new List<MeshRenderer>();var sources=new List<MeshRenderer>();var units=new List<FranklinUnitPresentation>();var cranks=new List<MeshRenderer>();var coarses=new List<MeshRenderer>();var actualPins=new List<MeshRenderer>();
            MeshRenderer MeshPart(Transform parent,string name){var t=Child(parent,name);t.gameObject.Add<MeshFilter>().sharedMesh=new Mesh();var renderer=t.gameObject.Add<MeshRenderer>();renderers.Add(renderer);return renderer;}
            foreach(var drive in drives)
            {
                var rod=Child(drive.transform,"s282_mech_wheels_connect");
                var source=MeshPart(rod,"s282_mech_push_rod_to_connect");source.GetComponent<MeshFilter>().sharedMesh=null;sources.Add(source);
                var unit=drive.gameObject.Add<FranklinUnitPresentation>();units.Add(unit);
                var root=Child(drive.transform,"[Franklin main rod root]");var shown=MeshPart(root,"[Franklin connecting rod]");
                unit.DiagnosticMainRod=shown.transform;mains.Add(shown);
                var crankPart=MeshPart(rod,"s282_mech_connect_to_cutoff_base");crankPart.enabled=false;cranks.Add(crankPart);
                var coarsePart=MeshPart(crankPart.transform,"s282_mech_connect_to_cutoff_base_LOD1");coarsePart.enabled=false;coarses.Add(coarsePart);
                Child(crankPart.transform,"s282_mech_connect_to_cutoff_rod").gameObject.SetActive(false);
                foreach(int wheel in wheels)actualPins.Add(MeshPart(drive.transform,"[Rearranged native driver pin] wheel "+wheel));
            }
            var lod=car.Add<LODGroup>();lod.SetLODs(new[]{new LOD(renderers.ToArray())});
            Check(ValidRows(),"Owned replacement rods/real driver pins and hidden unused eccentrics accepted, native tender excluded");
            var registered=rotation.animatorSetups;
            GroupCrankAnimation.Leases[rotation]=registered;
            rotation.animatorSetups=Array.Empty<PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair>();
            Check(ValidRows(),"Phase-owned Franklin mechanisms remain in the diagnostic inventory");
            GroupCrankAnimation.Leases.Remove(rotation);rotation.animatorSetups=registered;
            var main=mains[0];var crank=cranks[0];var coarse=coarses[0];var actualPin=actualPins[0];
            main.enabled=false;Check(!ValidRows(),"Hidden main rod rejected");main.enabled=true;
            crank.enabled=true;Check(!ValidRows(),"Visible unused eccentric rejected");crank.enabled=false;
            var crankFilter=crank.GetComponent<MeshFilter>();var crankMesh=crankFilter.sharedMesh;
            crankFilter.sharedMesh=null;Check(!ValidRows(),"Unused eccentric source mesh retained");crankFilter.sharedMesh=crankMesh;
            crank.gameObject.SetActive(false);Check(!ValidRows(),"Inactive eccentric animation bone rejected");crank.gameObject.SetActive(true);
            coarse.enabled=true;Check(!ValidRows(),"Visible coarse eccentric rejected");
            coarse.gameObject.SetActive(false);Check(ValidRows(),"Inactive coarse eccentric cannot render");coarse.enabled=false;coarse.gameObject.SetActive(true);
            var unusedRod=crank.transform.Find("s282_mech_connect_to_cutoff_rod");unusedRod.gameObject.SetActive(true);Check(!ValidRows(),"Unused Walschaerts connecting rod remains hidden");unusedRod.gameObject.SetActive(false);
            actualPin.enabled=false;Check(!ValidRows(),"Hidden actual driver pin rejected");actualPin.enabled=true;
            var pinFilter=actualPin.GetComponent<MeshFilter>();var pinMesh=pinFilter.sharedMesh;pinFilter.sharedMesh=null;Check(!ValidRows(),"Missing actual driver pin mesh rejected");pinFilter.sharedMesh=pinMesh;
            actualPin.gameObject.SetActive(false);Check(!ValidRows(),"Missing active driver pin rejected");actualPin.gameObject.SetActive(true);
            var duplicate=MeshPart(drives[0].transform,actualPin.name);Check(!ValidRows(),"Duplicate active real driver pin rejected");duplicate.gameObject.SetActive(false);
            lod.SetLODs(new[]{new LOD(renderers.Where(r=>r!=actualPin).ToArray())});Check(!ValidRows(),"Actual driver pin outside detail LOD rejected");
            lod.SetLODs(new[]{new LOD(renderers.Where(r=>r!=main).ToArray())});Check(!ValidRows(),"Main outside detail LOD rejected");
            lod.SetLODs(new[]{new LOD(renderers.ToArray())});
            var mainFilter=main.GetComponent<MeshFilter>();var mainMesh=mainFilter.sharedMesh;mainFilter.sharedMesh=null;
            Check(!ValidRows(),"Missing replacement rod mesh rejected");mainFilter.sharedMesh=mainMesh;
            main.gameObject.SetActive(false);Check(!ValidRows(),"Inactive replacement rod rejected");main.gameObject.SetActive(true);
            units[0].enabled=false;Check(!ValidRows(),"Inactive presentation owner rejected");units[0].enabled=true;
            units[0].DiagnosticMainRod=null;Check(!ValidRows(),"Missing owned replacement rejected");
            sources[0].GetComponent<MeshFilter>().sharedMesh=new Mesh();
            Check(!ValidRows(),"Visible legacy source cannot conceal a missing owned rod");
            sources[0].GetComponent<MeshFilter>().sharedMesh=null;units[0].DiagnosticMainRod=main.transform;
            var old=drives[0].gameObject.Add<FranklinUnitPresentation>();old.enabled=false;
            Check(ValidRows(),"Inactive deferred owner does not hide current replacement");
            old.enabled=true;old.DiagnosticMainRod=main.transform;Check(!ValidRows(),"Duplicate active owners rejected");old.enabled=false;
            foreach(int ordinary in new[]{10,34,37,41,42,43,45,46,50}){owner.Arrangement(ordinary);Check(owner.FranklinLinkageReport().Count==0,"Other arrangements do not acquire Franklin requirements");}
        }
        return checks;
    }
}
