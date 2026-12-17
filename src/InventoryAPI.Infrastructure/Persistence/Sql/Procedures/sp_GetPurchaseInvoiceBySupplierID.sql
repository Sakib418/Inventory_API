
--EXEC [dbo].[sp_GetPurchaseInvoiceBySupplierID] 8
CREATE OR ALTER PROCEDURE [dbo].[sp_GetPurchaseInvoiceBySupplierID]
    @SupplierID INT
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH CTE_Purchases (
        PurchaseID
    ) AS (
        SELECT P.PurchaseID FROM Purchases P
        INNER JOIN PurchaseDetails PD ON PD.PurchaseID = P.PurchaseID
        AND PD.BalanceQty > 0
    )
    

    SELECT DISTINCT P.InvoiceNo,p.PurchaseID, P.PurchaseDate
	FROM Purchases P
	INNER JOIN CTE_Purchases CP ON CP.PurchaseID = P.PurchaseID
	WHERE SupplierID = @SupplierID
    ORDER BY P.PurchaseDate
END



