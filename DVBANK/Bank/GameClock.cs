using System;
using HarmonyLib;

namespace DVBANK
{
    internal static class GameClock
    {
        public static int CurrentDay()
        {
            try
            {
                var sky = AccessTools.TypeByName("TOD_Sky");
                var instance = AccessTools.Property(sky, "Instance")?.GetValue(null);
                var cycle = AccessTools.Field(instance?.GetType(), "Cycle")?.GetValue(instance)
                            ?? AccessTools.Property(instance?.GetType(), "Cycle")?.GetValue(instance);
                if (cycle != null)
                {
                    var day = AccessTools.Field(cycle.GetType(), "Day")?.GetValue(cycle)
                              ?? AccessTools.Property(cycle.GetType(), "Day")?.GetValue(cycle);
                    if (day != null)
                    {
                        return Convert.ToInt32(day);
                    }
                }
            }
            catch
            {
            }

            return (int)(UnityEngine.Time.unscaledTime / 1200f);
        }
    }
}
