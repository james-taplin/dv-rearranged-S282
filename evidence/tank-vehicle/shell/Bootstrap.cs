using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Loaded by Doorstop in the private shell only. Runs one probe coroutine, writes its outcome and quits.
namespace Doorstop
{
    public static class Entrypoint
    {
        internal static string Root;
        internal static string[] Folders;
        public static void Start()
        {
            Root = Environment.GetEnvironmentVariable("DVSHELL_RUN");
            Folders = File.ReadAllLines(Path.Combine(Root, "folders.txt")).Where(f => f.Length > 0).ToArray();
            AppDomain.CurrentDomain.AssemblyResolve += (s, a) =>
            {
                string name = new AssemblyName(a.Name).Name + ".dll";
                foreach (string folder in Folders)
                {
                    string path = Path.Combine(folder, name);
                    if (File.Exists(path)) return Assembly.LoadFrom(path);
                }
                return null;
            };
            Arm();
        }
        private static void Arm()
        {
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> ready = null;
            ready = (scene, mode) =>
            {
                SceneManager.sceneLoaded -= ready;
                // A test run must never report to the game's own crash or statistics services.
                UnityEngine.CrashReportHandler.CrashReportHandler.enableCaptureExceptions = false;
                UnityEngine.Analytics.PerformanceReporting.enabled = false;
                UnityEngine.Analytics.Analytics.enabled = false;
                var host = new GameObject("shell");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<ShellRunner>();
            };
            SceneManager.sceneLoaded += ready;
        }
    }
    public sealed class ShellRunner : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return null;
            string root = Entrypoint.Root;
            IEnumerator routine = null;
            Exception failure = null;
            try
            {
                var probe = File.ReadAllLines(Path.Combine(root, "probe.txt"));
                routine = (IEnumerator)Assembly.LoadFrom(probe[0]).GetType(probe[1], true).GetMethod("Run").Invoke(null, new object[] { root });
            }
            catch (Exception ex) { failure = ex; }
            while (failure == null)
            {
                object current = null;
                try { if (!routine.MoveNext()) break; current = routine.Current; }
                catch (Exception ex) { failure = ex; break; }
                yield return current;
            }
            File.WriteAllText(Path.Combine(root, failure == null ? "done.txt" : "failed.txt"), failure == null ? "ok" : failure.ToString());
            Application.Quit(failure == null ? 0 : 1);
        }
    }
}
