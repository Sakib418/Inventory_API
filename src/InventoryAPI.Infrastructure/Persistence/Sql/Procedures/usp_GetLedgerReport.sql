CREATE OR ALTER PROCEDURE [dbo].[usp_GetLedgerReport]
(
    @RefType VARCHAR(20),   -- 'Customer' / 'Supplier' / 'GL'
    @RefID   INT,
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OpeningBalance DECIMAL(18,2) = 0;

    -- Opening Balance 
    IF @RefType = 'Customer'
        SELECT @OpeningBalance = ISNULL(OpeningBalance,0)
        FROM Customers WHERE CustomerID = @RefID;
    ELSE IF @RefType = 'Supplier'
        SELECT @OpeningBalance = ISNULL(OpeningBalance,0)
        FROM Suppliers WHERE SupplierID = @RefID;
    ELSE
        SET @OpeningBalance = 0; -- GL এর Opening Balance থাকলে আলাদা টেবিলে maintain করা যায়

    ;WITH Trans AS
    (
        -- Opening Balance as first row
        SELECT
            TransactionID = 0,
            TransDate     = ISNULL(@FromDate, CAST('1900-01-01' AS DATE)),
            VoucherNo     = 'OPEN',
            Description   = 'Opening Balance',
            TransType     = 'Opening',
            ChequeNo      = NULL,
            ChequeDate    = NULL,
            Debit         = CASE WHEN @OpeningBalance > 0 THEN @OpeningBalance ELSE 0 END,
            Credit        = CASE WHEN @OpeningBalance < 0 THEN ABS(@OpeningBalance) ELSE 0 END
        UNION ALL
        -- Actual Transactions
        SELECT
            t.TransactionID,
            t.TransDate,
            t.VoucherNo,
            t.Description,
            t.TransType,
            t.ChequeNo,
            t.ChequeDate,
            Debit  = CASE WHEN t.DrCrType='Dr' THEN t.Amount ELSE 0 END,
            Credit = CASE WHEN t.DrCrType='Cr' THEN t.Amount ELSE 0 END
        FROM AccountTransactions t
        WHERE 
              (@RefType='GL' AND t.PaymentLedger=@RefID)
           OR (@RefType='Customer' AND t.RefType='Customer' AND t.RefID=@RefID)
           OR (@RefType='Supplier' AND t.RefType='Supplier' AND t.RefID=@RefID)
           OR (@RefType='Cash Transfer' AND t.RefType='Cash Transfer' AND t.PaymentLedger=@RefID)
           OR (@RefType='GL'  AND t.RefType='GL' AND t.RefID=@RefID)
          AND (@FromDate IS NULL OR t.TransDate >= @FromDate)
          AND (@ToDate   IS NULL OR t.TransDate <= @ToDate)
    )
    SELECT
        (SELECT CompanyName FROM Company) AS Company,
        (SELECT 'Address : '+Address + CHAR(13)+CHAR(10) +
                'Tel : '+Phone +CHAR(13)+CHAR(10) +
                'Email : '+Email 
         FROM Company) AS Company_Address,

        CASE WHEN @RefType ='Customer' THEN C.CustomerName
             WHEN @RefType ='Supplier' THEN S.SupplierName
             WHEN @RefType ='GL' THEN GL.LedgerName END AS NAME,

        CASE WHEN @RefType ='Customer' THEN C.Address +' |Email :'+ C.Email +' |Phone: '+ C.Phone 
             WHEN @RefType ='Supplier' THEN S.Address +' |Email :'+ S.Email +' |Phone: '+ S.Phone 
             WHEN @RefType ='GL' THEN 'General Ledger' END AS Address,

        t.TransactionID,
        t.TransDate,
        t.VoucherNo,
        t.Description,
        t.TransType,
        ISNULL(t.ChequeNo,'') AS ChequeNo,
        ISNULL(CONVERT(VARCHAR(10), t.ChequeDate, 120),'') AS ChequeDate,
        t.Debit,
        t.Credit,
        RunningBalance = SUM(t.Debit - t.Credit)
                         OVER (ORDER BY t.TransDate, t.TransactionID
                               ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW)
    FROM Trans t
    LEFT JOIN Customers C ON C.CustomerID = @RefID AND @RefType='Customer'
    LEFT JOIN Suppliers S ON S.SupplierID = @RefID AND @RefType='Supplier'
    LEFT JOIN GeneralLedger GL ON GL.LedgerID = @RefID AND @RefType='GL'
    ORDER BY t.TransDate, t.TransactionID;

END;


