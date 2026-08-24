using System;
using System.Collections.Generic;
using DV.CashRegister;
using DV.Printers;
using DV.ServicePenalty.UI;
using TMPro;
using UnityEngine;

namespace DVBANK
{
    public class BankDeskScreen : DisplayScreen
    {
        private enum Page
        {
            Menu,
            Apply,
            ConfirmApply,
            Collect,
            PickLoan,
            PayRegister,
            Account,
            Notice
        }

        private enum LoanAction
        {
            Pay,
            Payoff
        }

        private static readonly string[] MenuOptions =
        {
            "APPLY FOR LOAN",
            "MAKE PAYMENT",
            "PAY OFF LOAN",
            "ACCOUNT"
        };

        private CareerManagerMainScreen? main;
        private CareerManagerFeePayingScreen? feePay;
        private CashRegisterCareerManager? cashReg;
        private MoneyPrinter? printer;
        private PrinterController? paperPrinter;
        private readonly List<TextMeshPro> left = new List<TextMeshPro>();
        private readonly List<TextMeshPro> right = new List<TextMeshPro>();
        private readonly List<string> savedLeft = new List<string>();
        private readonly List<string> savedRight = new List<string>();
        private Color regular = Color.green;
        private Color highlight = Color.white;
        private bool bound;
        private bool registerLive;
        private double registerCost;

        private Page page = Page.Menu;
        private int selected;
        private int scroll;
        private int productIndex;
        private int loanIndex;
        private LoanAction loanAction;
        private string notice = string.Empty;

        private void Start()
        {
            EnsureBound();
        }

        public override void Activate(IDisplayScreen previousScreen)
        {
            EnsureBound();
            StopRegister();
            page = Page.Menu;
            selected = 0;
            scroll = 0;
            notice = string.Empty;
            Paint();
        }

        public override void Disable()
        {
            StopRegister();
            ClearRows();
            Restore();
        }

        public override void HandleInputAction(InputAction input)
        {
            var stayOnBank = true;
            switch (input)
            {
                case InputAction.Up:
                    Move(-1);
                    break;
                case InputAction.Down:
                    Move(1);
                    break;
                case InputAction.Confirm:
                    Confirm();
                    break;
                case InputAction.PrintInfo:
                    PrintPapers();
                    break;
                case InputAction.Cancel:
                    stayOnBank = !LeaveBank();
                    break;
            }

            if (stayOnBank)
            {
                Paint();
            }
        }

        private void Move(int delta)
        {
            var count = OptionCount();
            if (count <= 0)
            {
                return;
            }

            selected = (selected + delta + count) % count;
        }

        private int OptionCount()
        {
            switch (page)
            {
                case Page.Menu:
                    return MenuOptions.Length;
                case Page.Apply:
                    return BankManager.Products.Length;
                case Page.PickLoan:
                    return PickCount();
                default:
                    return 0;
            }
        }

        private void Confirm()
        {
            switch (page)
            {
                case Page.Menu:
                    OpenMenuChoice();
                    break;
                case Page.Apply:
                    productIndex = selected;
                    page = Page.ConfirmApply;
                    selected = 0;
                    break;
                case Page.ConfirmApply:
                    if (!BankManager.CanApply(BankManager.Products[productIndex], out notice))
                    {
                        page = Page.Notice;
                    }
                    else
                    {
                        page = Page.Collect;
                    }

                    selected = 0;
                    break;
                case Page.Collect:
                    DispenseLoan();
                    break;
                case Page.PickLoan:
                    loanIndex = PickLoanIndex(selected);
                    BeginPay();
                    break;
                case Page.PayRegister:
                    FinishPay();
                    break;
                case Page.Account:
                case Page.Notice:
                    page = Page.Menu;
                    selected = 0;
                    break;
            }
        }

        private bool LeaveBank()
        {
            switch (page)
            {
                case Page.Menu:
                    Exit();
                    return true;
                case Page.ConfirmApply:
                    page = Page.Apply;
                    selected = productIndex;
                    break;
                case Page.Collect:
                    page = Page.ConfirmApply;
                    selected = 0;
                    break;
                case Page.PayRegister:
                    StopRegister();
                    if (BankManager.Loans.Count > 1)
                    {
                        page = Page.PickLoan;
                        selected = loanIndex;
                    }
                    else
                    {
                        page = Page.Menu;
                        selected = 0;
                    }

                    break;
                default:
                    page = Page.Menu;
                    selected = 0;
                    break;
            }

            return false;
        }

