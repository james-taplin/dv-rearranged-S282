using Dummiesman;
using MeshXtensions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Component = UnityEngine.Component;

namespace RearrangedS282
{
	internal class MeshFinder
	{

		private static MeshFinder _instance;
		public static MeshFinder Instance
		{
			get { return _instance ??= new MeshFinder(); }
		}
		private static readonly MeshExportPaths exportPaths = new MeshExportPaths(Main.ModPath, UnityEngine.Application.dataPath);
		private static string assetStudioPath => exportPaths.ToolDirectory;
		private static string exportPathFull => exportPaths.ExportDirectory;
		private static readonly String sideRodMeshName = "s282_mech_wheels_connect";
		// Only trust rod exports made in this process: a new game session must
		// refresh them from its own native resources before reusing them.
		private readonly HashSet<string> retargetExports = new HashSet<string>(StringComparer.Ordinal);
#if B99_ALL_STANDARD
        private readonly Dictionary<string,Mesh> bodyExports=new Dictionary<string,Mesh>(StringComparer.Ordinal);
        internal Mesh ReadableBodyMesh(Mesh mesh)
        {
            if(mesh==null)throw new ArgumentNullException(nameof(mesh));
            if(mesh.isReadable)return mesh;
            string name=mesh.name.Replace(" Instance","").Replace("(Clone)","").Trim();
            if(name!="s060_hatch_water_tank"&&name!="s060_body"&&name!="s060_buffer_stems"&&name!="bogie2_LOD0"&&name!="s282_body_player_collider"&&name!="s282_body_item_collider"&&
                name!="s282_locomotive_body_LOD2"&&name!="s282_locomotive_body_LOD3"&&
                name!="s282_wheels_front_support"&&name!="s282_wheels_front_support_LOD1"&&
                // Native unsplit Super Single fittings are GPU-only in game.
                // Reuse the exact native exporter, as for the body contacts.
                name!="s282_bell_hammer"&&name!="s282_locomotive_smokebox_door"&&
                name!="s282_locomotive_smokebox_door_LOD1"&&name!="s282_headlight_glass")
                throw new InvalidOperationException("Unmeasured unreadable body mesh: "+name);
            if(bodyExports.TryGetValue(name,out var cached))return cached;
            generateMeshFromGameFiles(name);
            var readable=LoadExport(Path.Combine(exportPathFull,name+".obj"),mesh,"Native body export "+name);
            // Every vertex of the two player/item contact exports is referenced, so their
            // bounds must equal the native mesh's (measured 30 Nov 2026).
            if(name=="s282_body_player_collider"||name=="s282_body_item_collider")
            {
                var a=readable.bounds;var b=mesh.bounds;
                if((a.center-b.center).magnitude>.01f||(a.size-b.size).magnitude>.01f)
                {UnityEngine.Object.Destroy(readable);throw new InvalidOperationException("Native body export "+name+" bounds "+a+" differ from the game mesh "+b+".");}
            }
            readable.name=name;
            UnityEngine.Object.DontDestroyOnLoad(readable);bodyExports.Add(name,readable);return readable;
        }

