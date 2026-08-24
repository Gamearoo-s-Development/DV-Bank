using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace DVBANK
{
    [HarmonyPatch(typeof(SaveGameManager), nameof(SaveGameManager.Save))]
    internal static class SaveBank
    {
        private static void Prefix()
        {
            try
            {
                var data = SaveGameManager.Instance?.data;
                if (data == null)
                {
                    return;
                }

                data.SetJObject(Main.SaveKey, BankManager.ToSave());
            }
            catch (System.Exception ex)
            {
                Main.Warning("Save failed: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(CarsSaveManager), nameof(CarsSaveManager.Load))]
    internal static class LoadBank
    {
        private static void Prefix()
        {
            try
            {
                var root = SaveGameManager.Instance?.data?.GetJObject(Main.SaveKey);
                BankManager.FromSave(root);
            }
            catch (System.Exception ex)
            {
                Main.Warning("Load failed: " + ex.Message);
            }
        }
    }
}
