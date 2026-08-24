using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DV.InventorySystem;
using Newtonsoft.Json.Linq;

namespace DVBANK
{
    public static class BankManager
    {
        public static readonly LoanProduct[] Products =
        {
            new LoanProduct("CASH", 100),
            new LoanProduct("MINI", 200),
            new LoanProduct("STARTER", 5000),
            new LoanProduct("WORKING", 15000),
            new LoanProduct("EXPANSION", 35000),
            new LoanProduct("FLEET", 75000),
            new LoanProduct("LINE", 150000),
            new LoanProduct("MAX", 500000)
        };

        private static readonly List<Loan> loans = new List<Loan>();
        private static int nextId = 1001;

        public static IReadOnlyList<Loan> Loans => loans;

        public static double Outstanding => loans.Sum(loan => loan.Balance);

        public static bool IsBlocked => loans.Any(loan => loan.Missed >= Main.Settings.MissedBeforeBlock);

        public static bool IsDue(Loan? loan)
        {
            return loan != null && loan.Balance > 1 && GameClock.CurrentDay() >= loan.NextDay;
        }

        public static bool HasPaymentDue => loans.Any(IsDue);

        public static string Money(double amount)
        {
            return "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
        }

        public static double Wallet()
        {
            return Inventory.Instance == null ? 0 : Inventory.Instance.PlayerMoney;
        }

        public static double QuotePayment(double principal)
        {
            return QuotePayment(principal, CreditBureau.Apr());
        }

        public static double QuotePayment(double principal, float apr)
        {
            var term = Math.Max(1, Main.Settings.TermPayments);
            return Math.Ceiling(principal * (1d + apr / 100f) / term);
        }

        public static bool CanApply(LoanProduct product, out string message)
        {
            if (product == null)
            {
                message = "NO PRODUCT SELECTED.";
                return false;
            }

            if (IsBlocked)
            {
                message = "ACCOUNT PAST DUE. CATCH UP BEFORE NEW LOANS.";
                return false;
            }

            if (loans.Count >= Main.Settings.MaxOpenLoans)
            {
                message = "OPEN LOAN LIMIT REACHED.";
                return false;
            }

            if (product.Principal < Main.Settings.MinLoan)
            {
                message = "MINIMUM LOAN IS " + Money(Main.Settings.MinLoan) + ".";
                return false;
            }

            if (product.Principal > CreditBureau.Available())
            {
                message = "CREDIT LIMIT " + Money(CreditBureau.CreditLimit()) + ". AVAILABLE " + Money(CreditBureau.Available()) + ".";
                return false;
            }

            if (Inventory.Instance == null)
            {
                message = "BANK CLOSED. LOAD A SAVE FIRST.";
                return false;
            }

            message = string.Empty;
            return true;
        }

        public static bool TryOpenLoan(LoanProduct product, out Loan? loan, out string message)
        {
            loan = null;
            if (!CanApply(product, out message))
            {
                return false;
            }

            var apr = CreditBureau.Apr();
            var payment = QuotePayment(product.Principal, apr);
            loan = new Loan
            {
                Id = "DV-" + nextId++,
                Product = product.Name,
                Principal = product.Principal,
                Balance = product.Principal,
                Payment = payment,
                Interest = apr,
                ScoreAtOpen = CreditBureau.Score,
                NextDay = GameClock.CurrentDay() + Main.Settings.PaymentIntervalDays
            };
            loan.History.Add("Opened " + Money(product.Principal) + " at " + apr.ToString("0.00") + "% APR, payment " + Money(payment));
            loans.Add(loan);
            CreditBureau.ApplyNewLoanInquiry();
            message = loan.Id + " READY " + Money(product.Principal) + ".";
            Main.Log(message);
            return true;
        }

        public static bool TryApply(LoanProduct product, out string message)
        {
            if (!TryOpenLoan(product, out var loan, out message) || loan == null)
            {
                return false;
            }

            if (Inventory.Instance == null || !Inventory.Instance.AddMoney(product.Principal))
            {
                loans.Remove(loan);
                message = "DEPOSIT FAILED.";
                return false;
            }

            message = loan.Id + " DEPOSITED " + Money(product.Principal) + ".";
            return true;
        }

        public static bool RecordPayment(Loan loan, double amount, out string message)
        {
            if (loan == null)
            {
                message = "NO LOAN SELECTED.";
                return false;
            }

            amount = Math.Min(Math.Max(0, amount), loan.Balance);
            if (amount < 1)
            {
                message = loan.Id + " IS ALREADY CLEAR.";
                return false;
            }

            ApplyCredit(loan, amount);
            message = "PAID " + Money(amount) + " ON " + loan.Id + ". BALANCE " + Money(loan.Balance) + ".";
            Main.Log(message);
            return true;
        }