        // Load one AssetStudio OBJ as a readable copy of a GPU-only mesh, or refuse it.
        private static Mesh LoadExport(string path,Mesh mesh,string label)
        {
            var readable=File.Exists(path)?new OBJLoader().Load(path):null;
            if(readable==null||!readable.isReadable||readable.vertexCount==0)
                throw new InvalidOperationException(label+" is unavailable.");
            // The exporter writes one OBJ triangle per native triangle. Index counts and
            // bounds remain available on the GPU-only native mesh, so a truncated or
            // foreign export is refused here instead of becoming a partial collider.
            long nativeIndices=0,exportIndices=0;
            for(int s=0;s<mesh.subMeshCount;s++)nativeIndices+=mesh.GetIndexCount(s);
            for(int s=0;s<readable.subMeshCount;s++)exportIndices+=readable.GetIndexCount(s);
            if(exportIndices!=nativeIndices)
            {UnityEngine.Object.Destroy(readable);throw new InvalidOperationException(label+" has "+exportIndices/3+" triangles; the game mesh has "+nativeIndices/3+".");}
            // Restore AssetStudio's X reflection while retaining imported hard
            // edge normals and UVs. Never change the production Read/Write flag.
            var vv=readable.vertices;for(int i=0;i<vv.Length;i++)vv[i].x=-vv[i].x;readable.vertices=vv;
            var nn=readable.normals;for(int i=0;i<nn.Length;i++)nn[i].x=-nn[i].x;readable.normals=nn;
            for(int s=0;s<readable.subMeshCount;s++)
            {var tt=readable.GetTriangles(s);for(int i=0;i<tt.Length;i+=3){int t=tt[i];tt[i]=tt[i+2];tt[i+2]=t;}readable.SetTriangles(tt,s);}
            readable.RecalculateTangents();readable.RecalculateBounds();
            return readable;
        }

        // Other mods' meshes (Car Changer lamp kits: S282 Extra Lamps ships its own 294-triangle
        // s282_headlight_glass in S282ExtraLamps/change_bundle) are GPU-only too. Read the game's own
        // mesh when it is that, else the installed <mod>/change_bundle whose export matches this mesh's
        // index count, submeshes and bounds. Once per mesh per session; a miss is remembered.
        private readonly Dictionary<Mesh,Mesh> addOnExports=new Dictionary<Mesh,Mesh>();
        internal Mesh ReadableAddOnMesh(Mesh mesh)
        {
            if(mesh==null)throw new ArgumentNullException(nameof(mesh));
            if(mesh.isReadable)return mesh;
            string name=mesh.name.Replace(" Instance","").Replace("(Clone)","").Trim();
            if(addOnExports.TryGetValue(mesh,out var known))
                return known!=null?known:throw new InvalidOperationException("No installed mesh source matches "+name+".");
            var refusals=new List<string>();
            try
            {
                var native=ReadableBodyMesh(mesh);
                addOnExports.Add(mesh,native);return native;
            }
            catch(Exception error) when(error is InvalidOperationException||error is IOException){refusals.Add(error.Message);}
            if(name.Length!=0&&name.All(c=>char.IsLetterOrDigit(c)||c=='_')&&Directory.Exists(exportPaths.ModsDirectory))
                foreach(var bundle in Directory.GetDirectories(exportPaths.ModsDirectory).OrderBy(d=>d,StringComparer.OrdinalIgnoreCase)
                    .Select(d=>Path.Combine(d,"change_bundle")).Where(File.Exists))
                {
                    string mod=Path.GetFileName(Path.GetDirectoryName(bundle));
                    string folder=Path.Combine(exportPathFull,"add-ons",mod,name);
                    Mesh readable=null;
                    try
                    {
                        if(Directory.Exists(folder))Directory.Delete(folder,true);
                        runExporter(exportPaths.CreateStartInfo(name,bundle,folder));
                        // Bundle exports are grouped by container path (assets/carchanger/<kit>/name.obj).
                        var found=Directory.Exists(folder)?Directory.GetFiles(folder,name+".obj",SearchOption.AllDirectories):new string[0];
                        if(found.Length!=1)throw new InvalidOperationException(mod+" has "+found.Length+" meshes named "+name+".");
                        readable=LoadExport(found[0],mesh,mod+" export of "+name);
                        var a=readable.bounds;var b=mesh.bounds;
                        if(readable.subMeshCount!=mesh.subMeshCount||(a.center-b.center).magnitude>.005f||(a.size-b.size).magnitude>.005f)
                            throw new InvalidOperationException(mod+" export of "+name+" differs from the loaded mesh ("+a+" against "+b+").");
                    }
                    catch(Exception error) when(error is InvalidOperationException||error is IOException||error is UnauthorizedAccessException)
                    {
                        if(readable!=null)UnityEngine.Object.Destroy(readable);
                        refusals.Add(error.Message);continue;
                    }
                    readable.name=name;UnityEngine.Object.DontDestroyOnLoad(readable);
                    Main.Logger.Log("Read "+name+" from "+mod+"/change_bundle for body fitting.");
                    addOnExports.Add(mesh,readable);return readable;
                }
            addOnExports.Add(mesh,null);
            throw new InvalidOperationException("No installed mesh source matches "+name+": "+string.Join("; ",refusals));
        }
#endif