        private void OpenMenuChoice()
        {
            switch (selected)
            {
                case 0:
                    page = Page.Apply;
                    selected = 0;
                    break;
                case 1:
                    if (!BankManager.HasPaymentDue)
                    {
                        notice = "NO PAYMENT DUE.";
                        page = Page.Notice;
                        selected = 0;
                        break;
                    }

                    OpenLoanPage(LoanAction.Pay);
                    break;
                case 2:
                    OpenLoanPage(LoanAction.Payoff);
                    break;
                default:
                    page = Page.Account;
                    selected = 0;
                    break;
            }
        }

        private void OpenLoanPage(LoanAction action)
        {
            loanAction = action;
            if (BankManager.Loans.Count == 0)
            {
                notice = "NO OPEN LOANS.";
                page = Page.Notice;
                return;
            }

            if (action == LoanAction.Pay && !BankManager.HasPaymentDue)
            {
                notice = "NO PAYMENT DUE.";
                page = Page.Notice;
                return;
            }

            var dueCount = 0;
            var onlyDue = -1;
            for (var i = 0; i < BankManager.Loans.Count; i++)
            {
                if (action == LoanAction.Payoff || BankManager.IsDue(BankManager.Loans[i]))
                {
                    dueCount++;
                    onlyDue = i;
                }
            }

            if (action == LoanAction.Pay && dueCount == 0)
            {
                notice = "NO PAYMENT DUE.";
                page = Page.Notice;
                return;
            }

            if (dueCount == 1)
            {
                loanIndex = onlyDue;
                BeginPay();
                return;
            }

            page = Page.PickLoan;
            selected = 0;
        }

        private Loan? CurrentLoan()
        {
            if (loanIndex < 0 || loanIndex >= BankManager.Loans.Count)
            {
                return null;
            }

            return BankManager.Loans[loanIndex];
        }

        private int PickCount()
        {
            if (loanAction == LoanAction.Payoff)
            {
                return BankManager.Loans.Count;
            }

            var count = 0;
            for (var i = 0; i < BankManager.Loans.Count; i++)
            {
                if (BankManager.IsDue(BankManager.Loans[i]))
                {
                    count++;
                }
            }

            return count;
        }

        private int PickLoanIndex(int pick)
        {
            var seen = 0;
            for (var i = 0; i < BankManager.Loans.Count; i++)
            {
                if (loanAction == LoanAction.Pay && !BankManager.IsDue(BankManager.Loans[i]))
                {
                    continue;
                }

                if (seen == pick)
                {
                    return i;
                }

                seen++;
            }

            return -1;
        }

        private Loan? PickLoanAt(int pick)
        {
            var index = PickLoanIndex(pick);
            if (index < 0 || index >= BankManager.Loans.Count)
            {
                return null;
            }

            return BankManager.Loans[index];
        }

        private void DispenseLoan()
        {
            var product = BankManager.Products[productIndex];
            if (!BankManager.TryOpenLoan(product, out var loan, out notice) || loan == null)
            {
                page = Page.Notice;
                return;
            }

            BankPapers.PrintDisclosure(paperPrinter, product);
            if (TryPrintCash(product.Principal))
            {
                notice = loan.Id + " TAKE CASH AND THE APR PAPER.";
            }
            else if (BankManager.Wallet() >= 0 && InventoryAdd(product.Principal))
            {
                notice = loan.Id + " CASH ADDED TO WALLET.";
            }
            else
            {
                notice = loan.Id + " OPENED. CASH SLOT JAMMED.";
            }

            page = Page.Notice;
        }

        private void BeginPay()
        {
            var loan = CurrentLoan();
            if (loan == null)
            {
                notice = "NO OPEN LOANS.";
                page = Page.Notice;
                return;
            }

            if (loanAction == LoanAction.Pay && !BankManager.IsDue(loan))
            {
                notice = "NO PAYMENT DUE ON " + loan.Id + ".";
                page = Page.Notice;
                return;
            }

            registerCost = loanAction == LoanAction.Payoff
                ? loan.Balance
                : Math.Min(loan.Payment, loan.Balance);
            if (registerCost < 1)
            {
                notice = loan.Id + " IS ALREADY CLEAR.";
                page = Page.Notice;
                return;
            }

            page = Page.PayRegister;
            StartRegister(registerCost);
        }

