using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Doorstop
{
    public static class Entrypoint
    {
        private static int _started;

        public static void Start()
        {
            if (Interlocked.Exchange(ref _started, 1) != 0) return;

            string root = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                StartPlugins(root);
            }
            catch (Exception ex)
            {
                Log(root, "ERROR " + ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void StartPlugins(string root)
        {
            string modDirectory = Path.Combine(root, "MaydayMods");
            if (!Directory.Exists(modDirectory)) return;

            // Retail Mono retains this top-level overload, but trims the SearchOption overload.
            string[] files = Directory.GetFiles(modDirectory, "*.dll");
            Log(root, "Starting " + files.Length + " candidate(s).");
            foreach (string path in files)
            {
                try
                {
                    StartPlugin(root, path);
                }
                catch (Exception ex)
                {
                    if (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
                    Log(root, "ERROR " + Path.GetFileName(path) + ": " + ex);
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void StartPlugin(string root, string path)
        {
            string name = Path.GetFileName(path);
            Assembly assembly = Assembly.LoadFrom(path);
            if (ReferenceEquals(assembly, typeof(Entrypoint).Assembly))
            {
                Log(root, "SKIP " + name + ": shared loader is not a plugin.");
                return;
            }
            Type type = assembly.GetType("Doorstop.Entrypoint", false);
            MethodInfo start = type?.GetMethod("Start",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
                null, Type.EmptyTypes, null);
            if (start == null || start.ReturnType != typeof(void) || start.ContainsGenericParameters)
            {
                Log(root, "SKIP " + name + ": no public static void Doorstop.Entrypoint.Start().");
                return;
            }
            start.Invoke(null, null);
            Log(root, "START returned: " + name);
        }

        private static void Log(string root, string message)
        {
            try
            {
                File.AppendAllText(Path.Combine(root, "MaydayModLoader.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
