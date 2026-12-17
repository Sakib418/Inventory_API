CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateProduct]
    @ProductID INT,
    @ProductDescription NVARCHAR(MAX) = NULL,
    @MeasureUnit NVARCHAR(50) = NULL,
    @SalePrice DECIMAL(18, 2) = NULL,
    @ReorderLevel INT = NULL,
    @Size NVARCHAR(50) = NULL,
    @Code NVARCHAR(50) = NULL,
    @Model NVARCHAR(50) = NULL,
    @UpdatedBy NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Optional: check if product exists
    IF NOT EXISTS (SELECT 1 FROM Products WHERE ProductID = @ProductID)
    BEGIN
        RAISERROR('Product not found.', 16, 1);
        RETURN;
    END

    -- Update the product
    UPDATE Products
    SET
        ProductDescription = COALESCE(@ProductDescription, ProductDescription),
        MeasureUnit = COALESCE(@MeasureUnit, MeasureUnit),
        SalePrice = COALESCE(@SalePrice, SalePrice),
        ReorderLevel = COALESCE(@ReorderLevel, ReorderLevel),
        Size = COALESCE(@Size, Size),
        Code = COALESCE(@Code, Code),
        Model = COALESCE(@Model, Model),
        EnteredOn = dbo.fn_BusinessNow()  -- Optional: update timestamp
    WHERE ProductID = @ProductID;
END

