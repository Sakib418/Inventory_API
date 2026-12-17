--Exec [dbo].[usp_GetInvoiceReport] @InvoiceNo = 'S25-10-000001'   (or @SaleID = 42)
-- One sales invoice, by its number or by SaleID (what the POS knows right after posting).
CREATE OR ALTER PROCEDURE [dbo].[usp_GetInvoiceReport]
(
    @InvoiceNo NVARCHAR(20) = NULL,
    @SaleID    INT          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @SaleID IS NULL
        SELECT @SaleID = SaleID FROM dbo.Sales WHERE InvoiceNo = @InvoiceNo;

    -- "Total Outstanding" = what the customer owed before this invoice + this invoice's due.
    -- "Before" is posting order: everything posted ahead of this sale's first voucher
    -- (DocumentVouchers). It used to be "TransDate < SaleDate", a date against a datetime, which
    -- counted the whole day: this sale's own vouchers and later sales that day, and went NULL for
    -- a customer with no earlier entries. A sale posted before the link existed falls back to
    -- entries of earlier days.
    DECLARE @FirstTransaction INT =
        (SELECT MIN(t.TransactionID)
         FROM dbo.AccountTransactions t
         INNER JOIN dbo.DocumentVouchers d ON d.VoucherNo = t.VoucherNo
         WHERE d.SourceType = 'Sale' AND d.SourceID = @SaleID);

 SELECT A.*, (TotalOpeningBalance+GrandTotal)-PaidAmount AS  TotalOutstanding ,
 (select TOP 1 CompanyName  from Company) Company,
		(select TOP 1 'Address : '+Address + CHAR(13) + CHAR(10) +'Tel : '+  Phone +CHAR(13) + CHAR(10) +'Email : '+ Email   from Company) Comapny_Address
 
 FROM 
	 (
		SELECT
			s.InvoiceNo,s.SaleDate,c.CustomerName,c.Address,c.Phone,
			s.Subtotal,s.Discount,s.VAT,s.GrandTotal,s.PaidAmount,s.DueAmount,
			p.ProductCode,p.ProductDescription,P.Size,P.Model,P.MeasureUnit, 
			sd.Quantity,sd.UnitPrice,sd.LineTotal, sd.ItemDiscount ,
			
			-- Outstanding balance calculation
			ISNULL(c.OpeningBalance,0)
				+ ISNULL((
					SELECT SUM(CASE WHEN DrCrType='Dr' THEN Amount ELSE -Amount END)
					FROM dbo.AccountTransactions t WHERE t.RefType='Customer'
					 AND t.RefID = c.CustomerID
					 AND (   (@FirstTransaction IS NOT NULL AND t.TransactionID < @FirstTransaction)
					      OR (@FirstTransaction IS NULL AND t.TransDate < CAST(s.SaleDate AS DATE)))
				  ), 0) AS TotalOpeningBalance
		
		FROM Sales s
		INNER JOIN SaleDetails sd ON sd.SaleID = s.SaleID
		INNER JOIN Customers c ON s.CustomerID = c.CustomerID
		INNER JOIN Products p ON sd.ProductID = p.ProductID
		WHERE s.SaleID = @SaleID
	)
	A

   

END