		public Mesh TwoAxleSideRodMesh
		{ get; private set; }
		internal Mesh NativeSideRodMesh { get; private set; }
		public Mesh ThreeAxleSideRodMesh
		{ get; private set; }
		public Mesh FiveSixAxleSideRodMesh
		{ get; private set; }

		private Mesh duplexMainRodMesh;
		// Only articulated selections need this export. Keep standard conversion
		// independent of the optional bundle and its shorter connecting rod.
		internal Mesh DuplexMainRodMesh
		{
			get
			{
				if (duplexMainRodMesh != null) return duplexMainRodMesh;
				const string meshName = "s282_mech_push_rod_to_connect";
				generateMeshFromGameFiles(meshName);
				var source = new OBJLoader().Load(Path.Combine(exportPathFull, meshName + ".obj"));
				if (source == null) throw new InvalidOperationException("Articulated connecting rod export was not found.");
				try
				{
					var vertices = source.vertices;
					if (vertices.Length == 0 || !vertices.Any(v => v.z > 2f))
						throw new InvalidOperationException("Articulated connecting rod topology differs from the original S282 mesh.");
					for (int i = 0; i < vertices.Length; i++)
						if (vertices[i].z > 2f) vertices[i].z -= 1.52f;
					source.name = "Rearranged articulated short main rod";
					source.vertices = vertices;
					source.RecalculateNormals(); source.RecalculateTangents(); source.RecalculateBounds();
					duplexMainRodMesh = source;
					return duplexMainRodMesh;
				}
				catch { UnityEngine.Object.Destroy(source); throw; }
			}
		}

		// Precision main/radius-rod presentation reuses the original local-game
		// extractor. Native geometry remains a user's local cache, never packaged.
		internal Mesh ReadableRetargetMesh(Mesh mesh)
		{
			if (mesh == null) throw new ArgumentNullException(nameof(mesh));
			string name = mesh.name.Replace(" Instance", "").Replace("(Clone)", "").Trim();
			bool eccentricRod = name == "s282_mech_connect_to_cutoff_rod" || name == "s282_mech_connect_to_cutoff_rod_LOD1";
			bool couplingRod = name == sideRodMeshName || name == sideRodMeshName + "_LOD1";
			if (name != "s282_mech_push_rod_to_connect" && name != "s282_mech_push_rod_to_connect_LOD1" &&
				name != "s282_mech_cutoff_to_cylinder_rod" && name != "s282_mech_cutoff_to_cylinder_rod_LOD1" &&
				name != "s282_mech_cutoff_rod" && name != "s282_mech_cutoff_rod_LOD1" &&
				name != "s282_mech_lubricator_rod" && name != "s282_mech_lubricator_rod_LOD1" &&
				name != "s282_mech_lubricator_part_1" && name != "s282_mech_lubricator_part_1_LOD1" &&
				name != "s282_wheels_driving_1" && name != "s282_wheels_driving_2" && name != "s282_wheels_driving_3" &&
				name != "bogie2_LOD0" && name != "bogie2_LOD1" && !eccentricRod && !couplingRod)
				throw new InvalidOperationException("Unsupported native retarget mesh: " + name);
			// Tender cradle LODs are static native assets. Reuse the local cache
			// when switching arrangements rather than launching two extractors again.
			bool tenderCradle = name == "bogie2_LOD0" || name == "bogie2_LOD1";
			bool nativePinWheel = name == "s282_wheels_driving_1" || name == "s282_wheels_driving_2" || name == "s282_wheels_driving_3";
			if ((!tenderCradle && !nativePinWheel && !retargetExports.Contains(name)) || !File.Exists(Path.Combine(exportPathFull, name + ".obj"))) generateMeshFromGameFiles(name);
			var readable = new OBJLoader().Load(Path.Combine(exportPathFull, name + ".obj"));
			if (readable == null || !readable.isReadable || readable.vertexCount == 0)
			{
				if (readable != null) UnityEngine.Object.Destroy(readable);
				throw new InvalidOperationException("Native retarget mesh export was not readable: " + name);
			}
			if (eccentricRod || couplingRod || name == "s282_mech_cutoff_rod" || name == "s282_mech_cutoff_rod_LOD1" ||
				name == "s282_mech_lubricator_rod" || name == "s282_mech_lubricator_rod_LOD1" ||
				name == "s282_mech_lubricator_part_1" || name == "s282_mech_lubricator_part_1_LOD1" ||
				name == "s282_wheels_driving_1" || name == "s282_wheels_driving_2" || name == "s282_wheels_driving_3")
				NormalizeLinkageImport(readable);
			retargetExports.Add(name);
			return readable;
		}

