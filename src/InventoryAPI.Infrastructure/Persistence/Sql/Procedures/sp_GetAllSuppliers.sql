-- Every supplier with OutstandingBalance = opening balance + what we owe the supplier: Cr (purchases) - Dr (payments, returns).
-- Previously a supplier with no ledger rows lost the opening balance (OpeningBalance + NULL
-- became NULL, then 0), and suppliers were signed Dr - Cr, the wrong way round. The API
-- computes the same figure in SupplierService; the stored OutstandingBalance column is not maintained.
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllSuppliers]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.SupplierID,
        s.SupplierName,
        s.Phone,
        s.Email,
        s.Address,
        s.OpeningBalance,
        s.CreatedBy,
        s.CreateAt,
        OutstandingBalance = ISNULL(s.OpeningBalance, 0)
            + ISNULL((SELECT SUM(CASE WHEN t.DrCrType = 'Cr' THEN t.Amount ELSE -t.Amount END)
                      FROM dbo.AccountTransactions t
                      WHERE t.RefType = 'Supplier' AND t.RefID = s.SupplierID), 0)
    FROM dbo.Suppliers s
    ORDER BY s.SupplierID DESC; -- latest first
END
