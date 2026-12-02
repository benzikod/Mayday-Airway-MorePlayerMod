using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Doorstop
{
    public static class Entrypoint
    {
        public static void Start()
        {
            try
            {
                MorePlayer.MaxLog.Info("BOOT: Doorstop entry reached.");
                MorePlayer.MaxPlayersBootstrap.Subscribe();
            }
            catch (Exception ex)
            {
                MorePlayer.MaxLog.Error(ex);
            }
        }
    }
}

namespace MorePlayer
{
    internal static class MaxPlayersBootstrap
    {
        public static void Subscribe()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        private static void Attach(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Attach;
            try
            {
                MaxPlayersCore.Load();

                var host = new GameObject("MorePlayer");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<MaxPlayersBehaviour>();

                MaxLog.Info("READY " + typeof(MaxPlayersBootstrap).Assembly.GetName().Version.ToString(3));
            }
            catch (Exception ex)
            {
                MaxLog.Error(ex);
            }
        }
    }

    internal static class MaxLog
    {
        private static readonly string LogPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "MorePlayer.log");

        public static void Info(string text) => Write("INFO", text);
        public static void Warn(string text) => Write("WARN", text);
        public static void Error(object value) => Write("ERROR", value.ToString());

        private static void Write(string level, string text)
        {
            string message = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {text}";
            try
            {
                File.AppendAllText(LogPath, message + Environment.NewLine);
            }
            catch (IOException)
            {
                Debug.LogWarning(message);
            }
            catch (UnauthorizedAccessException)
            {
                Debug.LogWarning(message);
            }
        }
    }
}
