using System;
using System.Collections.Generic;
using System.Linq;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Infrastructure.Reports
{
    /// <summary>
    /// Hand-crafted report definitions for the free export path. These mirror the
    /// existing SSRS RDL designs (same stored procedures, columns, grouping and totals)
    /// so they render the same content without a report server.
    ///
    /// To add a report: register a <see cref="ReportDefinition"/> with its stored
    /// procedure and a <see cref="ReportColumn"/> per visible field. The renderers turn
    /// that definition into Excel/PDF/Word automatically.
    ///
    /// The "Sample" report is self-contained (no database/SP) for quick pipeline testing.
    /// </summary>
    public class ReportCatalog : IReportCatalog
    {
        private readonly Dictionary<string, ReportDefinition> _reports;

        public ReportCatalog()
        {
            _reports = new[]
            {
                BuildSampleReport(),
                BuildStockDetailsReport(),
                BuildAgingReport(),
                BuildLedgerBalanceReport(),
                BuildLedgerReport(),
                BuildProfitAndLossReport(),
                BuildTrialBalanceReport(),
                BuildSalesInvoiceReport(),
                BuildQuotationReport(),
                BuildPurchaseDetailsReport(),
                BuildSalesDetailsReport(),
                BuildStockMovementReport(),
            }.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlyList<ReportDefinition> All() => _reports.Values.ToList();

        public ReportDefinition? Find(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            return _reports.TryGetValue(name.Trim(), out var def) ? def : null;
        }

        // ------------------------------------------------------------------
        // Sample test report — no SP, fixed data. Confirms Excel/PDF/Word
        // generation works without the database.
        // GET /api/reports/export?reportName=Sample&format=excel
        // ------------------------------------------------------------------
        private static ReportDefinition BuildSampleReport()
        {
            var rows = new List<Dictionary<string, object?>>
            {
                Row(1, "Widget A", "Hardware", 12, 9.50m,   new DateTime(2026, 1, 5)),
                Row(2, "Widget B", "Hardware", 5,  19.99m,  new DateTime(2026, 1, 9)),
                Row(3, "Gadget X", "Electronics", 8, 124.00m, new DateTime(2026, 2, 1)),
                Row(4, "Gadget Y", "Electronics", 3, 349.95m, new DateTime(2026, 2, 14)),
                Row(5, "Bolt M6",  "Fasteners", 500, 0.12m, new DateTime(2026, 3, 3)),
            };

            foreach (var r in rows)
            {
                r["Company"] = "Inventory Demo Co.";
                r["Comapny_Address"] = "Address : 123 Demo Street\nTel : +880 1000 000000\nEmail : demo@inventory.test";
                r["LineTotal"] = Convert.ToDecimal(r["Quantity"]) * Convert.ToDecimal(r["UnitPrice"]);
            }

            return new ReportDefinition
            {
                Name = "Sample",
                Title = "Sample Test Report",
                StoredProcedure = null,
                StaticRows = rows,
                Columns = new List<ReportColumn>
                {
                    new("ProductId",   "ID",         ReportColumnType.Integer, width: 1),
                    new("ProductName", "Product",    ReportColumnType.Text,    width: 3),
                    new("Category",    "Category",   ReportColumnType.Text,    width: 2),
                    new("Quantity",    "Qty",        ReportColumnType.Integer, width: 1, total: true),
                    new("UnitPrice",   "Unit Price", ReportColumnType.Decimal, width: 2),
                    new("LineTotal",   "Line Total", ReportColumnType.Decimal, width: 2, total: true),
                    new("AddedOn",     "Added On",   ReportColumnType.Date,    width: 2),
                }
            };

            static Dictionary<string, object?> Row(int id, string name, string category, int qty, decimal price, DateTime added)
                => new(StringComparer.OrdinalIgnoreCase)
                {
                    ["ProductId"] = id,
                    ["ProductName"] = name,
                    ["Category"] = category,
                    ["Quantity"] = qty,
                    ["UnitPrice"] = price,
                    ["AddedOn"] = added,
                };
        }

        // ------------------------------------------------------------------
        // Stock Details — backed by sp_Product_Stock (no parameters).
        // ------------------------------------------------------------------
        private static ReportDefinition BuildStockDetailsReport() => new()
        {
            Name = "StockDetails",
            Title = "Stock Details Report",
            StoredProcedure = "sp_Product_Stock",
            Columns = new List<ReportColumn>
            {
                new(ReportColumn.RowNumberField, "#",      ReportColumnType.Integer, width: 1),
                new("ProductCode",        "Code",          ReportColumnType.Text,    width: 2),
                new("ProductDescription", "Product",       ReportColumnType.Text,    width: 5),
                new("SIH",                "Stock In Hand", ReportColumnType.Decimal, width: 2, total: true, format: "#,##0.##"),
            }
        };

        // ==================================================================
        // Reports replicating the existing SSRS RDL designs
        // ==================================================================

        // RptAgingReport.rdl — usp_GetAgingReport (@RefType, @AsOfDate)
        // The first column header mirrors the RDL's "=Parameters!RefType.Value & "" Name""",
        // so it renders as "Customer Name" / "Supplier Name" depending on the RefType passed.
        private static ReportDefinition BuildAgingReport() => new()
        {
            Name = "Aging",
            Title = "Aging Report",
            StoredProcedure = "usp_GetAgingReport",
            Columns = new List<ReportColumn>
            {
                new("RefName",          "{RefType} Name",    ReportColumnType.Text,    width: 4),
                new("OpeningBalance",   "Opening Balance",   ReportColumnType.Decimal, width: 2),
                new("0_30_Dyes",        "0 - 30 Days",       ReportColumnType.Decimal, width: 2),
                new("31_60_Dyes",       "31 - 60 Days",      ReportColumnType.Decimal, width: 2),
                new("61_90_Dyes",       "61 - 90 Days",      ReportColumnType.Decimal, width: 2),
                new("90_plus_Dyes",     "Over 90 Days",      ReportColumnType.Decimal, width: 2),
                new("TotalOutstanding", "Total Outstanding", ReportColumnType.Decimal, width: 2),
            }
        };

        // RptLedgerBalance.rdl — usp_GetLedgerBalance (@AsOnDate), grouped by BalanceType
        private static ReportDefinition BuildLedgerBalanceReport() => new()
        {
            Name = "LedgerBalance",
            Title = "Ledger Balance Report",
            StoredProcedure = "usp_GetLedgerBalance",
            GroupByField = "BalanceType",
            Columns = new List<ReportColumn>
            {
                new("LedgerName", "Ledger Name", ReportColumnType.Text,    width: 5),
                new("Balance",    "Balance",     ReportColumnType.Decimal, width: 2, total: true),
            }
        };

        // RptLedgerReport.rdl — usp_GetLedgerReport (@RefType, @RefID, @FromDate, @ToDate)
        // NOTE: this SP aliases the address column as "Company_Address" (no typo).
        private static ReportDefinition BuildLedgerReport() => new()
        {
            Name = "Ledger",
            Title = "Ledger Report",
            StoredProcedure = "usp_GetLedgerReport",
            CompanyAddressField = "Company_Address",
            HeaderFields = new List<ReportField> { new("Account", "NAME") }, // whose ledger this is
            Columns = new List<ReportColumn>
            {
                new("TransDate",       "Trans Date",      ReportColumnType.Date,    width: 2, format: "dd-MMM-yyyy"),
                new("Description",     "Description",     ReportColumnType.Text,    width: 4),
                new("TransType",       "Trans Type",      ReportColumnType.Text,    width: 2),
                new("Debit",           "Debit",           ReportColumnType.Decimal, width: 2),
                new("Credit",          "Credit",          ReportColumnType.Decimal, width: 2),
                new("RunningBalance",  "Running Balance", ReportColumnType.Decimal, width: 2),
            }
        };

        // RptProfitAndLoss.rdl — usp_GetProfitAndLoss (@FromDate, @ToDate), grouped by Section
        private static ReportDefinition BuildProfitAndLossReport() => new()
        {
            Name = "ProfitAndLoss",
            Title = "Profit & Loss Report",
            StoredProcedure = "usp_GetProfitAndLoss",
            GroupByField = "Section",
            SummaryGroups = { "Gross Profit", "Net Result" }, // results, not sections
            Columns = new List<ReportColumn>
            {
                new("LedgerName", "Ledger Name", ReportColumnType.Text,    width: 5),
                new("Amount",     "Amount",      ReportColumnType.Decimal, width: 2), // sections carry their own Gross/Net rows; a grand total of all rows is meaningless
            }
        };

        // RptTrialBalance.rdl — usp_GetTrialBalance (@FromDate, @ToDate), grouped by LedgerType
        // The SP appends the totals as its own "TOTAL" group, printed as a result line.
        private static ReportDefinition BuildTrialBalanceReport() => new()
        {
            Name = "TrialBalance",
            Title = "Trial Balance Sheet",
            StoredProcedure = "usp_GetTrialBalance",
            GroupByField = "LedgerType",
            SummaryGroups = { "TOTAL" },
            Columns = new List<ReportColumn>
            {
                new("LedgerName", "Ledger Name", ReportColumnType.Text,    width: 5),
                new("Debit",      "Debit",       ReportColumnType.Decimal, width: 2),
                new("Credit",     "Credit",      ReportColumnType.Decimal, width: 2),
            }
        };

        // RptSalesInvoiceReport.rdl — usp_GetInvoiceReport (@InvoiceNo or @SaleID), invoice layout
        private static ReportDefinition BuildSalesInvoiceReport() => new()
        {
            Name = "SalesInvoice",
            Title = "Sale Invoice",
            StoredProcedure = "usp_GetInvoiceReport",
            Layout = ReportLayout.Invoice,
            MetaFields = new List<ReportField>
            {
                new("Invoice",  "InvoiceNo"),
                new("Date",     "SaleDate", ReportColumnType.Date, "dd-MMM-yyyy"),
                new("Customer", "CustomerName"),
                new("Address",  "Address"),
                new("Phone",    "Phone"),
            },
            Columns = new List<ReportColumn>
            {
                new(ReportColumn.RowNumberField, "#",                  ReportColumnType.Integer, width: 1),
                new("ProductDescription",        "Product Description", ReportColumnType.Text,    width: 5),
                new("Size",                      "Size",                ReportColumnType.Text,    width: 1),
                new("Model",                     "Model",               ReportColumnType.Text,    width: 2),
                new("MeasureUnit",               "Unit",                ReportColumnType.Text,    width: 1),
                new("Quantity",                  "Qty",                 ReportColumnType.Decimal, width: 1, format: "#,##0.##"), // "Quantity" wrapped mid-word in the narrow column
                new("UnitPrice",                 "Unit Price",          ReportColumnType.Decimal, width: 2),
                // The line's own discount (a percentage); LineTotal is net of it. The RDL repeated the
                // sale-level discount amount on every line here, which read as a per-line discount.
                new("ItemDiscount",              "Disc %",              ReportColumnType.Decimal, width: 1, format: "#,##0.##"),
                new("LineTotal",                 "Line Total",          ReportColumnType.Decimal, width: 2),
            },
            SummaryFields = new List<ReportField>
            {
                new("Subtotal",          "Subtotal",         ReportColumnType.Decimal, "#,##0.00"),
                new("Discount",          "Discount",         ReportColumnType.Decimal, "#,##0.00"),
                new("VAT",               "VAT",              ReportColumnType.Decimal, "#,##0.00"),
                new("Grand Total",       "GrandTotal",       ReportColumnType.Decimal, "#,##0.00"),
                new("Paid Amount",       "PaidAmount",       ReportColumnType.Decimal, "#,##0.00"),
                new("Due Amount",        "DueAmount",        ReportColumnType.Decimal, "#,##0.00"),
                new("Total Outstanding", "TotalOutstanding", ReportColumnType.Decimal, "#,##0.00"),
            }
        };

        // usp_GetQuotationReport (@QuotationHeaderID), invoice layout: the quotation PDF the
        // quotation screen opens and can attach to an email.
        private static ReportDefinition BuildQuotationReport() => new()
        {
            Name = "Quotation",
            Title = "Quotation",
            StoredProcedure = "usp_GetQuotationReport",
            Layout = ReportLayout.Invoice,
            MetaFields = new List<ReportField>
            {
                new("Quotation", "QuotationNo"),
                new("Date",      "QuotationDate", ReportColumnType.Date, "dd-MMM-yyyy"),
                new("Customer",  "CustomerName"),
                new("Address",   "Address"),
                new("Phone",     "Phone"),
            },
            Columns = new List<ReportColumn>
            {
                new(ReportColumn.RowNumberField, "#",                   ReportColumnType.Integer, width: 1),
                new("ProductDescription",        "Product Description", ReportColumnType.Text,    width: 5),
                new("Size",                      "Size",                ReportColumnType.Text,    width: 1),
                new("Model",                     "Model",               ReportColumnType.Text,    width: 2),
                new("MeasureUnit",               "Unit",                ReportColumnType.Text,    width: 1),
                new("Quantity",                  "Qty",                 ReportColumnType.Decimal, width: 1, format: "#,##0.##"), // "Quantity" wrapped mid-word in the narrow column
                new("UnitPrice",                 "Unit Price",          ReportColumnType.Decimal, width: 2),
                new("LineTotal",                 "Line Total",          ReportColumnType.Decimal, width: 2),
            },
            SummaryFields = new List<ReportField>
            {
                new("Subtotal",    "Subtotal",   ReportColumnType.Decimal, "#,##0.00"),
                new("VAT %",       "VatPercent", ReportColumnType.Decimal, "#,##0.##"),
                new("VAT",         "VatAmount",  ReportColumnType.Decimal, "#,##0.00"),
                new("Grand Total", "GrandTotal", ReportColumnType.Decimal, "#,##0.00"),
            }
        };

        // ==================================================================
        // Detail reports that have stored procedures but no SSRS RDL.
        // Faithful table layouts built from the SP output columns.
        // ==================================================================

        // usp_GetPurchaseDetailsReport (@FromDate, @ToDate)
        private static ReportDefinition BuildPurchaseDetailsReport() => new()
        {
            Name = "PurchaseDetails",
            Title = "Purchase Details Report",
            StoredProcedure = "usp_GetPurchaseDetailsReport",
            Columns = new List<ReportColumn>
            {
                new("PurchaseDate",       "Date",         ReportColumnType.Date,    width: 2),
                new("InvoiceNo",          "GRN No",       ReportColumnType.Text,    width: 2.6),
                new("SupplierInvoiceNo",  "Supplier Inv", ReportColumnType.Text,    width: 2),
                new("SupplierName",       "Supplier",     ReportColumnType.Text,    width: 3),
                new("ProductDescription", "Product",      ReportColumnType.Text,    width: 3),
                new("PurchaseQty",        "Qty",          ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("UnitPrice",          "Unit Price",   ReportColumnType.Decimal, width: 2),
                new("PurchaseLineTotal",  "Line Total",   ReportColumnType.Decimal, width: 2, total: true),
                new("ReturnQty",          "Ret Qty",      ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("ReturnAmount",       "Ret Amount",   ReportColumnType.Decimal, width: 2, total: true),
                new("NetQty",             "Net Qty",      ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("NetLineTotal",       "Net Total",    ReportColumnType.Decimal, width: 2, total: true),
            }
        };

        // usp_GetSalesDetailsReport (@FromDate, @ToDate)
        private static ReportDefinition BuildSalesDetailsReport() => new()
        {
            Name = "SalesDetails",
            Title = "Sale Details Report",
            StoredProcedure = "usp_GetSalesDetailsReport",
            Columns = new List<ReportColumn>
            {
                new("SaleDate",           "Date",       ReportColumnType.Date,    width: 2),
                new("InvoiceNo",          "Invoice",    ReportColumnType.Text,    width: 2.6),
                new("CustomerName",       "Customer",   ReportColumnType.Text,    width: 3),
                new("ProductDescription", "Product",    ReportColumnType.Text,    width: 3),
                new("Model",              "Model",      ReportColumnType.Text,    width: 2),
                new("Size",               "Size",       ReportColumnType.Text,    width: 1),
                new("Quantity",           "Qty",        ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("UnitPrice",          "Unit Price", ReportColumnType.Decimal, width: 2),
                new("ItemDiscount",       "Disc %",     ReportColumnType.Decimal, width: 1, format: "#,##0.##"), // a percentage: summing it is meaningless
                new("LineTotal",          "Line Total", ReportColumnType.Decimal, width: 2, total: true),
                new("ReturnQty",          "Ret Qty",    ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("ReturnAmount",       "Ret Amount", ReportColumnType.Decimal, width: 2, total: true),
                new("NetQty",             "Net Qty",    ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("NetAmount",          "Net Amount", ReportColumnType.Decimal, width: 2, total: true),
            }
        };

        // usp_GetStockDetailsReport (no parameters) — richer per-GRN stock movement &
        // reorder status. Registered as "StockMovement" so it doesn't collide with the
        // sp_Product_Stock-backed "StockDetails" report above.
        private static ReportDefinition BuildStockMovementReport() => new()
        {
            Name = "StockMovement",
            Title = "Stock Movement Report",
            StoredProcedure = "usp_GetStockDetailsReport",
            Columns = new List<ReportColumn>
            {
                new("ProductDescription",     "Product",      ReportColumnType.Text,    width: 4),
                new("PurchaseInvoiceNo",      "GRN No",       ReportColumnType.Text,    width: 2.6),
                new("PurchaseDate",           "Purchase Date", ReportColumnType.Date,   width: 2),
                new("TotalPurchaseQty",       "Purchased",    ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("TotalPurchaseReturnQty", "Pur. Return",  ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("TotalSalesQty",          "Sold",         ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("TotalSalesReturnQty",    "Sale Return", ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("SIH",                    "In Hand",      ReportColumnType.Decimal, width: 1, total: true, format: "#,##0.##"),
                new("ROLStatus",              "Product Status", ReportColumnType.Text,  width: 2), // the product's, not the batch's
            }
        };
    }
}
