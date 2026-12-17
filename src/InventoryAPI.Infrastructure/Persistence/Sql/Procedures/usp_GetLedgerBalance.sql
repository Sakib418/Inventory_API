CREATE OR ALTER PROCEDURE [dbo].[usp_GetLedgerBalance]
(
  @AsOnDate DATE=NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    -- Step 1: Opening Balance Collect
    ;WITH OpeningBalances AS
    (
        SELECT 'Customer' AS RefType, CustomerID AS RefID, ISNULL(OpeningBalance,0) AS OpeningBalance
        FROM Customers
        UNION ALL
        SELECT 'Supplier', SupplierID, ISNULL(OpeningBalance,0)
        FROM Suppliers
        UNION ALL
        SELECT 'GL', LedgerID, ISNULL(OpeningBalance,0)
        FROM GeneralLedger
    ),

    -- Step 2: Transaction Balance
    LedgerBalances AS
    (
        SELECT 
            t.RefType,
            t.RefID,
            SUM(CASE WHEN t.DrCrType='Dr' THEN t.Amount ELSE -t.Amount END) AS Balance
        FROM AccountTransactions t
        WHERE (@AsOnDate IS NULL OR t.TransDate <= @AsOnDate)
        GROUP BY t.RefType, t.RefID
    ),

    -- Step 3: Merge Opening + Transaction
    Combined AS
    (
        SELECT 
            ob.RefType,
            ob.RefID,
            ISNULL(ob.OpeningBalance,0) + ISNULL(lb.Balance,0) AS Balance
        FROM OpeningBalances ob
        LEFT JOIN LedgerBalances lb 
               ON ob.RefType = lb.RefType AND ob.RefID = lb.RefID
    )

    -- Step 4: Final Output
    SELECT 
        (SELECT CompanyName  FROM Company) Company,
        (SELECT 'Address : ' + Address + CHAR(13)+CHAR(10) + 
                'Tel : ' + Phone + CHAR(13)+CHAR(10) + 
                'Email : ' + Email   
         FROM Company) Comapny_Address,

        CASE 
            WHEN c.RefType='GL' AND g.LedgerType='Asset' THEN 'Asset'
            WHEN c.RefType='GL' AND g.LedgerType='Liability' THEN 'Liability'
            WHEN c.RefType='GL' AND g.LedgerType IN ('Income','Others Income') THEN 'Income'
            WHEN c.RefType='GL' AND g.LedgerType IN ('Expense','Contra Income','Contra Expense') THEN 'Expense'
            WHEN c.RefType='Customer' THEN 'Asset'
            WHEN c.RefType='Supplier' THEN 'Liability'
            ELSE 'Other'
        END AS BalanceType,

        COALESCE(g.LedgerName, cu.CustomerName, s.SupplierName, 'Unknown') AS LedgerName,

        CASE 
            WHEN (c.RefType='GL' AND g.LedgerType IN ('Income','Others Income'))
                 OR c.RefType='Supplier'
            THEN -c.Balance
            ELSE c.Balance
        END AS Balance

    FROM Combined c
    LEFT JOIN GeneralLedger g ON c.RefType='GL' AND c.RefID = g.LedgerID
    LEFT JOIN Customers cu ON c.RefType='Customer' AND c.RefID = cu.CustomerID
    LEFT JOIN Suppliers s ON c.RefType='Supplier' AND c.RefID = s.SupplierID

    ORDER BY BalanceType, LedgerName;

END;