		// AssetStudio's OBJ conversion reflects X and reverses triangle winding.
		// Unlike the mostly symmetric existing rods, these new linkages include
		// asymmetric native ends. Restore their native coordinates on this owned
		// import only; keep older retarget/cache behavior outside this repair.
		internal static void NormalizeLinkageImport(Mesh mesh)
		{
			var vertices = mesh.vertices;
			for (int i = 0; i < vertices.Length; i++) vertices[i].x = -vertices[i].x;
			mesh.vertices = vertices;
			for (int section = 0; section < mesh.subMeshCount; section++)
			{
				var triangles = mesh.GetTriangles(section);
				for (int i = 0; i < triangles.Length; i += 3)
				{ int first = triangles[i]; triangles[i] = triangles[i + 2]; triangles[i + 2] = first; }
				mesh.SetTriangles(triangles, section);
			}
			mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
		}

		readonly struct Range
		{
			public readonly int start;//inclusive
			public readonly int end;//exclusive

			public Range(int start, int end)
			{
				this.start = start;
				this.end = end;
			}

			public bool contains(int x)
			{
				return x >= start && x < end;
			}

			public override string ToString()
			{
				return $"{base.ToString()}: start={start}, end={end}";
			}
		}

		readonly struct RangeFloat
		{
			public readonly float start;//inclusive
			public readonly float end;//exclusive

			public RangeFloat(float start, float end)
			{
				this.start = start;
				this.end = end;
			}

			public bool contains(float x)
			{
				return x >= start && x <= end;
			}

			public override string ToString()
			{
				return $"{base.ToString()}: start={start}, end={end}";
			}
		}

		//moving some siderod verticies to make wheel spacing even on 10-coupled and 12-coupled engines
		private static readonly Range[] verticesToMoveBackward =
		{
			new Range(102, 136),
			new Range(317, 349),
			new Range(476, 508),
		};

		//Verticies that need to be moved forward 3.25m to make the 4-coupled siderod
		private static readonly Range[] verticesToMoveForward325 =
		{
			new Range(34, 68),
			new Range(269, 270),
			new Range(349, 380),
			new Range(413, 445),
		};

		//Verticies that need to be moved forward 0.15m to make the 4-coupled siderod
		private static readonly Range[] verticesToMoveForward015 =
		{
			new Range(471, 473),
			new Range(475, 476),
			new Range(312, 314),
			new Range(316, 317),
		};

		//faces that need to be hidden to make the 4-coupled siderod
		private static readonly Range[] facesToHideFor4Coupled =
		{
			new Range(453, 488),
			new Range(384, 421),
			new Range(349, 352),
			new Range(230, 313),
			new Range(128, 146),
			//202, 204, 206, 208, 210, 212, 214, 216, 218, 220, 222, 224, 226, 228
			//147, 149, 151, 153, 155, 157, 159, 161, 163, 165
			new Range(64, 96),
			new Range(0, 32),
		};

