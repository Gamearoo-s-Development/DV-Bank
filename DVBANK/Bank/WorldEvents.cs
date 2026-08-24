using System;

namespace DVBANK
{
    internal static class WorldEvents
    {
        private static bool subscribed;

        public static void Subscribe()
        {
            if (subscribed)
            {
                return;
            }

            try
            {
                WorldStreamingInit.LoadingFinished += OnLoaded;
                subscribed = true;
            }
            catch (Exception ex)
            {
                Main.Warning("World load hook failed: " + ex.Message);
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
                WorldStreamingInit.LoadingFinished -= OnLoaded;
            }
            catch
            {
            }

            subscribed = false;
        }

        private static void OnLoaded()
        {
            BankClock.StartClock();
        }
    }
}
