CREATE OR ALTER PROCEDURE [dbo].[sp_GetProductById]
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        ProductId,
        ProductCode,
        ProductDescription,
        MeasureUnit,
        CategoryID,
        BrandID,
        SalePrice,
        ReorderLevel,
        Barcode,
        IsActive,
        Size,
        Code,
        Model,
        SIH,
        EnteredOn
    FROM Products
    WHERE ProductId = @ProductId;
END;


