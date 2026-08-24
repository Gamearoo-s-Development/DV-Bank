using UnityEngine;

namespace DVBANK
{
    public class BankClock : MonoBehaviour
    {
        private static BankClock? instance;
        private int lastDay = -1;

        public static void StartClock()
        {
            if (instance != null)
            {
                return;
            }

            var go = new GameObject("[DV Bank]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BankClock>();
        }

        public static void Shutdown()
        {
            if (instance == null)
            {
                return;
            }

            Destroy(instance.gameObject);
            instance = null;
        }

        private void Update()
        {
            if (!Main.Enabled)
            {
                return;
            }

            var day = GameClock.CurrentDay();
            if (lastDay >= 0 && day != lastDay)
            {
                try
                {
                    BankManager.OnNewDay(day);
                }
                catch (System.Exception ex)
                {
                    Main.Warning("Day tick failed: " + ex.Message);
                }
            }

            lastDay = day;
        }
    }
}
