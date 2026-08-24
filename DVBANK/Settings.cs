using UnityEngine;
using UnityModManagerNet;

namespace DVBANK
{
    public class Settings : UnityModManager.ModSettings, IDrawable
    {
        [Header("DV Bank")]
        [Draw("Base APR at credit 650 (percent)", Min = 0f, Max = 25f)]
        public float InterestPercent = 8f;

        [Draw("Payments on a new loan", Min = 4, Max = 16)]
        public int TermPayments = 8;

        [Draw("Days between payments", Min = 1, Max = 7)]
        public int PaymentIntervalDays = 3;

        [Draw("Auto-collect payments from wallet")]
        public bool AutoCollectPayments;

        [Draw("Maximum open loans", Min = 1, Max = 5)]
        public int MaxOpenLoans = 2;

        [Draw("Minimum loan", Min = 100f, Max = 5000f)]
        public float MinLoan = 100f;

        [Draw("Maximum outstanding", Min = 200f, Max = 500000f)]
        public float MaxOutstanding = 500000f;

        [Draw("Credit score drop on a new loan (percent)", Min = 0f, Max = 25f)]
        public float NewLoanScoreDropPercent = 3f;

        [Draw("Late fee (percent of payment)", Min = 0f, Max = 25f)]
        public float LateFeePercent = 5f;

        [Draw("Missed payments before new loans are blocked", Min = 1, Max = 6)]
        public int MissedBeforeBlock = 3;

        [Draw("Allow loans in sandbox")]
        public bool SandboxLoans = true;

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }

        public void OnChange()
        {
            InterestPercent = Mathf.Clamp(InterestPercent, 0f, 25f);
            TermPayments = Mathf.Clamp(TermPayments, 4, 16);
            PaymentIntervalDays = Mathf.Clamp(PaymentIntervalDays, 1, 7);
            MaxOpenLoans = Mathf.Clamp(MaxOpenLoans, 1, 5);
            MinLoan = Mathf.Clamp(MinLoan, 100f, 5000f);
            MaxOutstanding = Mathf.Clamp(MaxOutstanding, 200f, 500000f);
            NewLoanScoreDropPercent = Mathf.Clamp(NewLoanScoreDropPercent, 0f, 25f);
            LateFeePercent = Mathf.Clamp(LateFeePercent, 0f, 25f);
            MissedBeforeBlock = Mathf.Clamp(MissedBeforeBlock, 1, 6);
        }
    }
}
