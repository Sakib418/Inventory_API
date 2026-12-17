-- Every customer with OutstandingBalance = opening balance + what the customer owes us: Dr (sales) - Cr (payments, returns).
-- Previously a customer with no ledger rows lost the opening balance (OpeningBalance + NULL
-- became NULL, then 0). The API
-- computes the same figure in CustomerService; the stored OutstandingBalance column is not maintained.
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllCustomers]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.CustomerID,
        c.CustomerName,
        c.Phone,
        c.Email,
        c.Address,
        c.OpeningBalance,
        ISNULL(c.CreditPeriod, 0) AS CreditPeriod,
        ISNULL(c.CreditLimit, 0)  AS CreditLimit,
        c.CreatedBy,
        c.CreateAt,
        OutstandingBalance = ISNULL(c.OpeningBalance, 0)
            + ISNULL((SELECT SUM(CASE WHEN t.DrCrType = 'Dr' THEN t.Amount ELSE -t.Amount END)
                      FROM dbo.AccountTransactions t
                      WHERE t.RefType = 'Customer' AND t.RefID = c.CustomerID), 0)
    FROM dbo.Customers c
    ORDER BY c.CustomerID DESC; -- latest first
END
