CREATE OR ALTER PROC [dbo].[sp_UpdateSupplier]
    @SupplierID INT,
    @SupplierName NVARCHAR(MAX),
    @Phone NVARCHAR(20),
    @Email NVARCHAR(200),
    @Address NVARCHAR(MAX),
    @OpeningBalance DECIMAL (18,2)

AS
BEGIN
    UPDATE Suppliers
    SET SupplierName = @SupplierName,
        Phone = @Phone,
        Email = @Email,
        Address = @Address,
        OpeningBalance = @OpeningBalance
    WHERE SupplierID = @SupplierID
END

