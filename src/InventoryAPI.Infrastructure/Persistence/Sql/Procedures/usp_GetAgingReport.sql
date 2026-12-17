-- How long each customer's (or supplier's) unpaid balance has been owed, as of @AsOfDate.
--
-- Payments settle the OLDEST debts first: every charge (a customer's sale, a supplier's purchase)
-- is matched against everything paid or returned so far, in date order, and only the part still
-- unpaid is aged, in the bucket of its own date. The opening balance counts as the oldest debt
-- (90+ days). Previously each day's net movement was bucketed by its own date, so a payment
-- today showed as a negative "0-30 days" next to the old invoice it had actually cleared.
--
-- TotalOutstanding = OpeningBalance + every charge - every payment; the buckets add up to it when
-- it is positive. A party in credit (paid more than owed) shows a negative total and empty
-- buckets. Columns (and their "Dyes" spelling) are unchanged for the report catalog.
CREATE OR ALTER PROCEDURE [dbo].[usp_GetAgingReport]
(
    @RefType VARCHAR(20),      -- 'Customer' or 'Supplier'
    @AsOfDate DATE = NULL      -- Optional, default = today
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @RefType NOT IN ('Customer', 'Supplier')
        THROW 50010, 'Invalid RefType. Must be Customer or Supplier.', 1;

    IF @AsOfDate IS NULL
        SET @AsOfDate = CAST(dbo.fn_BusinessNow() AS DATE);

    -- A customer owes on debits (sales); we owe a supplier on credits (purchases).
    DECLARE @ChargeSide CHAR(2) = CASE @RefType WHEN 'Customer' THEN 'Dr' ELSE 'Cr' END;

    WITH Parties AS
    (
        SELECT RefID = CustomerID, RefName = CustomerName, OpeningBalance = ISNULL(OpeningBalance, 0)
        FROM dbo.Customers WHERE @RefType = 'Customer'
        UNION ALL
        SELECT SupplierID, SupplierName, ISNULL(OpeningBalance, 0)
        FROM dbo.Suppliers WHERE @RefType = 'Supplier'
    ),
    Legs AS
    (
        SELECT t.RefID, t.TransactionID, t.TransDate, t.Amount,
               IsCharge = CASE WHEN t.DrCrType = @ChargeSide THEN 1 ELSE 0 END
        FROM dbo.AccountTransactions t
        WHERE t.RefType = @RefType AND t.TransDate <= @AsOfDate
          -- A deleted document's vouchers and their reversals cancel out; leaving them in would let
          -- the reversing credit "pay" some other, older charge.
          AND NOT EXISTS (SELECT 1 FROM dbo.DocumentVouchers d
                          WHERE d.ReversalVoucherNo IS NOT NULL
                            AND (d.VoucherNo = t.VoucherNo OR d.ReversalVoucherNo = t.VoucherNo))
    ),
    Charges AS              -- the opening balance first (oldest), then every charge in date order
    (
        SELECT RefID, TransactionID = 0, TransDate = CAST('1900-01-01' AS DATE), Amount = OpeningBalance
        FROM Parties WHERE OpeningBalance > 0
        UNION ALL
        SELECT RefID, TransactionID, TransDate, Amount FROM Legs WHERE IsCharge = 1
    ),
    Settled AS              -- everything that reduces the debt: payments, returns, a credit opening balance
    (
        SELECT p.RefID,
               Paid = ISNULL((SELECT SUM(l.Amount) FROM Legs l WHERE l.RefID = p.RefID AND l.IsCharge = 0), 0)
                    + CASE WHEN p.OpeningBalance < 0 THEN -p.OpeningBalance ELSE 0 END
        FROM Parties p
    ),
    Unpaid AS               -- the part of each charge that the payments, applied oldest first, have not covered
    (
        SELECT c.RefID, c.TransDate,
               Outstanding = CASE
                   WHEN c.Running - s.Paid <= 0        THEN 0
                   WHEN c.Running - s.Paid >= c.Amount THEN c.Amount
                   ELSE c.Running - s.Paid END
        FROM (
            SELECT *, Running = SUM(Amount) OVER (PARTITION BY RefID ORDER BY TransDate, TransactionID
                                                  ROWS UNBOUNDED PRECEDING)
            FROM Charges
        ) c
        INNER JOIN Settled s ON s.RefID = c.RefID
    ),
    Buckets AS
    (
        SELECT RefID,
               B0_30   = SUM(CASE WHEN DATEDIFF(DAY, TransDate, @AsOfDate) BETWEEN 0  AND 30 THEN Outstanding ELSE 0 END),
               B31_60  = SUM(CASE WHEN DATEDIFF(DAY, TransDate, @AsOfDate) BETWEEN 31 AND 60 THEN Outstanding ELSE 0 END),
               B61_90  = SUM(CASE WHEN DATEDIFF(DAY, TransDate, @AsOfDate) BETWEEN 61 AND 90 THEN Outstanding ELSE 0 END),
               B90plus = SUM(CASE WHEN DATEDIFF(DAY, TransDate, @AsOfDate) > 90              THEN Outstanding ELSE 0 END)
        FROM Unpaid
        GROUP BY RefID
    ),
    Totals AS
    (
        SELECT p.RefID,
               Total = p.OpeningBalance
                     + ISNULL((SELECT SUM(CASE WHEN l.IsCharge = 1 THEN l.Amount ELSE -l.Amount END)
                               FROM Legs l WHERE l.RefID = p.RefID), 0)
        FROM Parties p
    )
    SELECT
        Company         = (SELECT TOP 1 CompanyName FROM dbo.Company),
        Comapny_Address = (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10) + 'Tel : ' + Phone
                                        + CHAR(13) + CHAR(10) + 'Email : ' + Email FROM dbo.Company),
        p.RefID,
        p.RefName,
        p.OpeningBalance,
        [0_30_Dyes]        = ISNULL(b.B0_30, 0),
        [31_60_Dyes]       = ISNULL(b.B31_60, 0),
        [61_90_Dyes]       = ISNULL(b.B61_90, 0),
        [90_plus_Dyes]     = ISNULL(b.B90plus, 0),
        TotalOutstanding   = t.Total
    FROM Parties p
    INNER JOIN Totals t ON t.RefID = p.RefID
    LEFT JOIN Buckets b ON b.RefID = p.RefID
    WHERE t.Total <> 0
    ORDER BY t.Total DESC;
END
