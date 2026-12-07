using System;using System.IO;using System.Linq;using System.Text.Json;using UnityEngine;using RearrangedS282;
internal static class Program {
 static int checks;static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static void Main(string[] args){var owner=new WheelRearranger();var v=owner.Inspect(true,true);var older=owner.Inspect(true,false);var truckless=owner.Inspect(false,false);
 Console.WriteLine($"measured {v.Radius} prior {older.Radius} truckless {truckless.Radius}");
 Check(v.Scale>.7f&&v.Scale<1f,"Practical compact-engine scale");Check(2*v.Radius>1.1f&&2*v.Radius<1.4f,"Drivers retain useful diameter");
 Check(Math.Abs(.712f*older.Scale-.599606f)<.0001f,"Measured native inputs reproduce prior live triplex radius");
 Check(Math.Abs(.712f*truckless.Scale-.6477137f)<.0001f,"Measured native inputs reproduce prior live truckless radius");
 float radius=.7121296f,first=8.0018787f,main=6.3025618f,casingRear=9.49f-.595789015f;
 for(int e=0;e<3;e++){
  float a=v.Offsets[e]+v.Scale*first,b=v.Offsets[e]+v.Scale*main;
  Check(a-b>2*v.Radius+.15f,"Coupled driver rims clear each other");
  Check(v.Scale*(casingRear-v.Shorten)-v.Scale*(first+radius)>.05f,"Front driver clears shortened cylinder rear face");
  Check(Math.Abs(v.Cylinders(e).MultiplyPoint3x4(new Vector3(0,0,10.085789f)).z-v.CylinderFronts[e])<.0001f,"Retarget cylinder map matches layout front");
  Check(a>b,"Driver order retained");
  if(e<2)Check(b-v.Radius-v.CylinderFronts[e+1]>.075f,"Separate engines leave clearance");
 }
 Check(v.FrontPinZ>v.MiddlePinZ,"Native articulation pins ordered");
 // Single-driver engines (2-2-2-2-2, 0-2-2-2-0): guide rear plate, crosshead and cylinder. Native metres from the
 // driver axle: guide rear 7.071+.065 and plate face 7.212+.065; main rod 1.6, crank .335355, wrist pin to crosshead
 // rear .269 / front .261 / piston tip 1.401; brake link front below the guide's lower arm .793; Franklin cylinder 8.931..10.086.
 foreach(var single in new[]{owner.Inspect(true,false),truckless}){
  for(int e=0;e<3;e++){
   float shorten=single.ShortenFor(e),rod=1.6f-single.CrossheadShortenFor(e);
   float bars=7.071f+.065f-shorten+single.GuideForwardFor(e)-main,plate=bars+.031f,face=bars+.141f;
   Check(bars>radius+.03f,"Guide bar ends clear the driver tyre");
   Check(plate>.793f,"Guide plate clears the brake link");
   Check(rod-.335355f-.269f>face,"Crosshead stops ahead of the guide plate at back dead centre");
   Check(rod+.335355f+.261f<8.931f-shorten-main,"Crosshead stops short of the cylinder at front dead centre");
   Check(rod+.335355f+1.401f<10.086f-shorten-main,"Piston tip stays inside the cylinder");
   Check(rod-.335355f+1.401f>8.931f-shorten-main,"Piston rod stays in the cylinder at back dead centre");
  }
 }
 Check(v.GuideForwardFor(0)==0f&&v.CrossheadShortenFor(0)==v.ShortenFor(0),"Coupled compact triplex keeps its guides");
 var report=new{passed=true,checks,driverDiameterM=2*v.Radius,cylinderFronts=v.CylinderFronts,mainDrivers=v.Drivers,scale=v.Scale,limitations="Actual extracted layout calculation with managed transform math. Native fixture values reproduce earlier live radii. Does not render rods, run Unity constraints or prove all mesh clearances."};
 File.WriteAllText(args[0],JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine(JsonSerializer.Serialize(report));
 }
}
