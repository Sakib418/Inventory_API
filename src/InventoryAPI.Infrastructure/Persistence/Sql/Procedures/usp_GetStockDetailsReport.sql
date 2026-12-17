-- Stock by batch (GRN): bought, returned to the supplier, sold, returned by customers, and what
-- is left, plus each product's reorder status.
--
-- "In Hand" is the batch's availability from fn_GetBatchAvailability, the same figure the posting
-- procedures use (Products.SIH = the sum over a product's batches). The status is the PRODUCT's:
-- it compared each batch with the product's reorder level, so a product without one (0) was
-- always "IN STOCK", even with nothing left.
CREATE OR ALTER PROCEDURE [dbo].[usp_GetStockDetailsReport]
AS
BEGIN
    SET NOCOUNT ON;

    WITH Batches AS
    (
        SELECT
            item.ProductID,
            item.ProductDescription,
            ReorderLevel           = ISNULL(item.ReorderLevel, 0),
            p.PurchaseID,
            PurchaseInvoiceNo      = p.InvoiceNo,
            p.PurchaseDate,
            TotalPurchaseQty       = (SELECT SUM(Quantity) FROM dbo.PurchaseDetails x
                                      WHERE x.PurchaseID = p.PurchaseID AND x.ProductID = item.ProductID),
            TotalPurchaseReturnQty = ISNULL((SELECT SUM(prd.Quantity)
                                             FROM dbo.PurchaseReturns pr
                                             INNER JOIN dbo.PurchaseReturnDetails prd ON prd.PurchaseReturnID = pr.PurchaseReturnID
                                             WHERE pr.PurchaseID = p.PurchaseID AND prd.ProductID = item.ProductID), 0),
            TotalSalesQty          = ISNULL((SELECT SUM(g.SalesQty) FROM dbo.SalesWiseGRNDetails g
                                             WHERE g.PurchaseID = p.PurchaseID AND g.ProductID = item.ProductID), 0),
            TotalSalesReturnQty    = ISNULL((SELECT SUM(r.Quantity) FROM dbo.SalesReturnDetails r
                                             WHERE r.GRNID = p.PurchaseID AND r.ProductID = item.ProductID), 0),
            SIH                    = ISNULL(a.AvailableQty, 0)
        FROM dbo.Products item
        CROSS APPLY dbo.fn_GetBatchAvailability(item.ProductID) a
        INNER JOIN dbo.Purchases p ON p.PurchaseID = a.PurchaseID
    )
    SELECT
    Company         = (SELECT TOP 1 CompanyName FROM dbo.Company),
    Comapny_Address = (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10) + 'Tel : ' + Phone
                                    + CHAR(13) + CHAR(10) + 'Email : ' + Email FROM dbo.Company),
        b.*,
        ProductInHand = SUM(b.SIH) OVER (PARTITION BY b.ProductID),
        ROLStatus = CASE
            WHEN SUM(b.SIH) OVER (PARTITION BY b.ProductID) <= 0 THEN 'OUT OF STOCK'
            WHEN b.ReorderLevel > 0 AND SUM(b.SIH) OVER (PARTITION BY b.ProductID) < b.ReorderLevel / 2 THEN 'VERY LOW'
            WHEN b.ReorderLevel > 0 AND SUM(b.SIH) OVER (PARTITION BY b.ProductID) < b.ReorderLevel THEN 'LOW'
            ELSE 'IN STOCK' END
    FROM Batches b
    ORDER BY b.ProductDescription, b.PurchaseDate, b.PurchaseID;
END