        private void FinishPay()
        {
            var loan = CurrentLoan();
            if (loan == null)
            {
                StopRegister();
                notice = "NO OPEN LOANS.";
                page = Page.Notice;
                return;
            }

            if (cashReg == null)
            {
                StopRegister();
                notice = "CASH SLOT MISSING.";
                page = Page.Notice;
                return;
            }

            if (!cashReg.Buy())
            {
                notice = "INSERT WALLET. NEED " + BankManager.Money(cashReg.GetRemainingCost()) + " MORE.";
                return;
            }

            StopRegister();
            BankManager.RecordPayment(loan, registerCost, out notice);
            BankPapers.PrintPaymentReceipt(paperPrinter, loan, registerCost);
            page = Page.Notice;
        }

        private void StartRegister(double cost)
        {
            StopRegister();
            if (cashReg == null)
            {
                Main.Warning("DV Bank could not find the Career Manager cash slot.");
                return;
            }

            cashReg.SetTotalCost(cost);
            cashReg.CashAdded += OnCashAdded;
            registerLive = true;
        }

        private void StopRegister()
        {
            if (cashReg == null)
            {
                registerLive = false;
                return;
            }

            if (registerLive)
            {
                cashReg.CashAdded -= OnCashAdded;
                registerLive = false;
            }

            try
            {
                cashReg.ClearCurrentTransaction();
            }
            catch
            {
            }
        }

        private void OnCashAdded()
        {
            Paint();
        }

        private bool TryPrintCash(double amount)
        {
            if (printer == null || amount < 1)
            {
                return false;
            }

            try
            {
                var notes = printer.PrintMoney(amount);
                return notes != null;
            }
            catch (Exception ex)
            {
                Main.Warning("Cash printer failed: " + ex.Message);
                return false;
            }
        }

        private static bool InventoryAdd(double amount)
        {
            return DV.InventorySystem.Inventory.Instance != null &&
                   DV.InventorySystem.Inventory.Instance.AddMoney(amount);
        }

        private void Exit()
        {
            StopRegister();
            ClearRows();
            Restore();
            if (main != null)
            {
                main.screenSwitcher.SetActiveDisplay(main);
            }
        }

        private void EnsureBound()
        {
            if (bound)
            {
                return;
            }

            main = GetComponentInParent<CareerManagerMainScreen>()
                   ?? transform.parent?.GetComponentInChildren<CareerManagerMainScreen>(true);
            if (main == null)
            {
                Main.Warning("DV Bank could not find the Career Manager screen.");
                return;
            }

            regular = main.screenSwitcher.REGULAR_COLOR;
            highlight = main.screenSwitcher.HIGHLIGHTED_COLOR;
            BindMachine();
            CollectLines();
            bound = left.Count > 0;
            if (!bound)
            {
                Main.Warning("DV Bank could not find Career Manager text lines.");
            }
        }

        private void BindMachine()
        {
            var root = transform.parent != null ? transform.parent.gameObject : gameObject;
            feePay = root.GetComponentInChildren<CareerManagerFeePayingScreen>(true);
            cashReg = feePay != null
                ? feePay.cashReg
                : root.GetComponentInChildren<CashRegisterCareerManager>(true);
            if (cashReg != null)
            {
                printer = cashReg.GetComponent<MoneyPrinter>() ?? cashReg.GetComponentInChildren<MoneyPrinter>(true);
            }

            if (printer == null)
            {
                printer = root.GetComponentInChildren<MoneyPrinter>(true);
            }

            paperPrinter = root.GetComponentInChildren<CareerManagerFeesScreen>(true)?.feePrinter
                           ?? root.GetComponentInChildren<CareerManagerLicensesScreen>(true)?.licensePrinter
                           ?? root.GetComponentInChildren<PrinterController>(true);
        }

        private void PrintPapers()
        {
            var printed = false;
            switch (page)
            {
                case Page.Apply:
                    printed = BankPapers.PrintDisclosure(paperPrinter, BankManager.Products[selected]);
                    break;
                case Page.ConfirmApply:
                case Page.Collect:
                    printed = BankPapers.PrintDisclosure(paperPrinter, BankManager.Products[productIndex]);
                    break;
                case Page.PickLoan:
                case Page.PayRegister:
                    printed = BankPapers.PrintStatement(paperPrinter, CurrentLoan());
                    break;
                default:
                    printed = BankPapers.PrintCreditReport(paperPrinter);
                    break;
            }

            if (!printed && page != Page.PayRegister)
            {
                notice = "PRINTER BUSY OR MISSING.";
            }
        }

