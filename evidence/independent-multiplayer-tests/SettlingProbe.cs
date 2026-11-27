using System;
using System.Reflection;
using LocoSim.Implementations;
using RearrangedS282;
using UnityEngine;

internal static class SettlingProbe
{
    static int checks;
    static void Check(bool value,string message)
    { if(!value)throw new Exception(message); checks++; }
    static void Main()
    {
        foreach(float radius in new[]{.505f,.712f,1.1f})
        {
            var go=new GameObject();var car=go.AddComponent<TrainCar>();
            car.SimController.drivingForce.wheelRadius=radius;
            var owner=go.AddComponent<IndependentDrive>();
            var flow=new SimulationFlow(IndependentDriveReplication.AppendDefinitions(go,Array.Empty<LocoSim.Definitions.SimComponentDefinition>()));
            IndependentDrive.Definition Definition(int index)=>new IndependentDrive.Definition {
                Engine=new ReciprocatingSteamEngine("engine"+index),Contacts=index==0?new[]{2,0}:new[]{0,2},
                Animators=new[]{new GameObject().AddComponent<Animator>(),new GameObject().AddComponent<Animator>()}
            };
            owner.Initialize(car,new ArticulatedSimulation{Flow=flow},new[]{Definition(0),Definition(1)});
            NativeSlipRuntimeState.Latest.Complete();
            var groups=(Array)typeof(IndependentDrive).GetField("groups",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);
            void Speed(int index,float speed)
            {var group=groups.GetValue(index);group.GetType().GetField("Rpm",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(group,speed*60f/(2f*Mathf.PI*radius));}
            foreach(float speed in new[]{.009f,-.009f})
            {
                Speed(0,speed);Speed(1,-speed);
                Check(owner.Settled,"Native-accepted resting motion must permit conversion at radius "+radius+", speed "+speed);
            }
            Speed(0,.011f);Speed(1,0);
            Check(!owner.Settled,"Moving front engine must refuse conversion");
            Speed(0,0);Speed(1,-.011f);
            Check(!owner.Settled,"Moving rear engine must refuse conversion");
            Speed(1,float.NaN);Check(!owner.Settled,"Invalid engine RPM must refuse conversion");
            Speed(1,0);
            var outputs=(Array)typeof(NativeSlipRuntimeState).GetField("outputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(NativeSlipRuntimeState.Latest);
            var output=outputs.GetValue(1);output.GetType().GetField("wheelslip",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(output,.01f);outputs.SetValue(output,1);
            Check(!owner.Settled,"Native slip must still refuse conversion at zero RPM");
            owner.Release();Check(owner.Settled,"Released engine ownership must not block conversion");
        }
        Console.WriteLine("PASS "+checks+" independent conversion settling checks (API substitutes; no gameplay)");
    }
}
