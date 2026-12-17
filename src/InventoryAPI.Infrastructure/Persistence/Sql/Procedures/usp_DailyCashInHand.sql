
--Exec [dbo].[usp_DailyCashInHand]
CREATE OR ALTER PROCEDURE [dbo].[usp_DailyCashInHand]
(
    @ReportDate DATE = NULL  -- optional, default = today
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @ReportDate IS NULL
        SET @ReportDate = CAST(dbo.fn_BusinessNow() AS DATE);

    -- Get all cash ledgers
    ;WITH CashLedgers AS
    (
        SELECT LedgerID, LedgerName
        FROM GeneralLedger
        WHERE LedgerType='Asset' --
        AND LedgerName LIKE 'Cash%'  -- only cash ledgers
    ),
    -- Opening balance per ledger
    Opening AS
    (
        SELECT 
            l.LedgerID,
            l.LedgerName,
            COALESCE(SUM(CASE WHEN t.DrCrType='Dr' THEN t.Amount ELSE -t.Amount END),0) AS OpeningCash
        FROM CashLedgers l
        LEFT JOIN AccountTransactions t
            ON t.PaymentLedger = l.LedgerID
           AND CAST(t.TransDate AS DATE) < @ReportDate
           AND t.PaymentMethod='Cash'
        GROUP BY l.LedgerID, l.LedgerName
    ),
    -- Cash received during the day
    CashIn AS
    (
        SELECT 
            l.LedgerID,
            COALESCE(SUM(CASE WHEN t.DrCrType='Dr' THEN t.Amount ELSE 0 END),0) AS CashReceived
        FROM CashLedgers l
        LEFT JOIN AccountTransactions t
            ON t.PaymentLedger = l.LedgerID
           AND CAST(t.TransDate AS DATE) = @ReportDate
           AND t.PaymentMethod='Cash'
           AND t.DrCrType='Dr'
        GROUP BY l.LedgerID
    ),
    -- Cash paid during the day
    CashOut AS
    (
        SELECT 
            l.LedgerID,
            COALESCE(SUM(CASE WHEN t.DrCrType='Cr' THEN t.Amount ELSE 0 END),0) AS CashPaid
        FROM CashLedgers l
        LEFT JOIN AccountTransactions t
            ON t.PaymentLedger = l.LedgerID
           AND CAST(t.TransDate AS DATE) = @ReportDate
           AND t.PaymentMethod='Cash'
           AND t.DrCrType='Cr'
        GROUP BY l.LedgerID
    )
    -- Final report
    SELECT
        o.LedgerID,
        o.LedgerName,
        o.OpeningCash,
        ci.CashReceived,
        co.CashPaid,
        (o.OpeningCash + ci.CashReceived - co.CashPaid) AS ClosingCash
    FROM Opening o
    LEFT JOIN CashIn ci ON o.LedgerID = ci.LedgerID
    LEFT JOIN CashOut co ON o.LedgerID = co.LedgerID
    ORDER BY o.LedgerName;
END;


--select * from AccountTransactions