		private static readonly Range[] facesToHideFor6Coupled =
		{
			//faces to keep
			/*new Range(32, 80),
			244, 245, 247, 249, 253, 255, 257, 258, 259,
			new Range(262, 270),
			new Range(349, 383),
			386, 388, 390, 391, 392, 394, 396, 400, 401,
			new Range(410, 453),*/

			//faces to hide
			new Range(0, 32),
			new Range(80, 130),
			new Range(217, 244),
			new Range(260, 262),
			new Range(270, 349),
			new Range(384, 386),
			new Range(402, 410),
			new Range(453, 524),
		};

		public MeshFinder()
		{
			/*Main.Logger.Log("dvFolderPath: " + dvFolderPath);
			Main.Logger.Log("assetStudioPath: " + assetStudioPath);
			Main.Logger.Log("importPathFull: " + importPathFull);
			Main.Logger.Log("exportPathFull: " + exportPathFull);*/

			getSideRodMeshes();
			clearAssetStudioLogs();

			UnityEngine.Object.DontDestroyOnLoad(TwoAxleSideRodMesh);
            UnityEngine.Object.DontDestroyOnLoad(ThreeAxleSideRodMesh);
			UnityEngine.Object.DontDestroyOnLoad(FiveSixAxleSideRodMesh);
		}

		//This looks in the game files with AssetStudio, finds the specified mesh,
		//and puts it into an OBJ file for us to load later
		private void generateMeshFromGameFiles(string meshName)
		{
			// AssetStudio never overwrites: with name.obj present it writes name_#N.obj
			// and the first export ever made would be read forever. Remove earlier
			// exports of this mesh so every caller reads the one made now.
			foreach (var stale in Directory.Exists(exportPathFull) ? Directory.GetFiles(exportPathFull, meshName + "*.obj") : Array.Empty<string>())
			{
				var file = Path.GetFileNameWithoutExtension(stale);
				if (file != meshName && !file.StartsWith(meshName + "_#", StringComparison.Ordinal)) continue;
				try { File.Delete(stale); }
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
				{ Main.Logger.Warning("Could not remove the earlier mesh export " + stale + ": " + ex.Message); }
			}
			runExporter(exportPaths.CreateStartInfo(meshName));
		}

		private static void runExporter(System.Diagnostics.ProcessStartInfo start)
		{
			using var process = new System.Diagnostics.Process { StartInfo = start };
			try { process.Start(); }
			catch (Win32Exception ex)
			{
				throw new InvalidOperationException("Rearranged S282 could not start its bundled mesh exporter at " +
					exportPaths.Executable + ". Reinstall the complete Nexus ZIP; check antivirus quarantine history if the executable is removed. " + ex.Message, ex);
			}
			if (!process.WaitForExit(60000))
			{
				process.Kill();
				throw new InvalidOperationException("Rod mesh extraction timed out after 60 seconds.");
			}
			if (process.ExitCode != 0) throw new InvalidOperationException("Rod mesh extraction failed: " + process.ExitCode);
		}

		//In previous versions of the mod, AssetStudio generated a bunch of log files. This cleans them up
		private void clearAssetStudioLogs()
		{
			//https://stackoverflow.com/questions/8132742/how-to-delete-file-of-certain-extension

			DirectoryInfo di = new DirectoryInfo(assetStudioPath);
			FileInfo[] logFiles = di.GetFiles("*.log")
				.Where(p => p.Extension == ".log").ToArray();
			foreach (FileInfo logFile in logFiles)
			{
				try
				{
					File.Delete(logFile.FullName);
				}
				catch { }
			}
		}

