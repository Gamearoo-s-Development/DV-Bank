using UnityEngine;
using UnityModManagerNet;

namespace DVBANK
{
    internal static class BankGui
    {
        public static void Draw(UnityModManager.ModEntry modEntry)
        {
            Main.Settings.Draw(modEntry);
            GUILayout.Space(10);
            GUILayout.Label("Career Manager → DV Bank. Print Info for APR papers. Wallet slot for payments. Cash slot for loan notes.");
            GUILayout.Label("Credit: " + CreditBureau.Score + " " + CreditBureau.Rating + "   APR: " + CreditBureau.Apr().ToString("0.00") + "%");
            GUILayout.Label("Limit: " + BankManager.Money(CreditBureau.CreditLimit()) + "   Available: " + BankManager.Money(CreditBureau.Available()));
            GUILayout.Label("Wallet: " + BankManager.Money(BankManager.Wallet()) + "   Outstanding: " + BankManager.Money(BankManager.Outstanding));
            GUILayout.Space(6);

            if (BankManager.Loans.Count == 0)
            {
                GUILayout.Label("No open loans.");
            }

            foreach (var loan in BankManager.Loans)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(loan.Id + "  " + loan.Product + "  " + loan.Interest.ToString("0.00") + "% APR  bal " + BankManager.Money(loan.Balance) + "  due day " + loan.NextDay, GUILayout.Width(480));
                GUI.enabled = BankManager.IsDue(loan);
                if (GUILayout.Button(BankManager.IsDue(loan) ? "Pay" : "Not due", GUILayout.Width(80)))
                {
                    BankManager.TryPayScheduled(loan, out _);
                }

                GUI.enabled = true;

                if (GUILayout.Button("Pay off", GUILayout.Width(80)))
                {
                    BankManager.TryPayOff(loan, out _);
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("Quick apply (uses current credit APR):");
            GUILayout.BeginHorizontal();
            foreach (var product in BankManager.Products)
            {
                var label = product.Name + "\n" + BankManager.Money(product.Principal);
                if (!CreditBureau.Unlocks(product))
                {
                    label = product.Name + "\nOVER LIMIT";
                }

                if (GUILayout.Button(label, GUILayout.Width(100), GUILayout.Height(40)))
                {
                    BankManager.TryApply(product, out _);
                }
            }

            GUILayout.EndHorizontal();
        }
    }
}
