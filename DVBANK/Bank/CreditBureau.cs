using System;
using System.Collections.Generic;
using UnityEngine;

namespace DVBANK
{
    public static class CreditBureau
    {
        public const int Min = 200;
        public const int Max = 850;
        public const int Default = 650;

        public static int Score { get; private set; } = Default;

        public static readonly List<string> Events = new List<string>();

        public static string Rating
        {
            get
            {
                if (Score >= 800)
                {
                    return "EXCELLENT";
                }

                if (Score >= 740)
                {
                    return "VERY GOOD";
                }

                if (Score >= 670)
                {
                    return "GOOD";
                }

                if (Score >= 580)
                {
                    return "FAIR";
                }

                return "POOR";
            }
        }

        public static float Apr()
        {
            var adjustment = AprAdjustment(Score);
            return Mathf.Clamp(Main.Settings.InterestPercent + adjustment, 2f, 28f);
        }

        public static float AprAdjustment(int score)
        {
            if (score <= 200)
            {
                return 14f;
            }

            if (score < 300)
            {
                return Mathf.Lerp(14f, 12f, (score - 200) / 100f);
            }

            if (score <= 300)
            {
                return 12f;
            }

            if (score < 580)
            {
                return Mathf.Lerp(12f, 6f, (score - 300) / 280f);
            }

            if (score < 650)
            {
                return Mathf.Lerp(6f, 0f, (score - 580) / 70f);
            }

            if (score < 740)
            {
                return Mathf.Lerp(0f, -2f, (score - 650) / 90f);
            }

            if (score < 800)
            {
                return Mathf.Lerp(-2f, -3.5f, (score - 740) / 60f);
            }

            return Mathf.Lerp(-3.5f, -4.5f, (score - 800) / 50f);
        }

        public static double CreditLimit()
        {
            var score = Score;
            float limit;
            if (score <= 200)
            {
                limit = 200f;
            }
            else if (score < 300)
            {
                limit = Mathf.Lerp(200f, 5000f, (score - 200) / 100f);
            }
            else if (score < 500)
            {
                limit = Mathf.Lerp(5000f, 25000f, (score - 300) / 200f);
            }
            else if (score < 580)
            {
                limit = Mathf.Lerp(25000f, 50000f, (score - 500) / 80f);
            }
            else if (score < 650)
            {
                limit = Mathf.Lerp(50000f, 100000f, (score - 580) / 70f);
            }
            else if (score < 740)
            {
                limit = Mathf.Lerp(100000f, 250000f, (score - 650) / 90f);
            }
            else if (score < 800)
            {
                limit = Mathf.Lerp(250000f, 400000f, (score - 740) / 60f);
            }
            else
            {
                limit = Mathf.Lerp(400000f, 500000f, (score - 800) / 50f);
            }

            return Math.Round(Mathf.Clamp(limit, 200f, Main.Settings.MaxOutstanding));
        }

        public static double Available()
        {
            return Math.Max(0, CreditLimit() - BankManager.Outstanding);
        }

        public static bool Unlocks(LoanProduct product)
        {
            return product != null &&
                   product.Principal >= Main.Settings.MinLoan &&
                   product.Principal <= Available();
        }

        public static void ApplyNewLoanInquiry()
        {
            var percent = Main.Settings.NewLoanScoreDropPercent / 100f;
            if (percent <= 0f)
            {
                return;
            }

            var drop = Mathf.Max(1, Mathf.RoundToInt(Score * percent));
            Adjust(-drop, "New loan");
        }

        public static void Adjust(int delta, string reason)
        {
            if (delta == 0)
            {
                return;
            }

            Score = Mathf.Clamp(Score + delta, Min, Max);
            var sign = delta > 0 ? "+" : string.Empty;
            Events.Add(reason + " " + sign + delta + " -> " + Score + " " + Rating);
            if (Events.Count > 16)
            {
                Events.RemoveAt(0);
            }

            Main.Log("Credit " + Score + " " + Rating + " (" + sign + delta + ") " + reason);
        }

        public static void Reset(int score)
        {
            Score = Mathf.Clamp(score, Min, Max);
            Events.Clear();
        }
    }
}