        private void CollectLines()
        {
            left.Clear();
            right.Clear();
            if (main == null)
            {
                return;
            }

            var root = main.title != null ? main.title.transform.parent : main.transform;
            var lhs = new List<(int index, TextMeshPro text)>();
            var rhs = new List<(int index, TextMeshPro text)>();
            foreach (var tmp in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                var name = tmp.gameObject.name;
                if (name.StartsWith("line", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(name.Substring(4), out var lineIndex))
                {
                    lhs.Add((lineIndex, tmp));
                }
                else if (name.StartsWith("value", StringComparison.OrdinalIgnoreCase) &&
                         int.TryParse(name.Substring(5), out var valueIndex))
                {
                    rhs.Add((valueIndex, tmp));
                }
            }

            lhs.Sort((a, b) => a.index.CompareTo(b.index));
            rhs.Sort((a, b) => a.index.CompareTo(b.index));
            var count = Math.Max(lhs.Count, rhs.Count);
            for (var i = 0; i < count; i++)
            {
                left.Add(i < lhs.Count ? lhs[i].text : null!);
                right.Add(i < rhs.Count ? rhs[i].text : null!);
            }

            if (left.Count >= 4)
            {
                Snapshot();
                return;
            }

            left.Clear();
            right.Clear();
            AddFallback(main.title);
            AddFallback(main.fees);
            AddFallback(main.licenses);
            AddFallback(main.ownedVehicles);
            AddFallback(main.stats);
            Snapshot();
        }

        private void AddFallback(TextMeshPro? text)
        {
            if (text == null)
            {
                return;
            }

            left.Add(text);
            right.Add(null!);
        }

        private void Snapshot()
        {
            savedLeft.Clear();
            savedRight.Clear();
            for (var i = 0; i < left.Count; i++)
            {
                savedLeft.Add(left[i] != null ? left[i].text : string.Empty);
                savedRight.Add(i < right.Count && right[i] != null ? right[i].text : string.Empty);
            }
        }

        private void Restore()
        {
            for (var i = 0; i < left.Count; i++)
            {
                SetText(left[i], i < savedLeft.Count ? savedLeft[i] : string.Empty, false);
                SetText(i < right.Count ? right[i] : null, i < savedRight.Count ? savedRight[i] : string.Empty, false);
            }
        }

        private void Paint()
        {
            if (!bound)
            {
                EnsureBound();
            }

            ClearRows();
            switch (page)
            {
                case Page.Menu:
                    PaintMenu();
                    break;
                case Page.Apply:
                    PaintApply();
                    break;
                case Page.ConfirmApply:
                    PaintConfirmApply();
                    break;
                case Page.Collect:
                    PaintCollect();
                    break;
                case Page.PickLoan:
                    PaintPickLoan();
                    break;
                case Page.PayRegister:
                    PaintPayRegister();
                    break;
                case Page.Account:
                    PaintAccount();
                    break;
                case Page.Notice:
                    PaintNotice();
                    break;
            }
        }

        private void PaintMenu()
        {
            SetRow(0, "DV BANK", CreditBureau.Score + " " + CreditBureau.Rating, false);
            SetRow(1, "APR " + CreditBureau.Apr().ToString("0.00") + "%", "PRINT CREDIT FILE", false);
            PaintOptions(2, MenuOptions, MenuRight);
        }

        private void PaintApply()
        {
            SetRow(0, "NEW LOAN", "APR " + CreditBureau.Apr().ToString("0.00") + "%", false);
            SetRow(1, "AVAILABLE " + BankManager.Money(CreditBureau.Available()), "PRINT DISCLOSURE", false);
            PaintOptions(2, BankManager.Products.Length, i => BankManager.Products[i].Name, ProductRight);
        }

        private static string ProductRight(int index)
        {
            var product = BankManager.Products[index];
            if (product.Principal > CreditBureau.Available())
            {
                return "OVER LIMIT";
            }

            return BankManager.Money(product.Principal);
        }

        private void PaintConfirmApply()
        {
            var product = BankManager.Products[productIndex];
            var apr = CreditBureau.Apr();
            var payment = BankManager.QuotePayment(product.Principal, apr);
            SetRow(0, "CONFIRM LOAN", product.Name, false);
            SetRow(1, "CASH OUT", BankManager.Money(product.Principal), false);
            SetRow(2, "APR", apr.ToString("0.00") + "%", false);
            SetRow(3, "PAYMENT", BankManager.Money(payment), false);
            SetRow(4, "PRINT PAPER THEN CONFIRM", string.Empty, true);
        }

        private void PaintCollect()
        {
            var product = BankManager.Products[productIndex];
            SetRow(0, "COLLECT CASH", product.Name, false);
            SetRow(1, "APR " + CreditBureau.Apr().ToString("0.00") + "%", BankManager.Money(product.Principal), false);
            SetRow(2, "PRINT FOR DISCLOSURE", string.Empty, false);
            SetRow(3, "CONFIRM TO DISPENSE NOTES", string.Empty, true);
        }

        private static string MenuRight(int index)
        {
            if (index == 1)
            {
                return BankManager.HasPaymentDue ? "DUE" : "NONE DUE";
            }

            return string.Empty;
        }

        private void PaintPickLoan()
        {
            SetRow(0, loanAction == LoanAction.Pay ? "MAKE PAYMENT" : "PAY OFF LOAN", string.Empty, false);
            SetRow(1, "SELECT ACCOUNT", string.Empty, false);
            PaintOptions(2, PickCount(), i =>
            {
                var loan = PickLoanAt(i);
                return loan != null ? loan.Id : string.Empty;
            }, i =>
            {
                var loan = PickLoanAt(i);
                return loan != null ? BankManager.Money(loan.Balance) : string.Empty;
            });
        }

        private void PaintPayRegister()
        {
            var loan = CurrentLoan();
            var deposited = cashReg != null ? cashReg.DepositedCash : 0;
            var remaining = cashReg != null ? cashReg.GetRemainingCost() : registerCost;
            SetRow(0, loanAction == LoanAction.Payoff ? "PAY OFF" : "PAYMENT", loan != null ? loan.Id : string.Empty, false);
            SetRow(1, "DUE", BankManager.Money(registerCost), false);
            SetRow(2, CareerManagerLocalization.INSERT_WALLET_TO_PAY, string.Empty, remaining > 0);
            SetRow(3, CareerManagerLocalization.DEPOSITED, BankManager.Money(deposited), false);
            SetRow(4, remaining > 0 ? "NEED " + BankManager.Money(remaining) : "CONFIRM TO FINISH", string.Empty, remaining <= 0);
        }

        private void PaintAccount()
        {
            SetRow(0, "SCORE " + CreditBureau.Score + " " + CreditBureau.Rating, "APR " + CreditBureau.Apr().ToString("0.00") + "%", false);
            SetRow(1, "AVAILABLE " + BankManager.Money(CreditBureau.Available()), "DUE " + BankManager.Money(BankManager.Outstanding), false);
            if (BankManager.Loans.Count == 0)
            {
                SetRow(2, "NO OPEN LOANS", string.Empty, false);
                return;
            }

            var rows = Math.Max(1, left.Count - 2);
            EnsureScroll(BankManager.Loans.Count, rows);
            for (var i = 0; i < rows && scroll + i < BankManager.Loans.Count; i++)
            {
                var loan = BankManager.Loans[scroll + i];
                SetRow(2 + i, loan.Id + " " + loan.Product, BankManager.Money(loan.Balance), false);
            }
        }

        private void PaintNotice()
        {
            SetRow(0, "DV BANK", string.Empty, false);
            SetRow(1, notice, string.Empty, false);
            SetRow(2, "CONFIRM TO CONTINUE", string.Empty, true);
        }

        private void PaintOptions(int startRow, string[] options, Func<int, string> rightText)
        {
            PaintOptions(startRow, options.Length, i => options[i], rightText);
        }

        private void PaintOptions(int startRow, int count, Func<int, string> leftText, Func<int, string> rightText)
        {
            var rows = Math.Max(1, left.Count - startRow);
            EnsureScroll(count, rows);
            for (var i = 0; i < rows && scroll + i < count; i++)
            {
                var index = scroll + i;
                SetRow(startRow + i, leftText(index), rightText(index), index == selected);
            }
        }

        private void EnsureScroll(int count, int rows)
        {
            if (selected < scroll)
            {
                scroll = selected;
            }
            else if (selected >= scroll + rows)
            {
                scroll = selected - rows + 1;
            }

            scroll = Math.Max(0, scroll);
        }

        private void ClearRows()
        {
            for (var i = 0; i < left.Count; i++)
            {
                SetText(left[i], string.Empty, false);
                SetText(i < right.Count ? right[i] : null, string.Empty, false);
            }
        }

        private void SetRow(int index, string lhs, string rhs, bool selectedRow)
        {
            if (index < 0 || index >= left.Count)
            {
                return;
            }

            SetText(left[index], lhs, selectedRow);
            SetText(index < right.Count ? right[index] : null, rhs, selectedRow);
        }

        private void SetText(TextMeshPro? text, string value, bool selectedRow)
        {
            if (text == null)
            {
                return;
            }

            text.text = value ?? string.Empty;
            text.color = selectedRow ? highlight : regular;
        }
    }
}
