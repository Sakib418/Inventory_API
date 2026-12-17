--EXEC [dbo].[sp_GetPurchaseDetailByPurchaseID] 1013
CREATE OR ALTER PROCEDURE [dbo].[sp_GetPurchaseDetailByPurchaseID]
    @PurchaseID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
		s.PurchaseDate,p.ProductDescription ,p.Size
		 ,p.ProductCode ,p.Model, p.ProductID,
		SD.Quantity ,sd.UnitPrice ,sd.LineTotal,s.InvoiceNo
		,s.GrandTotal,sd.PurchaseDetailID
		FROM Purchases s
		INNER JOIN PurchaseDetails sd ON sd.PurchaseID = s.PurchaseID
		INNER JOIN Suppliers c ON s.SupplierID = c.SupplierID
		INNER JOIN Products p ON sd.ProductID = p.ProductID
		WHERE s.PurchaseID = @PurchaseID
END;

