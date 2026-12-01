using System;
using System.IO;
using UnityEngine;
using RearrangedS282;

// Actual ReadableRetargetMesh executes against file/exporter/importer doubles.
// Geometry normalization is covered by the existing exact-export linkage fixture.
namespace UnityEngine
{
    internal class Object { public static void Destroy(object value) { } }
    internal sealed class Mesh { public string name; public bool isReadable=true; public int vertexCount=3,normalized; }
}
namespace Dummiesman
{
    internal sealed class OBJLoader
    {
        internal static bool Invalid;
        public Mesh Load(string path)=>new Mesh{name=Path.GetFileNameWithoutExtension(path),vertexCount=Invalid?0:3};
    }
}
namespace RearrangedS282
{
    internal partial class MeshFinder
    {
        internal static string exportPathFull;
        internal int exports;
        private void generateMeshFromGameFiles(string name){exports++;File.WriteAllText(Path.Combine(exportPathFull,name+".obj"),"fixture export");}
        internal static void NormalizeLinkageImport(Mesh mesh){mesh.normalized++;}
    }
}
internal static class ExportCacheProbe
{
    static int checks;
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    static void Main(string[] args)
    {
        MeshFinder.exportPathFull=args[0];Directory.CreateDirectory(args[0]);
        const string name="s282_mech_cutoff_rod";
        string path=Path.Combine(args[0],name+".obj");File.WriteAllText(path,"prior-session export");
        var owner=new MeshFinder();var native=new Mesh{name=name+" Instance"};
        var first=owner.ReadableRetargetMesh(native);
        Check(owner.exports==1&&first.normalized==1,"First rod use refreshes a prior-session export and normalizes once");
        first.vertexCount=123;
        var second=owner.ReadableRetargetMesh(new Mesh{name=name+"(Clone)"});
        Check(owner.exports==1&&!ReferenceEquals(first,second)&&second.vertexCount==3&&second.normalized==1,"Same normalized source reuses export but returns an independent owned mesh");
        File.Delete(path);owner.ReadableRetargetMesh(native);
        Check(owner.exports==2,"Deleted export is regenerated");
        owner=new MeshFinder();owner.ReadableRetargetMesh(native);
        Check(owner.exports==1,"New owner refreshes native rod export");
        owner=new MeshFinder();Dummiesman.OBJLoader.Invalid=true;
        bool rejected=false;try{owner.ReadableRetargetMesh(native);}catch(InvalidOperationException){rejected=true;}
        Dummiesman.OBJLoader.Invalid=false;owner.ReadableRetargetMesh(native);
        Check(rejected&&owner.exports==2,"Invalid import is never marked reusable");
        bool unsupported=false;try{owner.ReadableRetargetMesh(new Mesh{name="unsupported"});}catch(InvalidOperationException){unsupported=true;}
        Check(unsupported&&owner.exports==2,"Unsupported names never reach exporter");
        Console.WriteLine("PASS "+checks+" actual export-cache checks; repeated valid rod requests launch 1 exporter instead of 2");
    }
}
