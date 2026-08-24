using System;
using System.Collections.Generic;
using DV.Booklets.Rendered;
using DV.Printers;
using DV.RenderTextureSystem;
using DV.RenderTextureSystem.BookletRender;
using DV.Utils;
using TMPro;
using UnityEngine;

namespace DVBANK
{
    internal static class BankPapers
    {
        public static bool PrintCreditReport(PrinterController? printer)
        {
            var lines = new List<ReceiptTemplatePaperData.ReceiptElementData>
            {
                Row("Credit score", CreditBureau.Score + "  " + CreditBureau.Rating),
                Row("Current APR", CreditBureau.Apr().ToString("0.00") + "%"),
                Row("Credit limit", BankManager.Money(CreditBureau.CreditLimit())),
                Row("Available credit", BankManager.Money(CreditBureau.Available())),
                Row("Open loans", BankManager.Loans.Count.ToString()),
                Row("Outstanding", BankManager.Money(BankManager.Outstanding))
            };

            foreach (var loan in BankManager.Loans)
            {
                lines.Add(Row(loan.Id + " " + loan.Product, BankManager.Money(loan.Balance) + "  " + loan.Interest.ToString("0.00") + "%"));
            }

            return PrintReceipt(
                printer,
                "CREDIT REPORT",
                "Available:",
                BankManager.Money(CreditBureau.Available()),
                lines);
        }

        public static bool PrintDisclosure(PrinterController? printer, LoanProduct product)
        {
            if (product == null)
            {
                return false;
            }

            var apr = CreditBureau.Apr();
            var payment = BankManager.QuotePayment(product.Principal, apr);
            var total = payment * Main.Settings.TermPayments;
            var lines = new List<ReceiptTemplatePaperData.ReceiptElementData>
            {
                Row("Product", product.Name),
                Row("Amount financed", BankManager.Money(product.Principal)),
                Row("Annual percentage rate", apr.ToString("0.00") + "%"),
                Row("Finance charge", BankManager.Money(Math.Max(0, total - product.Principal))),
                Row("Payment", BankManager.Money(payment) + " / " + Main.Settings.PaymentIntervalDays + " days"),
                Row("Term", Main.Settings.TermPayments + " payments"),
                Row("Credit score", CreditBureau.Score + "  " + CreditBureau.Rating),
                Row("Debt cap", BankManager.Money(Main.Settings.MaxOutstanding))
            };

            return PrintReceipt(
                printer,
                "LOAN DISCLOSURE",
                "Total of payments:",
                BankManager.Money(total),
                lines);
        }

        public static bool PrintStatement(PrinterController? printer, Loan? loan)
        {
            if (loan == null)
            {
                return PrintCreditReport(printer);
            }

            var lines = new List<ReceiptTemplatePaperData.ReceiptElementData>
            {
                Row("Account", loan.Id + " " + loan.Product),
                Row("Principal", BankManager.Money(loan.Principal)),
                Row("APR", loan.Interest.ToString("0.00") + "%"),
                Row("Balance", BankManager.Money(loan.Balance)),
                Row("Scheduled payment", BankManager.Money(loan.Payment)),
                Row("Next due day", loan.NextDay.ToString()),
                Row("Missed payments", loan.Missed.ToString()),
                Row("Credit score", CreditBureau.Score + "  " + CreditBureau.Rating)
            };

            return PrintReceipt(
                printer,
                "LOAN STATEMENT",
                "Balance due:",
                BankManager.Money(loan.Balance),
                lines);
        }

        public static bool PrintPaymentReceipt(PrinterController? printer, Loan? loan, double paid)
        {
            var lines = new List<ReceiptTemplatePaperData.ReceiptElementData>
            {
                Row("Account", loan != null ? loan.Id + " " + loan.Product : "LOAN"),
                Row("Amount paid", BankManager.Money(paid)),
                Row("Remaining balance", BankManager.Money(loan != null ? loan.Balance : 0)),
                Row("Loan APR", (loan != null ? loan.Interest : CreditBureau.Apr()).ToString("0.00") + "%"),
                Row("Credit score", CreditBureau.Score + "  " + CreditBureau.Rating)
            };

            return PrintReceipt(
                printer,
                "PAYMENT RECEIPT",
                "Amount paid:",
                BankManager.Money(paid),
                lines);
        }

        private static ReceiptTemplatePaperData.ReceiptElementData Row(string name, string value)
        {
            return new ReceiptTemplatePaperData.ReceiptElementData(name, string.Empty, string.Empty, value, null);
        }

