-- Quantity still available in each purchase batch (GRN) of a product.
--
-- A batch is a (PurchaseID, ProductID) pair. What is left in it is
--     PurchaseDetails.BalanceQty      bought on that purchase, less what went back to the supplier
--   - SalesWiseGRNDetails.SalesQty    sold out of it
--   + SalesReturnDetails.Quantity     sold out of it and since returned by the customer (GRNID = PurchaseID)
--
-- This is the single definition of batch availability: the sale/return guards and the batch
-- picker (sp_GetPurchaseByItemID) all read it, so they cannot disagree.
CREATE OR ALTER FUNCTION [dbo].[fn_GetBatchAvailability]
(
    @ProductID INT
)
RETURNS TABLE
AS
RETURN
    SELECT
        pd.PurchaseID,
        pd.ProductID,
        SUM(ISNULL(pd.BalanceQty, 0))
          - ISNULL((SELECT SUM(g.SalesQty)
                    FROM dbo.SalesWiseGRNDetails g
                    WHERE g.PurchaseID = pd.PurchaseID AND g.ProductID = pd.ProductID), 0)
          + ISNULL((SELECT SUM(r.Quantity)
                    FROM dbo.SalesReturnDetails r
                    WHERE r.GRNID = pd.PurchaseID AND r.ProductID = pd.ProductID), 0) AS AvailableQty
    FROM dbo.PurchaseDetails pd
    WHERE pd.ProductID = @ProductID
    GROUP BY pd.PurchaseID, pd.ProductID;
