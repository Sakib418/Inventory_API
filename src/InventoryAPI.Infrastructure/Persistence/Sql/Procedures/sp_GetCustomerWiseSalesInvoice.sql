--EXEC [dbo].[sp_GetCustomerWiseSalesInvoice] 1004
CREATE OR ALTER PROCEDURE [dbo].[sp_GetCustomerWiseSalesInvoice]
    @CustomerID INT
AS
BEGIN
    SET NOCOUNT ON;
	
		SELECT s.InvoiceNo AS SalesInvoiceNo, s.SaleID
		FROM Sales s
		INNER JOIN SaleDetails sd ON sd.SaleID = s.SaleID
		WHERE s.CustomerID = @CustomerID
END


