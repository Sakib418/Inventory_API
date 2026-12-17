CREATE OR ALTER PROC [dbo].[sp_GetPurchaseById]
@PurchaseID INT
AS
BEGIN
    -- Must project every mapped column: the result is materialised straight into the Purchase
    -- entity, and EF fails a FromSql query that is missing one.
    SELECT PurchaseID, SupplierID, PurchaseDate, InvoiceNo, SupplierInvoiceNo, Subtotal, Discount,
           VAT, GrandTotal, PaidAmount, DueAmount, Note, UserID
    FROM Purchases
    WHERE PurchaseID = @PurchaseID
END

