using System;using System.Collections;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.Serialization;using HarmonyLib;using LocoSim.Definitions;using LocoSim.Implementations;
// The real installed Realistic Chuffs DLL, asked for each engine's chest through its own call chain, with our patch on it.
public static class Link{
 const BindingFlags F=(BindingFlags)60;static StreamWriter log;static int good,bad;static Assembly core=typeof(RearrangedS282.Main).Assembly;
 static void Check(bool ok,string s){if(ok)good++;else bad++;log.WriteLine((ok?"ok   ":"FAIL ")+s);}
 static Type T(string n)=>core.GetType("RearrangedS282."+n,true);
 static void Set(object o,string n,object v){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,F|BindingFlags.DeclaredOnly)??t.GetField("<"+n+">k__BackingField",F|BindingFlags.DeclaredOnly);if(f!=null){f.SetValue(o,v);return;}}throw new MissingFieldException(n);}
 static object New(Type t)=>FormatterServices.GetUninitializedObject(t);
 static ReciprocatingSteamEngine Engine(Type t,float bar){var e=(ReciprocatingSteamEngine)New(t);var p=new Port("x",new PortDefinition(PortType.READONLY_OUT,PortValueType.PRESSURE,"P"));p.Value=bar;Set(e,"steamChestPressureReadOut",p);return e;}
 public static IEnumerator Run(string root){log=new StreamWriter(Path.Combine(root,"out.txt")){AutoFlush=true};try{Go();}catch(Exception x){bad++;log.WriteLine("FAIL "+x);}log.WriteLine("RESULT "+good+" ok, "+bad+" failed");yield return null;}
 static void Go(){
  T("Main").GetProperty("Logger").SetValue(null,new UnityModManagerNet.UnityModManager.ModEntry.ModLogger("Link"));
  const string M="B:/SteamLibrary/steamapps/common/Derail Valley/Mods/RealisticChuffs/";Assembly.LoadFrom(M+"RealisticChuffs.Core.dll");var rc=Assembly.LoadFrom(M+"RealisticChuffs.dll");
  var host=New(rc.GetType("RealisticChuffs.StockChuffHost",true));var chest=host.GetType().GetMethod("Chest",F);Set(host,"clientFrame",UnityEngine.Time.frameCount);
  float Ask(object e)=>(float)chest.Invoke(host,new[]{e});
  var circuit=New(T("CompoundSteamCircuit"));var main=Engine(T("CompoundMainEngine"),4);Set(main,"Circuit",circuit);
  var hp=Engine(T("ArticulatedRearEngine"),14);var ten=Engine(T("ArticulatedRearEngine"),3.8f);Set(hp,"Compound",circuit);Set(ten,"Compound",circuit);Set(ten,"TenderMode",true);Set(circuit,"hp",hp);Set(circuit,"tender",ten);Set(circuit,"main",main);
  var stock=Engine(typeof(ReciprocatingSteamEngine),12);
  Set(circuit,"Active",true);Set(circuit,"Arrangement",43);Check(Ask(hp)==14f,"before our patch the HP engine sounds at boiler pressure: "+Ask(hp));
  T("RealisticChuffsCompatibility").GetMethod("Register",F).Invoke(null,new object[]{new Harmony("link")});
  bool Near(float a,float b)=>Math.Abs(a-b)<.01f;
  Check(Ask(hp)==1f,"Erie HP silent: "+Ask(hp));Check(Near(Ask(main),9.6f),"Erie front LP: "+Ask(main));Check(Near(Ask(ten),9.12f),"Erie tender LP: "+Ask(ten));
  Set(circuit,"Arrangement",37);Check(Ask(hp)==1f&&Near(Ask(main),9.6f),"Mallet: HP silent, LP sounds");
  main.steamChestPressureReadOut.Value=1;Check(Ask(main)==1f,"LP at atmospheric: silent");main.steamChestPressureReadOut.Value=4;
  Set(circuit,"Active",false);Check(Ask(main)==4f&&Ask(hp)==14f,"simple engines untouched");Check(Ask(stock)==12f,"other locomotives untouched");
  Set(main,"Turbine",New(T("TurbineDrive")));Check(Ask(main)==1f,"turbine: no piston beat");}
}
