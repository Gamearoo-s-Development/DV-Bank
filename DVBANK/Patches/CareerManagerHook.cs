using System;
using CareerManagerAPI;
using DV.ServicePenalty.UI;
using HarmonyLib;

namespace DVBANK
{
    internal static class CareerManagerHook
    {
        public const string MenuLabel = "DV Bank";

        private static bool subscribed;

        public static void Subscribe()
        {
            if (subscribed)
            {
                return;
            }

            try
            {
                CareerManagerAPI.CareerManagerAPI.StationCareerManagerAwake += OnDeskAwake;
                subscribed = true;
                Main.Log("Career Manager API connected.");
            }
            catch (Exception ex)
            {
                Main.Warning("Career Manager API event skipped: " + ex.Message);
            }

            try
            {
                var type = AccessTools.TypeByName("CareerManagerAPI.CareerManagerScreenTracker");
                var start = AccessTools.Method(type, "Start");
                if (start != null && Main.Harmony != null)
                {
                    Main.Harmony.Patch(start, postfix: new HarmonyMethod(typeof(CareerManagerHook), nameof(TrackerStart)));
                }
            }
            catch (Exception ex)
            {
                Main.Warning("Career Manager desk hook skipped: " + ex.Message);
            }
        }

        public static void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }

            try
            {
                CareerManagerAPI.CareerManagerAPI.StationCareerManagerAwake -= OnDeskAwake;
            }
            catch
            {
            }

            subscribed = false;
        }

        private static void OnDeskAwake(CareerManagerScreenTracker tracker, string stationName)
        {
            AddBank(tracker);
        }

        private static void TrackerStart(object __instance)
        {
            AddBank(__instance);
        }

        private static void AddBank(object tracker)
        {
            try
            {
                if (tracker is CareerManagerScreenTracker typed)
                {
                    typed.TryAddToMainScreen<BankDeskScreen>(
                        MenuLabel,
                        CanEnter,
                        after: CareerManagerLocalization.STATS);
                    return;
                }

                var method = tracker.GetType().GetMethod("TryAddToMainScreen");
                method?.MakeGenericMethod(typeof(BankDeskScreen))
                    .Invoke(tracker, new object?[] { MenuLabel, (CareerManagerAPI.CareerManagerAPI.OnCanConfirm)CanEnter, CareerManagerLocalization.STATS, null });
            }
            catch (Exception ex)
            {
                Main.Warning("Could not add DV Bank to the Career Manager: " + ex.Message);
            }
        }

        private static bool CanEnter(out string err)
        {
            if (Main.Settings.SandboxLoans)
            {
                return CareerManagerAPI.CareerManagerAPI.AlwaysTrue(out err);
            }

            return CareerManagerAPI.CareerManagerAPI.CareerModeOnly(out err);
        }
    }
}
