-- Sale lines between two dates (inclusive), one row per invoice line, with what customers
-- returned against THAT line.
--
-- Fixed: returns were joined on product and batch only, so every return of a product from a
-- batch was repeated on every sale of it (invoices showed returns they never had, and negative
-- net quantities); a line sold out of two batches was printed twice with its full quantity; and
-- "SaleDate <= @ToDate" compared a datetime with midnight, dropping the last day's sales.
CREATE OR ALTER PROCEDURE [dbo].[usp_GetSalesDetailsReport]
(
    @FromDate DATE,
    @ToDate   DATE
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
    Company         = (SELECT TOP 1 CompanyName FROM dbo.Company),
    Comapny_Address = (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10) + 'Tel : ' + Phone
                                    + CHAR(13) + CHAR(10) + 'Email : ' + Email FROM dbo.Company),
        s.SaleDate,
        cu.CustomerName,
        s.InvoiceNo,
        item.ProductDescription,
        item.Model,
        item.Size,
        item.Code,
        -- The batches the line was sold from, e.g. "P26-12-000001, P26-12-000004".
        GRNNo = STUFF((SELECT DISTINCT ', ' + p.InvoiceNo
                       FROM dbo.SalesWiseGRNDetails g
                       INNER JOIN dbo.Purchases p ON p.PurchaseID = g.PurchaseID
                       WHERE g.SalesInvoiceID = s.SaleID AND g.ProductID = sd.ProductID
                       FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, ''),
        Quantity     = ISNULL(sd.Quantity, 0),
        sd.UnitPrice,
        ItemDiscount = ISNULL(sd.ItemDiscount, 0),
        LineTotal    = ISNULL(sd.LineTotal, 0),
        ReturnQty    = ISNULL(r.Qty, 0),
        ReturnAmount = ISNULL(r.Amount, 0),
        NetQty       = ISNULL(sd.Quantity, 0) - ISNULL(r.Qty, 0),
        NetAmount    = ISNULL(sd.LineTotal, 0) - ISNULL(r.Amount, 0)
    FROM dbo.Sales s
    INNER JOIN dbo.SaleDetails sd ON sd.SaleID = s.SaleID
    INNER JOIN dbo.Products item  ON item.ProductID = sd.ProductID
    INNER JOIN dbo.Customers cu   ON cu.CustomerID = s.CustomerID
    OUTER APPLY (SELECT Qty = SUM(rd.Quantity), Amount = SUM(rd.Subtotal)
                 FROM dbo.SalesReturnDetails rd
                 WHERE rd.SalesDetailID = sd.SaleDetailID) r
    WHERE CAST(s.SaleDate AS DATE) BETWEEN @FromDate AND @ToDate
    ORDER BY s.SaleDate, cu.CustomerName, s.InvoiceNo, item.ProductDescription;
END
