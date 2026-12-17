-- Purchase batches (GRNs) of a product that still have stock, oldest first, for the sales
-- screen to allocate from. "SIH" here is the batch's remaining quantity, from
-- fn_GetBatchAvailability: the same figure SaveSalesWiseGRNDetail enforces.
--EXEC [dbo].[sp_GetPurchaseByItemID] @ProductID=1006
CREATE OR ALTER PROCEDURE [dbo].[sp_GetPurchaseByItemID]
    @ProductID int = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ITEM.ProductDescription,
        P.InvoiceNo AS PurchaseInvoiceNo,
        ITEM.ProductID,
        B.AvailableQty AS SIH,
        P.PurchaseID
    FROM dbo.fn_GetBatchAvailability(@ProductID) B
    INNER JOIN dbo.Purchases P ON P.PurchaseID = B.PurchaseID
    INNER JOIN dbo.Products ITEM ON ITEM.ProductID = B.ProductID
    WHERE B.AvailableQty > 0
    ORDER BY P.PurchaseDate, P.PurchaseID;
END
