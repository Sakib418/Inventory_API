CREATE OR ALTER PROCEDURE [dbo].[sp_AddSupplier]
    @SupplierName NVARCHAR(255),
    @Phone NVARCHAR(50) = NULL,
    @Email NVARCHAR(120) = NULL,
    @Address NVARCHAR(255) = NULL,
    @OpeningBalance DECIMAL(18,2) = 0,
    @CreatedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Suppliers
    (
        SupplierName,
        Phone,
        Email,
        Address,
        OpeningBalance,
        CreatedBy,
        CreateAt
    )
    VALUES
    (
        @SupplierName,
        @Phone,
        @Email,
        @Address,
        @OpeningBalance,
        @CreatedBy,
        dbo.fn_BusinessNow()
    );

    -- Return the new SupplierID
    SELECT SCOPE_IDENTITY() AS SupplierID;
END

