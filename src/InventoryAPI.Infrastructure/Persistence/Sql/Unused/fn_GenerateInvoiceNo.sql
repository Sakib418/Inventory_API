
-- DROP FUNCTION IF EXISTS dbo.fn_GenerateInvoiceNo; -- optional safety

CREATE OR ALTER FUNCTION [dbo].[fn_GenerateInvoiceNo]
(
    @Prefix NVARCHAR(5)   -- 'P', 'PR', 'S', 'SR'
)
RETURNS NVARCHAR(20)
AS
BEGIN
    DECLARE @NewInvoiceNo NVARCHAR(20); 
    DECLARE @Year NVARCHAR(2) = FORMAT(GETDATE(), 'yy');   -- YY
    DECLARE @Month NVARCHAR(2) = RIGHT('0' + CAST(MONTH(GETDATE()) AS NVARCHAR(2)), 2); -- MM
    DECLARE @LastInvoiceNo NVARCHAR(20);
    DECLARE @LastNumber INT;

    IF @Prefix = 'P'
    BEGIN
        SELECT TOP 1 @LastInvoiceNo = InvoiceNo
        FROM Purchases
        WHERE InvoiceNo LIKE @Prefix + @Year + '-' + @Month + '-%'
        ORDER BY InvoiceNo DESC;
    END
    ELSE IF @Prefix = 'PR'
    BEGIN
        SELECT TOP 1 @LastInvoiceNo = PurchaseReturnNo
        FROM PurchaseReturns
        WHERE PurchaseReturnNo LIKE @Prefix + @Year + '-' + @Month + '-%'
        ORDER BY PurchaseReturnNo DESC;
    END
    ELSE IF @Prefix = 'S'
    BEGIN
        SELECT TOP 1 @LastInvoiceNo = InvoiceNo
        FROM Sales
        WHERE InvoiceNo LIKE @Prefix + @Year + '-' + @Month + '-%'
        ORDER BY InvoiceNo DESC;
    END
    ELSE IF @Prefix = 'SR'
    BEGIN
        SELECT TOP 1 @LastInvoiceNo = SalesReturnNo
        FROM SalesReturns
        WHERE SalesReturnNo LIKE @Prefix + @Year + '-' + @Month + '-%'
        ORDER BY SalesReturnNo DESC;
    END;

    IF @LastInvoiceNo IS NULL
        SET @LastNumber = 1;
    ELSE
        SET @LastNumber = CAST(RIGHT(@LastInvoiceNo, 6) AS INT) + 1;

    SET @NewInvoiceNo = @Prefix + @Year + '-' + @Month + '-' + RIGHT('000000' + CAST(@LastNumber AS NVARCHAR(6)), 6);

    RETURN @NewInvoiceNo;
END

