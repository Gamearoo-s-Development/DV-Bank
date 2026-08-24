using System;
using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;

namespace DVBANK
{
    public static class Main
    {
        public const string ModId = "DVBANK";
        public const string SaveKey = "MOD_DVBANK";

        public static UnityModManager.ModEntry? ModEntry { get; private set; }
        public static Settings Settings { get; private set; } = new Settings();
        public static bool Enabled { get; private set; }
        public static Harmony? Harmony { get; private set; }

        private static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);
            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = BankGui.Draw;
            modEntry.OnSaveGUI = OnSaveGUI;
            modEntry.OnUnload = OnUnload;

            try
            {
                Harmony = new Harmony(modEntry.Info.Id);
                Harmony.PatchAll(Assembly.GetExecutingAssembly());
                CareerManagerHook.Subscribe();
                WorldEvents.Subscribe();
                Enabled = true;
                Log("Loaded DV Bank.");
                return true;
            }
            catch (Exception ex)
            {
                modEntry.Logger.LogException("Failed to load DV Bank:", ex);
                Harmony?.UnpatchAll(modEntry.Info.Id);
                return false;
            }
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            Enabled = value;
            return true;
        }

        private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Settings.Save(modEntry);
        }

        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            WorldEvents.Unsubscribe();
            BankClock.Shutdown();
            CareerManagerHook.Unsubscribe();
            Harmony?.UnpatchAll(modEntry.Info.Id);
            Enabled = false;
            return true;
        }

        public static void Log(string message) => ModEntry?.Logger.Log(message);
        public static void Warning(string message) => ModEntry?.Logger.Warning(message);
        public static void Error(string message) => ModEntry?.Logger.Error(message);
    }
}