        private static bool PrintReceipt(
            PrinterController? printer,
            string title,
            string totalLabel,
            string totalValue,
            List<ReceiptTemplatePaperData.ReceiptElementData> lines)
        {
            if (printer == null || printer.spawnAnchor == null)
            {
                Main.Warning("DV Bank printer is missing.");
                return false;
            }

            if (printer.IsOnCooldown)
            {
                printer.PlayErrorSound();
                return false;
            }

            try
            {
                var bookletPrefab = Resources.Load<GameObject>("ReceiptBooklet");
                var renderPrefab = Resources.Load<GameObject>("ReceiptRender");
                var rts = SingletonBehaviour<RenderTextureSystem>.Instance;
                if (bookletPrefab == null || renderPrefab == null || rts == null)
                {
                    printer.PlayErrorSound();
                    return false;
                }

                var booklet = UnityEngine.Object.Instantiate(
                    bookletPrefab,
                    printer.spawnAnchor.position,
                    printer.spawnAnchor.rotation,
                    WorldMover.OriginShiftParent);
                booklet.name = title;

                var render = UnityEngine.Object.Instantiate(renderPrefab, rts.transform.position, Quaternion.identity);
                var renderer = render.GetComponent<ReceiptBookletRender>();
                var rendered = booklet.GetComponent<RenderedTexturesBase>();
                if (renderer == null || rendered == null)
                {
                    UnityEngine.Object.Destroy(booklet);
                    UnityEngine.Object.Destroy(render);
                    printer.PlayErrorSound();
                    return false;
                }

                Relabel(renderer, title, totalLabel);

                var perPage = Math.Max(1, ReceiptTemplatePaperData.NUMBER_OF_ELEMENTS_PER_PAGE);
                var pages = new List<TemplatePaperData>();
                var totalPages = Math.Max(1, (lines.Count + perPage - 1) / perPage);
                if (lines.Count == 0)
                {
                    pages.Add(new ReceiptTemplatePaperData(totalValue, new List<ReceiptTemplatePaperData.ReceiptElementData>(), "1", "1"));
                }
                else
                {
                    for (var i = 0; i < lines.Count; i += perPage)
                    {
                        var slice = lines.GetRange(i, Math.Min(perPage, lines.Count - i));
                        var page = 1 + i / perPage;
                        pages.Add(new ReceiptTemplatePaperData(totalValue, slice, page.ToString(), totalPages.ToString()));
                    }
                }

                rendered.RegisterTexturesGeneratedEvent(renderer);
                renderer.GenerateTextures(pages.ToArray());
                printer.Print(true);
                return true;
            }
            catch (Exception ex)
            {
                Main.Warning("Paper print failed: " + ex.Message);
                printer.PlayErrorSound();
                return false;
            }
        }

        private static void Relabel(ReceiptBookletRender renderer, string title, string totalLabel)
        {
            var template = renderer.receiptListPageTemplate;
            if (template == null)
            {
                return;
            }

            var skip = new HashSet<TMP_Text>();
            if (template.totalPrice != null)
            {
                skip.Add(template.totalPrice);
            }

            if (template.receiptElements != null)
            {
                foreach (var row in template.receiptElements)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    if (row.name != null)
                    {
                        skip.Add(row.name);
                    }

                    if (row.amount != null)
                    {
                        skip.Add(row.amount);
                    }

                    if (row.pricePerUnit != null)
                    {
                        skip.Add(row.pricePerUnit);
                    }

                    if (row.price != null)
                    {
                        skip.Add(row.price);
                    }
                }
            }

            TextMeshProUGUI? titleTmp = null;
            TextMeshProUGUI? totalTmp = null;
            var titleSize = 0f;
            var nearest = float.MaxValue;
            var totalPos = template.totalPrice != null ? template.totalPrice.transform.position : Vector3.zero;

            foreach (var tmp in template.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null || skip.Contains(tmp))
                {
                    continue;
                }

                var text = tmp.text ?? string.Empty;
                if (text.IndexOf("receipt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.IndexOf("title", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    titleTmp = tmp;
                }
                else if (tmp.fontSize > titleSize)
                {
                    titleSize = tmp.fontSize;
                    titleTmp = titleTmp ?? tmp;
                }

                if (text.IndexOf("total", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.IndexOf("paid", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    totalTmp = tmp;
                }
                else if (template.totalPrice != null && tmp != template.totalPrice)
                {
                    var distance = Vector3.Distance(tmp.transform.position, totalPos);
                    if (distance < nearest)
                    {
                        nearest = distance;
                        totalTmp = totalTmp ?? tmp;
                    }
                }
            }

            if (titleTmp != null)
            {
                titleTmp.text = title;
            }

            if (totalTmp != null)
            {
                totalTmp.text = totalLabel;
            }
        }
    }
}
