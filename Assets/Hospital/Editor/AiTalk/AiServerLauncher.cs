using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using ProCommVR.Hospital.AiTalk;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ProCommVR.Editor
{
    /// <summary>
    /// Start bij Play automatisch Ollama en Tools/AiServer/server.py als ze nog niet draaien
    /// (AiTalkSettings.autoStartServerInEditor). De server draait in een geminimaliseerd consolevenster,
    /// blijft draaien tussen Play-sessies (opwarmen gebeurt maar één keer) en stopt als Unity sluit.
    /// AiTalkClient.StartSession wacht op /health. Handmatig: ProCommVR > AI Talk > Start/Stop AI Server.
    /// server-cleanup-on-quit: elke gestarte server staat in Library/AiServerLauncher.pids. Stoppen doodt de hele
    /// procesboom (de python van de venv start zelf nog een python), en servers die een vorige Unity-sessie liet draaien
    /// (een crash, een batchmode-test) worden bij de volgende start van de Editor opgeruimd.
    /// </summary>
    [InitializeOnLoad]
    public static class AiServerLauncher
    {
        private const string LogPrefix = "[AiTalk] ";
        private const string PidKey = "ProCommVR.AiServerLauncher.Pid";
        private const int OllamaPort = 11434;

        private const string CleanedKey = "ProCommVR.AiServerLauncher.Cleaned";
        private static readonly string PidFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "AiServerLauncher.pids"));

        static AiServerLauncher()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.quitting += StopServer;
            // Once per Editor session (not after every domain reload): servers a previous session left running are orphans.
            if (!SessionState.GetBool(CleanedKey, false))
            {
                SessionState.SetBool(CleanedKey, true);
                StopRecorded("left running by an earlier Unity session");
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
                return;
            var settings = FindSettings();
            if (settings != null && settings.autoStartServerInEditor)
                StartServer(settings);
        }

        [MenuItem("ProCommVR/AI Talk/Start AI Server")]
        private static void StartServerMenu()
        {
            var settings = FindSettings();
            if (settings == null)
                Debug.LogWarning(LogPrefix + "Geen AiTalkSettings.asset gevonden; standaardpoort 8765.");
            StartServer(settings);
        }

        [MenuItem("ProCommVR/AI Talk/Stop AI Server")]
        private static void StopServerMenu() => StopServer();

        private static void StartServer(AiTalkSettings settings)
        {
            var uri = new Uri(settings != null ? settings.serverUrl : "http://127.0.0.1:8765");
            if (!uri.IsLoopback)
                return; // externe server: niet ons werk
            if (IsListening(uri.Port))
                return; // draait al (zelf gestart of door ons bij een vorige Play)
            if (IsAlive(SessionState.GetInt(PidKey, 0)))
                return; // onze server warmt nog op (luistert nog niet): geen tweede starten

            var serverDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "AiServer"));
            var python = Path.Combine(serverDir, ".venv", "Scripts", "python.exe");
            if (!File.Exists(python))
            {
                Debug.LogError($"{LogPrefix}Kan de AI-server niet starten: {python} ontbreekt. Zie Tools/AiServer/README.md (Install).");
                return;
            }

            EnsureOllama();

            try
            {
                var process = Process.Start(new ProcessStartInfo
                {
                    FileName = python,
                    Arguments = "server.py",
                    WorkingDirectory = serverDir,
                    UseShellExecute = true, // eigen consolevenster met de serverlog
                    WindowStyle = ProcessWindowStyle.Minimized,
                });
                if (process != null)
                {
                    SessionState.SetInt(PidKey, process.Id);
                    Record(process.Id);
                    Debug.Log($"{LogPrefix}AI-server gestart (pid {process.Id}), opwarmen duurt enkele seconden. " +
                              "Het consolevenster staat geminimaliseerd in de taakbalk.");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogPrefix}AI-server starten mislukt: {e.Message}");
            }
        }

        /// <summary>Stopt alleen de servers die deze Editor (of een vorige) zelf startte; Ollama blijft draaien.</summary>
        private static void StopServer()
        {
            SessionState.EraseInt(PidKey);
            StopRecorded("Unity closes");
        }

        /// <summary>Stops every server in the pid file (with its child processes) and empties the file.</summary>
        internal static int StopRecorded(string why)
        {
            var stopped = 0;
            foreach (var pid in ReadRecorded())
            {
                if (!IsAlive(pid))
                    continue;
                if (KillTree(pid))
                {
                    stopped++;
                    Debug.Log($"{LogPrefix}AI-server gestopt (pid {pid}, {why}).");
                }
            }
            try
            {
                if (File.Exists(PidFile))
                    File.Delete(PidFile);
            }
            catch (IOException)
            {
            }
            return stopped;
        }

        private static void Record(int pid)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PidFile));
                File.AppendAllText(PidFile, pid + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogPrefix}could not record the server pid: {e.Message}");
            }
        }

        private static int[] ReadRecorded()
        {
            try
            {
                if (!File.Exists(PidFile))
                    return Array.Empty<int>();
                var list = new System.Collections.Generic.List<int>();
                foreach (var line in File.ReadAllLines(PidFile))
                    if (int.TryParse(line.Trim(), out var pid) && pid > 0 && !list.Contains(pid))
                        list.Add(pid);
                return list.ToArray();
            }
            catch (IOException)
            {
                return Array.Empty<int>();
            }
        }

        /// <summary>A running python process with this pid (a pid that was reused by another program is left alone).</summary>
        private static bool IsAlive(int pid)
        {
            if (pid <= 0)
                return false;
            try
            {
                using var process = Process.GetProcessById(pid);
                return !process.HasExited && process.ProcessName.StartsWith("python", StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false; // al gestopt (venster gesloten)
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>
        /// Kills the process and its children: the venv's python.exe is a launcher that starts the real python as a child,
        /// so Process.Kill() alone leaves the server running. On Windows through taskkill /T.
        /// </summary>
        private static bool KillTree(int pid)
        {
            try
            {
                if (Application.platform == RuntimePlatform.WindowsEditor)
                {
                    using var taskkill = Process.Start(new ProcessStartInfo
                    {
                        FileName = "taskkill",
                        Arguments = $"/PID {pid} /T /F",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    });
                    taskkill?.WaitForExit(5000);
                    return taskkill != null && taskkill.ExitCode == 0;
                }
                using var process = Process.GetProcessById(pid);
                process.Kill();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogPrefix}AI-server stoppen mislukt (pid {pid}): {e.Message}");
                return false;
            }
        }

        private static void EnsureOllama()
        {
            if (IsListening(OllamaPort))
                return;
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama");
            var app = Path.Combine(dir, "ollama app.exe");
            try
            {
                if (File.Exists(app))
                    Process.Start(new ProcessStartInfo { FileName = app, UseShellExecute = true }); // tray-app, start zelf "ollama serve"
                else
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "ollama", // via PATH
                        Arguments = "serve",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    });
                // Kort wachten, anders mislukt het opwarmen van de server (de eerste beurt laadt het model dan alsnog)
                var watch = Stopwatch.StartNew();
                while (!IsListening(OllamaPort) && watch.Elapsed.TotalSeconds < 15)
                    System.Threading.Thread.Sleep(250);
                Debug.Log($"{LogPrefix}Ollama gestart ({watch.Elapsed.TotalSeconds:F1} s).");
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogPrefix}Ollama starten mislukt ({e.Message}). Start de Ollama-app zelf; de server wacht er niet op.");
            }
        }

        private static bool IsListening(int port)
        {
            try
            {
                using var client = new TcpClient();
                return client.ConnectAsync("127.0.0.1", port).Wait(300) && client.Connected;
            }
            catch
            {
                return false;
            }
        }

        private static AiTalkSettings FindSettings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AiTalkSettings"))
            {
                var settings = AssetDatabase.LoadAssetAtPath<AiTalkSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null)
                    return settings;
            }
            return null;
        }
    }
}
