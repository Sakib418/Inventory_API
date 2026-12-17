-- Profit and loss for a period, as an income statement:
--
--   Income        each Income ledger, net (Sales Income less Sales Return)
--   Cost of Sales Cost of Goods Sold: the purchase cost of the units sold in the period, less the
--                 cost of units customers returned in the period
--   Gross Profit  Income - Cost of Sales
--   Expense       each operating Expense ledger (rent, salaries, ...)
--   Net Result    Net Profit = Gross Profit - Expenses
--
-- Previously every purchase was expensed in full through the "Purchase" ledger, so a period in
-- which stock was bought showed a loss however profitably it sold, and manual expense vouchers
-- (RefType 'Expense') were left out. Purchase (16) and Purchase Return (17) are stock movements,
-- not expenses of the period; their effect now arrives through Cost of Goods Sold.
--
-- Unit cost: a sold unit is costed at the purchase price of the batch it was allocated to
-- (SalesWiseGRNDetails -> PurchaseDetails.UnitPrice, averaged over that purchase's lines of the
-- product). Units with no allocation (sales recorded before allocations existed) use the
-- product's average purchase price. Returned units go back at the cost of the batch they were
-- returned to (GRNID), else the average. Purchase-level discount and VAT are not spread into the
-- unit cost. VAT collected on sales still sits in Sales Income (there is no VAT ledger yet).
CREATE OR ALTER PROCEDURE [dbo].[usp_GetProfitAndLoss]
(
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @FromDate IS NULL SET @FromDate = '1900-01-01';
    IF @ToDate   IS NULL SET @ToDate   = CAST(dbo.fn_BusinessNow() AS DATE);

    DECLARE @Revenue DECIMAL(18,2), @Cogs DECIMAL(18,2), @Expenses DECIMAL(18,2);

    -- Ledger legs of the period, assigned to their GeneralLedger account (as the trial balance
    -- does: RefType 'GL', or another non-party RefType whose RefID is a ledger).
    DECLARE @Ledgers TABLE (Section NVARCHAR(20), LedgerName NVARCHAR(200), Amount DECIMAL(18,2));

    INSERT INTO @Ledgers (Section, LedgerName, Amount)
    SELECT
        CASE g.LedgerType WHEN 'Income' THEN N'Income' ELSE N'Expense' END,
        g.LedgerName,
        SUM(CASE
                WHEN g.LedgerType = 'Income' THEN CASE WHEN t.DrCrType = 'Cr' THEN t.Amount ELSE -t.Amount END
                ELSE                              CASE WHEN t.DrCrType = 'Dr' THEN t.Amount ELSE -t.Amount END
            END)
    FROM dbo.AccountTransactions t
    INNER JOIN dbo.GeneralLedger g
            ON g.LedgerID = t.RefID AND t.RefType NOT IN ('Customer', 'Supplier')
    WHERE t.TransDate >= @FromDate
      AND t.TransDate <= @ToDate
      AND g.LedgerType IN ('Income', 'Expense')
      AND g.LedgerID NOT IN (16, 17)   -- Purchase / Purchase Return: stock, costed through COGS
    GROUP BY g.LedgerType, g.LedgerName;

    SELECT @Revenue  = ISNULL(SUM(Amount), 0) FROM @Ledgers WHERE Section = N'Income';
    SELECT @Expenses = ISNULL(SUM(Amount), 0) FROM @Ledgers WHERE Section = N'Expense';

    -- Cost of goods sold.
    WITH BatchCost AS
    (
        SELECT PurchaseID, ProductID, UnitCost = SUM(Quantity * UnitPrice) / NULLIF(SUM(Quantity), 0)
        FROM dbo.PurchaseDetails
        GROUP BY PurchaseID, ProductID
    ),
    AverageCost AS
    (
        SELECT ProductID, UnitCost = SUM(Quantity * UnitPrice) / NULLIF(SUM(Quantity), 0)
        FROM dbo.PurchaseDetails
        GROUP BY ProductID
    ),
    PeriodSales AS
    (
        SELECT SaleID FROM dbo.Sales
        WHERE CAST(SaleDate AS DATE) BETWEEN @FromDate AND @ToDate
    ),
    AllocatedCost AS        -- units sold out of a known batch
    (
        SELECT Cost = SUM(g.SalesQty * COALESCE(b.UnitCost, a.UnitCost, 0))
        FROM dbo.SalesWiseGRNDetails g
        INNER JOIN PeriodSales s ON s.SaleID = g.SalesInvoiceID
        LEFT JOIN BatchCost b ON b.PurchaseID = g.PurchaseID AND b.ProductID = g.ProductID
        LEFT JOIN AverageCost a ON a.ProductID = g.ProductID
    ),
    UnallocatedCost AS      -- units sold with no batch allocation (older sales)
    (
        SELECT Cost = SUM((d.Sold - ISNULL(al.Allocated, 0)) * ISNULL(a.UnitCost, 0))
        FROM (
            SELECT sd.SaleID, sd.ProductID, Sold = SUM(sd.Quantity)
            FROM dbo.SaleDetails sd
            INNER JOIN PeriodSales s ON s.SaleID = sd.SaleID
            GROUP BY sd.SaleID, sd.ProductID
        ) d
        LEFT JOIN (
            SELECT SalesInvoiceID, ProductID, Allocated = SUM(SalesQty)
            FROM dbo.SalesWiseGRNDetails
            GROUP BY SalesInvoiceID, ProductID
        ) al ON al.SalesInvoiceID = d.SaleID AND al.ProductID = d.ProductID
        LEFT JOIN AverageCost a ON a.ProductID = d.ProductID
        WHERE d.Sold > ISNULL(al.Allocated, 0)
    ),
    ReturnedCost AS         -- units customers brought back in the period
    (
        SELECT Cost = SUM(r.Quantity * COALESCE(b.UnitCost, a.UnitCost, 0))
        FROM dbo.SalesReturnDetails r
        INNER JOIN dbo.SalesReturns sr ON sr.SalesReturnID = r.SalesReturnID
        LEFT JOIN BatchCost b ON b.PurchaseID = r.GRNID AND b.ProductID = r.ProductID
        LEFT JOIN AverageCost a ON a.ProductID = r.ProductID
        WHERE CAST(sr.ReturnDate AS DATE) BETWEEN @FromDate AND @ToDate
    )
    SELECT @Cogs = ROUND(
              ISNULL((SELECT Cost FROM AllocatedCost), 0)
            + ISNULL((SELECT Cost FROM UnallocatedCost), 0)
            - ISNULL((SELECT Cost FROM ReturnedCost), 0), 2);

    SELECT
        Company         = (SELECT TOP 1 CompanyName FROM dbo.Company),
        Comapny_Address = (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10) + 'Tel : ' + Phone
                                        + CHAR(13) + CHAR(10) + 'Email : ' + Email FROM dbo.Company),
        Section, LedgerName, Amount
    FROM
    (
        SELECT SectionOrder = 1, Section, LedgerName, Amount FROM @Ledgers WHERE Section = N'Income'
        UNION ALL
        SELECT 2, N'Cost of Sales', N'Cost of Goods Sold', @Cogs
        UNION ALL
        SELECT 3, N'Gross Profit',  N'Gross Profit', @Revenue - @Cogs
        UNION ALL
        SELECT 4, Section, LedgerName, Amount FROM @Ledgers WHERE Section = N'Expense'
        UNION ALL
        SELECT 5, N'Net Result',    N'Net Profit', @Revenue - @Cogs - @Expenses
    ) pl
    ORDER BY pl.SectionOrder, pl.LedgerName;
END;