		//mark part of mesh, to be either kept or destroyed with deleteMarkedPartOfMesh or
		//deleteUnmarkedPartOfMesh.
		private void markPartOfMesh(Vector3[] vertices, int[] triangles, RangeFloat xRange, RangeFloat yRange, RangeFloat zRange)
		{
			//Main.Logger.Log(xRange.ToString());
			//Main.Logger.Log(yRange.ToString());
			//Main.Logger.Log(zRange.ToString());

			vertices = (Vector3[])vertices.Clone();
			//if the vertex is out of range, set it to zero
			for (int i = 0; i < vertices.Length; i++)
			{
				if (xRange.contains(vertices[i].x)
					&& yRange.contains(vertices[i].y)
					&& zRange.contains(vertices[i].z))
				{
					vertices[i] = Vector3.zero;
				}
			}
			//triangles that contain out-of-range vertices get marked
			for (int i = 0; i < triangles.Length - 2; i += 3)
			{
				//Only set to negative 1 if it hasn't been already and all it's vertices have been set to zero
				if (triangles[i] != -1
					&& vertices[triangles[i]].Equals(Vector3.zero)
					&& vertices[triangles[i + 1]].Equals(Vector3.zero)
					&& vertices[triangles[i + 2]].Equals(Vector3.zero))
				{
					triangles[i] = -1;
					triangles[i + 1] = -1;
					triangles[i + 2] = -1;
				}
			}
		}

		private void deleteMarkedPartOfMesh(Mesh mesh, int[] markedTriangles)
		{
			mesh.triangles = markedTriangles.Where((source, index) => source != -1).ToArray();
		}

		private void deleteUnmarkedPartOfMesh(Mesh mesh, int[] markedTriangles)
		{
			mesh.triangles = mesh.triangles.Where((source, index) => markedTriangles[index] == -1).ToArray();
		}

		//hide the part of a mesh enclosed in three ranges
		private void hidePartOfMesh(Mesh mesh, RangeFloat xRange, RangeFloat yRange, RangeFloat zRange)
		{
			Vector3[] vertices = (Vector3[])mesh.vertices.Clone();
			int[] triangles = (int[])mesh.triangles.Clone();
			//if the vertex is out of range, set it to zero
			for (int i = 0; i < vertices.Length; i++)
			{
				if (xRange.contains(vertices[i].x)
					&& yRange.contains(vertices[i].y)
					&& zRange.contains(vertices[i].z))
				{
					vertices[i] = Vector3.zero;
				}
			}
			//triangles that contain out-of-range vertices get removed
			for (int i = 0; i < triangles.Length; i += 3)
			{
				if (vertices[triangles[i]].Equals(Vector3.zero)
					&& vertices[triangles[i + 1]].Equals(Vector3.zero)
					&& vertices[triangles[i + 2]].Equals(Vector3.zero))
				{
					triangles[i] = -1;
					triangles[i + 1] = -1;
					triangles[i + 2] = -1;
				}
			}
			triangles = triangles.Where((source, index) => source != -1).ToArray();
			mesh.triangles = triangles;
		}

