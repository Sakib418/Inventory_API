
--Exec [dbo].[sp_GetSalesDetailByInvoiceID] 23
CREATE OR ALTER PROCEDURE [dbo].[sp_GetSalesDetailByInvoiceID]
    @SaleID INT
AS
BEGIN
    SET NOCOUNT ON;
	
		SELECT Distinct
		s.SaleDate,p.ProductDescription ,p.Size
		 ,p.ProductCode ,p.Model,
		SD.Quantity ,PR.InvoiceNo GRNNo,
		-- The price the customer paid per unit (UnitPrice less the line's ItemDiscount %), which is
		-- what a refund may not exceed; the sales-return screen fills its refund price from this.
		UnitPrice = ROUND(sd.UnitPrice * (100 - ISNULL(sd.ItemDiscount, 0)) / 100, 2),
		sd.LineTotal , sd.ItemDiscount
		,s.GrandTotal , S.Discount TotalDiscount,PR.PurchaseID GRNId,sd.SaleDetailID SaleDetailID,
		p.ProductID
		FROM Sales s
		INNER JOIN SaleDetails sd ON sd.SaleID = s.SaleID
		INNER JOIN Customers c ON s.CustomerID = c.CustomerID
		INNER JOIN Products p ON sd.ProductID = p.ProductID
		-- Only the batches THIS invoice drew from; joining on product alone listed every batch the
		-- product was ever sold from, on any invoice, and sales returns were credited to the wrong one.
		INNER JOIN SalesWiseGRNDetails GRN ON GRN.SalesInvoiceID = S.SaleID AND GRN.ProductID = sd.ProductID
		INNER JOIN Purchases PR ON PR.PurchaseID = GRN.PurchaseID  and GRN.ProductID = P.ProductID 
		WHERE s.SaleID = @SaleID
END



--Exec [dbo].[sp_GetSalesDetailByInvoiceID] 23

--select * from [dbo].[SaleDetails] where ProductID =1006
----select * from [dbo].[PurchaseDetails] where ProductID =1006
----select * from Products where ProductID =1006
--select * from SalesWiseGRNDetails  where ProductID =1006

