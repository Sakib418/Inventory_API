-- Trial balance: every account's net balance for the period, in the Debit or the Credit column,
-- with a total row. Because every voucher posts equal debits and credits, the totals agree.
--
-- Each AccountTransactions leg is assigned to one account:
--   RefType 'GL'                          -> that GeneralLedger account
--   RefType 'Customer'                    -> "Accounts Receivable (Customers)", one control line
--   RefType 'Supplier'                    -> "Accounts Payable (Suppliers)", one control line
--   any other RefType whose RefID is a GeneralLedger account (manual vouchers post e.g.
--   RefType 'Expense' with the expense ledger as RefID) -> that GeneralLedger account
--   anything else                         -> "Unclassified (<RefType>)", so it stays visible
--                                            and the totals still agree
-- Previously only RefType 'GL' legs were counted: the customer/supplier legs of every sale and
-- purchase were dropped, so the report could never balance. It also showed gross turnover
-- (all debits and all credits per account) instead of net balances.
--
-- Opening balances held on Customers/Suppliers/GeneralLedger are not posted vouchers and are not
-- included. The result shape (Company, Comapny_Address, LedgerID, LedgerName, LedgerType, Debit,
-- Credit, SortOrder) is unchanged for the report catalog.
CREATE OR ALTER PROCEDURE [dbo].[usp_GetTrialBalance]
(
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    WITH legs AS
    (
        SELECT
            k.AccountKey,
            k.LedgerID,
            k.LedgerName,
            k.LedgerType,
            Signed = CASE WHEN t.DrCrType = 'Dr' THEN t.Amount ELSE -t.Amount END
        FROM dbo.AccountTransactions t
        LEFT JOIN dbo.GeneralLedger g
               ON g.LedgerID = t.RefID AND t.RefType NOT IN ('Customer', 'Supplier')
        CROSS APPLY
        (
            SELECT
                AccountKey = CASE
                    WHEN g.LedgerID IS NOT NULL   THEN CONCAT('GL:', g.LedgerID)
                    WHEN t.RefType = 'Customer'   THEN 'AR'
                    WHEN t.RefType = 'Supplier'   THEN 'AP'
                    ELSE CONCAT('X:', t.RefType) END,
                LedgerID   = g.LedgerID,
                LedgerName = CASE
                    WHEN g.LedgerID IS NOT NULL   THEN g.LedgerName
                    WHEN t.RefType = 'Customer'   THEN N'Accounts Receivable (Customers)'
                    WHEN t.RefType = 'Supplier'   THEN N'Accounts Payable (Suppliers)'
                    ELSE CONCAT(N'Unclassified (', ISNULL(t.RefType, N'none'), N')') END,
                LedgerType = CASE
                    WHEN g.LedgerID IS NOT NULL   THEN g.LedgerType
                    WHEN t.RefType = 'Customer'   THEN N'Asset'
                    WHEN t.RefType = 'Supplier'   THEN N'Liability'
                    ELSE N'Suspense' END
        ) k
        WHERE (@FromDate IS NULL OR t.TransDate >= @FromDate)
          AND (@ToDate   IS NULL OR t.TransDate <= @ToDate)
    ),
    accounts AS
    (
        SELECT AccountKey, LedgerID, LedgerName, LedgerType, Net = SUM(Signed)
        FROM legs
        GROUP BY AccountKey, LedgerID, LedgerName, LedgerType
    ),
    balances AS
    (
        SELECT
            LedgerID,
            LedgerName,
            LedgerType,
            Debit     = CASE WHEN Net > 0 THEN Net  ELSE 0 END,
            Credit    = CASE WHEN Net < 0 THEN -Net ELSE 0 END,
            SortOrder = 0
        FROM accounts
        WHERE Net <> 0
    )
    SELECT
        Company         = (SELECT TOP 1 CompanyName FROM dbo.Company),
        Comapny_Address = (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10) + 'Tel : ' + Phone
                                        + CHAR(13) + CHAR(10) + 'Email : ' + Email FROM dbo.Company),
        TB.*
    FROM
    (
        SELECT LedgerID, LedgerName, LedgerType, Debit, Credit, SortOrder FROM balances
        UNION ALL
        SELECT NULL, N'Total', N'TOTAL', ISNULL(SUM(Debit), 0), ISNULL(SUM(Credit), 0), 1 FROM balances
    ) AS TB
    ORDER BY TB.SortOrder, TB.LedgerType, TB.LedgerName;
END;