		private void getSideRodMeshes()
		{
			generateMeshFromGameFiles(sideRodMeshName);

			Mesh sideRodMesh = new OBJLoader().Load($"{exportPathFull}\\{sideRodMeshName}.obj");
			if (sideRodMesh is null)
			{
				throw new InvalidOperationException($"MeshFinder can't find the mesh at {exportPathFull}\\{sideRodMeshName}.obj");
			}
			if (sideRodMesh.vertexCount < 508 || sideRodMesh.triangles.Length < 524 * 3)
				throw new InvalidOperationException("S282 connecting rod topology is incompatible with the original geometry recipes.");
			NativeSideRodMesh = sideRodMesh;
			UnityEngine.Object.DontDestroyOnLoad(sideRodMesh);

			//Load the new two axle siderod mesh into the game
			TwoAxleSideRodMesh = UnityEngine.Object.Instantiate(sideRodMesh);
			Vector3[] twoAxleSideRodVerts = TwoAxleSideRodMesh.vertices;
			int[] twoAxleSideRodTris = TwoAxleSideRodMesh.triangles;
			foreach (Range range in verticesToMoveForward325)
			{
				for (int i = range.start; i < range.end; i++)
				{
					twoAxleSideRodVerts[i].z += 3.256f - 0.32f;//3.2553669f;
				}
			}
			for (int i = 152; i < 211; i += 2)
			{
				twoAxleSideRodVerts[i].z += 3.256f - 0.32f;//3.2553669f;
			}
			foreach (Range range in verticesToMoveForward015)
			{
				for (int i = range.start; i < range.end; i++)
				{
					twoAxleSideRodVerts[i].z += 0.15f - 0.32f;
				}
			}
			twoAxleSideRodVerts[173].z += 0.15f - 0.32f;
			twoAxleSideRodVerts[175].z += 0.15f - 0.32f;
			twoAxleSideRodVerts[237].z += 0.15f - 0.32f;
			twoAxleSideRodVerts[239].z += 0.15f - 0.32f;
			/*foreach (Range range in verticesToMoveBackward)
			{
				for (int i = range.start; i < range.end; i++)
				{
					twoAxleSideRodVerts[i].z -= 0.15f;
				}
			}*/
			/*for (int i = 177; i < 236; i += 2)
			{
				twoAxleSideRodVerts[i].z -= 0.15f;
			}*/

			//for the faces, we need a way to delete them without screwing up the array.
			//So we tag the triangles for deletion by setting them to -1, then delete them all at once.
			foreach (Range range in facesToHideFor4Coupled)
			{
				for (int i = range.start; i < range.end; i++)
				{
					twoAxleSideRodTris[i * 3] = -1;
					twoAxleSideRodTris[i * 3 + 1] = -1;
					twoAxleSideRodTris[i * 3 + 2] = -1;
				}
			}
			for (int i = 147; i < 166; i += 2)
			{
				twoAxleSideRodTris[i * 3] = -1;
				twoAxleSideRodTris[i * 3 + 1] = -1;
				twoAxleSideRodTris[i * 3 + 2] = -1;
			}
			for (int i = 202; i < 229; i += 2)
			{
				twoAxleSideRodTris[i * 3] = -1;
				twoAxleSideRodTris[i * 3 + 1] = -1;
				twoAxleSideRodTris[i * 3 + 2] = -1;
			}
			//remove all elements that we tagged as -1
			twoAxleSideRodTris = twoAxleSideRodTris.Where((source, index) => source != -1).ToArray();

			TwoAxleSideRodMesh.vertices = twoAxleSideRodVerts;
			TwoAxleSideRodMesh.triangles = twoAxleSideRodTris;

			TwoAxleSideRodMesh.RecalculateNormals();
			TwoAxleSideRodMesh.RecalculateTangents();
			TwoAxleSideRodMesh.RecalculateBounds();

			//Load the new three axle siderod mesh into the game
			ThreeAxleSideRodMesh = UnityEngine.Object.Instantiate(sideRodMesh);
			Vector3[] threeAxleSideRodVerts = ThreeAxleSideRodMesh.vertices;
			int[] threeAxleSideRodTris = ThreeAxleSideRodMesh.triangles;

			//For the three axle siderod mesh, we're actually making a 1.5 axle siderod mesh and mirroring it
			//We store the faces we want to keep and get rid of the rest
			//Then when we spawn a 6-coupled engine, we'll just spawn two of the 1.5 axle siderod meshes
			for (int i = 131; i < 216; i += 2)
			{
				threeAxleSideRodTris[i * 3] = -1;
				threeAxleSideRodTris[i * 3 + 1] = -1;
				threeAxleSideRodTris[i * 3 + 2] = -1;
			}

			foreach (Range range in facesToHideFor6Coupled)
			{
				for (int i = range.start; i < range.end; i++)
				{
					threeAxleSideRodTris[i * 3] = -1;
					threeAxleSideRodTris[i * 3 + 1] = -1;
					threeAxleSideRodTris[i * 3 + 2] = -1;
				}
			}

			int[] moreFacesToHide = { 246, 248, 250, 251, 252, 254, 256, 387, 389, 393, 395, 397, 398, 399 };
			for (int i = 0; i < moreFacesToHide.Length; i++)
			{
				threeAxleSideRodTris[moreFacesToHide[i] * 3] = -1;
				threeAxleSideRodTris[moreFacesToHide[i] * 3 + 1] = -1;
				threeAxleSideRodTris[moreFacesToHide[i] * 3 + 2] = -1;
			}

			//remove all elements that equal -1
			threeAxleSideRodTris = threeAxleSideRodTris.Where((source, index) => source != -1).ToArray();

			ThreeAxleSideRodMesh.vertices = threeAxleSideRodVerts;
			ThreeAxleSideRodMesh.triangles = threeAxleSideRodTris;
			ThreeAxleSideRodMesh.RecalculateNormals();
			ThreeAxleSideRodMesh.RecalculateTangents();
			ThreeAxleSideRodMesh.RecalculateBounds();

			//Load the new five/six axle siderod mesh into the game
			FiveSixAxleSideRodMesh = UnityEngine.Object.Instantiate(sideRodMesh);
			Vector3[] fiveSixAxleSideRodVerts = FiveSixAxleSideRodMesh.vertices;

			foreach (Range range in verticesToMoveBackward)
			{
				for (int i = range.start; i < range.end; i++)
				{
					fiveSixAxleSideRodVerts[i].z -= 0.15f;
				}
			}
			for (int i = 177; i < 236; i += 2)
			{
				fiveSixAxleSideRodVerts[i].z -= 0.15f;
			}
			FiveSixAxleSideRodMesh.vertices = fiveSixAxleSideRodVerts;
			FiveSixAxleSideRodMesh.RecalculateNormals();
			FiveSixAxleSideRodMesh.RecalculateTangents();
			FiveSixAxleSideRodMesh.RecalculateBounds();
		}