        public static bool TryPay(Loan loan, double amount, out string message)
        {
            if (loan == null)
            {
                message = "NO LOAN SELECTED.";
                return false;
            }

            amount = Math.Min(Math.Max(0, amount), loan.Balance);
            if (amount < 1)
            {
                message = loan.Id + " IS ALREADY CLEAR.";
                return false;
            }

            if (Inventory.Instance == null || Inventory.Instance.PlayerMoney < amount)
            {
                message = "NOT ENOUGH CASH. NEED " + Money(amount) + ".";
                return false;
            }

            if (!Inventory.Instance.RemoveMoney(amount))
            {
                message = "PAYMENT FAILED.";
                return false;
            }

            return RecordPayment(loan, amount, out message);
        }

        public static bool TryPayScheduled(Loan loan, out string message)
        {
            if (!IsDue(loan))
            {
                message = loan == null ? "NO LOAN SELECTED." : "NO PAYMENT DUE ON " + loan.Id + ".";
                return false;
            }

            return TryPay(loan, Math.Min(loan.Payment, loan.Balance), out message);
        }

        public static bool TryPayOff(Loan loan, out string message)
        {
            return TryPay(loan, loan == null ? 0 : loan.Balance, out message);
        }

        public static void OnNewDay(int day)
        {
            foreach (var loan in loans.ToList())
            {
                if (loan.Balance <= 1 || day < loan.NextDay)
                {
                    continue;
                }

                TryCollect(loan, day);
            }
        }

        private static void TryCollect(Loan loan, int day)
        {
            loan.NextDay = day + Math.Max(1, Main.Settings.PaymentIntervalDays);
            var due = Math.Min(loan.Payment, loan.Balance);
            if (Main.Settings.AutoCollectPayments &&
                Inventory.Instance != null &&
                Inventory.Instance.PlayerMoney >= due &&
                Inventory.Instance.RemoveMoney(due))
            {
                ApplyCredit(loan, due);
                Main.Log("Auto-collected " + Money(due) + " on " + loan.Id);
                return;
            }

            loan.Missed++;
            var fee = Math.Round(loan.Payment * (Main.Settings.LateFeePercent / 100f));
            loan.Balance += fee;
            loan.History.Add("Missed payment " + loan.Missed + ", late fee " + Money(fee));
            CreditBureau.Adjust(-30, "Missed " + loan.Id);
            if (loan.Missed >= Main.Settings.MissedBeforeBlock)
            {
                CreditBureau.Adjust(-15, "Past due " + loan.Id);
            }

            Main.Warning(loan.Id + " missed a payment. Late fee " + Money(fee) + ".");
        }

        private static void ApplyCredit(Loan loan, double amount)
        {
            var due = Math.Min(loan.Payment, loan.Balance);
            var payoff = amount >= loan.Balance - 1;
            var onTime = amount + 0.5 >= due;
            loan.Balance = Math.Max(0, loan.Balance - amount);
            loan.Missed = 0;
            if (onTime || payoff)
            {
                loan.NextDay = GameClock.CurrentDay() + Math.Max(1, Main.Settings.PaymentIntervalDays);
            }

            loan.History.Add("Paid " + Money(amount) + ", balance " + Money(loan.Balance));
            if (payoff)
            {
                CreditBureau.Adjust(20, "Paid off " + loan.Id);
                loans.Remove(loan);
            }
            else if (onTime)
            {
                CreditBureau.Adjust(8, "On-time " + loan.Id);
            }
            else
            {
                CreditBureau.Adjust(3, "Partial " + loan.Id);
            }
        }

        public static JObject ToSave()
        {
            return new JObject
            {
                ["version"] = 1,
                ["nextId"] = nextId,
                ["credit"] = CreditBureau.Score,
                ["loans"] = JArray.FromObject(loans)
            };
        }

        public static void FromSave(JObject? data)
        {
            loans.Clear();
            nextId = 1001;
            CreditBureau.Reset(CreditBureau.Default);
            if (data == null)
            {
                return;
            }

            nextId = data.Value<int?>("nextId") ?? 1001;
            CreditBureau.Reset(data.Value<int?>("credit") ?? CreditBureau.Default);
            if (!(data["loans"] is JArray array))
            {
                return;
            }

            foreach (var token in array)
            {
                var loan = token.ToObject<Loan>();
                if (loan != null && !string.IsNullOrEmpty(loan.Id))
                {
                    loans.Add(loan);
                }
            }
        }
    }
}
