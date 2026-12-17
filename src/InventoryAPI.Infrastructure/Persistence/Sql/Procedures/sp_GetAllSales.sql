-- exec [dbo].[sp_GetAllSales] 23
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllSales]
    @SaleID INT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Distinct
        s.SaleID,
        s.InvoiceNo,
        s.CustomerID,
        s.SaleDate,
        s.Subtotal,
        s.Discount,
        s.VAT,
        s.GrandTotal,
        s.PaidAmount,
        s.DueAmount,
        s.UserID,
        sd.SaleDetailID,
        sd.ProductID,
        sd.Quantity,
        sd.UnitPrice,
        sd.LineTotal
    FROM Sales s
    INNER JOIN SaleDetails sd ON s.SaleID = sd.SaleID
    INNER JOIN SalesWiseGRNDetails GRN ON GRN.ProductID  = Sd.ProductID 
    WHERE (s.SaleID = @SaleID OR @SaleID = 0);
END;


--select * from SaleDetails where SaleID =23
----select * from Sales
--select * from SalesWiseGRNDetails where SalesInvoiceID =23