		internal static Mesh alterCrossheadGuideLMesh(Mesh mesh)
		{
			Mesh newMesh = UnityEngine.Object.Instantiate(mesh);
			Vector3[] vertices = newMesh.vertices;
			vertices[53] += new Vector3(0, 0.03f, 0);
			vertices[65] += new Vector3(0, -0.03f, 0);
			vertices[77] += new Vector3(0, 0.03f, 0);
			vertices[89] += new Vector3(0, -0.03f, 0);
			vertices[121] += new Vector3(0, -0.03f, 0);
			vertices[122] += new Vector3(0, -0.03f, 0);
			vertices[124] += new Vector3(0, 0.03f, 0);
			vertices[127] += new Vector3(0, 0.03f, 0);

			vertices[108] += new Vector3(0, 0, 0.11f);
			vertices[109] += new Vector3(0, 0, 0.11f);
			vertices[118] += new Vector3(0, 0, 0.11f);
			vertices[119] += new Vector3(0, 0, 0.11f);

			newMesh.vertices = vertices;
			return newMesh;
		}

		internal static Mesh alterCrossheadGuideRMesh(Mesh mesh)
		{
			Mesh newMesh = UnityEngine.Object.Instantiate(mesh);
			Vector3[] vertices = newMesh.vertices;
			vertices[52] += new Vector3(0, 0.03f, 0);
			vertices[64] += new Vector3(0, -0.03f, 0);
			vertices[76] += new Vector3(0, 0.03f, 0);
			vertices[88] += new Vector3(0, -0.03f, 0);
			vertices[122] += new Vector3(0, -0.03f, 0);
			vertices[123] += new Vector3(0, -0.03f, 0);
			vertices[124] += new Vector3(0, 0.03f, 0);
			vertices[125] += new Vector3(0, 0.03f, 0);

			vertices[108] += new Vector3(0, 0, 0.11f);
			vertices[109] += new Vector3(0, 0, 0.11f);
			vertices[118] += new Vector3(0, 0, 0.11f);
			vertices[119] += new Vector3(0, 0, 0.11f);

			newMesh.vertices = vertices;
			return newMesh;
		}
	}
}
