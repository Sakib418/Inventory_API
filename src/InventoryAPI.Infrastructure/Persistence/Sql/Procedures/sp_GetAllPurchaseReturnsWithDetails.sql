


CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllPurchaseReturnsWithDetails]
@PurchaseReturnID INT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        PR.PurchaseReturnID,
		P.PurchaseID,
        PR.PurchaseReturnNo,
		P.InvoiceNo PurchaseNo,
        PR.ReturnDate,
        PR.Reason,
        PR.UserID,
        PRD.PRDetailID,
        PRD.ProductID,
        PRD.Quantity,
        PRD.UnitPrice,
        PRD.Subtotal,
		item.ProductDescription
    FROM PurchaseReturns PR
    INNER JOIN PurchaseReturnDetails PRD
    ON PR.PurchaseReturnID = PRD.PurchaseReturnID
	INNER JOIN Purchases P 
	ON PR.PurchaseID = P.PurchaseID
	INNER JOIN Products item
	ON PRD.ProductID = item.ProductID
	WHERE (PRD.PurchaseReturnID = @PurchaseReturnID OR @PurchaseReturnID = 0)
    ORDER BY PR.ReturnDate DESC, PR.PurchaseReturnID, PRD.PRDetailID;
END


