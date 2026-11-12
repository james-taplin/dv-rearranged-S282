#if ACTUAL_CORE
using System;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Newtonsoft.Json.Linq;

// Fixture adapter only: run the same native tests against the built DLL's
// internal type, without compiling another copy of its implementation.
internal sealed class ActualDimensionsAdapter
{
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private static readonly Type Type=LoadType();
    private static Type LoadType()
    {
        string directory=Path.GetDirectoryName(typeof(ActualDimensionsAdapter).Assembly.Location);
        // The core is outside the probe's load-from directory. Reproduce UMM's
        // preloaded Harmony assembly before resolving that core's dependencies.
        Assembly.LoadFrom(Path.Combine(directory,"0Harmony.dll"));
        return Assembly.LoadFrom((string)JObject.Parse(File.ReadAllText(Path.Combine(directory,"native-config.json")))["core"])
            .GetType("RearrangedS282.BodyLengthDimensions",true);
    }
    readonly object target;
    internal ActualDimensionsAdapter(TrainCar car)
    {
        try { target=Activator.CreateInstance(Type,Instance,null,new object[]{car},null); }
        catch(TargetInvocationException ex){ExceptionDispatchInfo.Capture(ex.InnerException).Throw();throw;}
    }
    private static object Call(object owner,string name,params object[] args)
    {
        try{return Type.GetMethod(name,owner==null?Static:Instance).Invoke(owner,args);}
        catch(TargetInvocationException ex){ExceptionDispatchInfo.Capture(ex.InnerException).Throw();throw;}
    }
    internal static bool IsUncoupled(TrainCar car)=>(bool)Call(null,"IsUncoupled",car);
    internal bool Changed=>(bool)Type.GetProperty("Changed",Instance).GetValue(target);
    internal void Publish(float delta)=>Call(target,"Publish",delta);
    internal void Apply(float delta,Action edit,Action rollback)=>Call(target,"Apply",delta,edit,rollback);
    internal void RestoreGeometry(Action edit,Action rollback)=>Call(target,"RestoreGeometry",edit,rollback);
    internal void Restore()=>Call(target,"Restore");
}
#endif
