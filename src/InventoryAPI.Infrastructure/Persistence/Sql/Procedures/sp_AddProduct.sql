CREATE OR ALTER PROCEDURE [dbo].[sp_AddProduct]
    @ProductCode NVARCHAR(40),
    @ProductDescription NVARCHAR(MAX),
    @Unit NVARCHAR(20),
    @CategoryID INT,
    @BrandID INT,
    @SalePrice DECIMAL(18,2),
    @ReorderLevel INT = 0,
    @Barcode NVARCHAR(100) = NULL,
    @Size NVARCHAR(10) = NULL,
    @Code NVARCHAR(20) = NULL,
    @Model VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Products
    (
        ProductCode,
        ProductDescription,
        MeasureUnit,
        CategoryID,
        BrandID,
        SalePrice,
        ReorderLevel,
        Barcode,
        Size,
        Code,
        Model
    )
    VALUES
    (
        @ProductCode,
        @ProductDescription,
        @Unit,
        @CategoryID,
        @BrandID,
        @SalePrice,
        @ReorderLevel,
        @Barcode,
        @Size,
        @Code,
        @Model
    );

    RETURN CAST(SCOPE_IDENTITY() AS INT);
END;

