-- Adds one line to a sale and draws the product's stock down.
-- Refuses to sell more than is on hand (THROW 5010x). The Products row is read WITH (UPDLOCK,
-- HOLDLOCK) first, so within the caller's transaction concurrent postings for the same product
-- queue up instead of both passing the check.
CREATE OR ALTER PROCEDURE [dbo].[sp_AddSalesItem]
    @SaleID INT,
    @ProductID INT,
    @Quantity DECIMAL(18,2),
    @UnitPrice DECIMAL(18,2),
    @ItemDiscount DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @msg NVARCHAR(400);

    IF @Quantity IS NULL OR @Quantity <= 0
        THROW 50100, N'Sale quantity must be greater than zero.', 1;

    DECLARE @OnHand DECIMAL(18,2), @Product NVARCHAR(400);
    SELECT @OnHand = ISNULL(SIH, 0), @Product = ProductDescription
    FROM dbo.Products WITH (UPDLOCK, HOLDLOCK)
    WHERE ProductID = @ProductID;

    IF @@ROWCOUNT = 0
    BEGIN
        SET @msg = CONCAT(N'Product ', @ProductID, N' does not exist.');
        THROW 50101, @msg, 1;
    END

    IF @OnHand < @Quantity
    BEGIN
        SET @msg = CONCAT(N'Insufficient stock for "', @Product, N'": ', FORMAT(@OnHand, '0.##'),
                          N' on hand, ', FORMAT(@Quantity, '0.##'), N' requested.');
        THROW 50102, @msg, 1;
    END

    INSERT INTO dbo.SaleDetails (SaleID, ProductID, Quantity, UnitPrice, ItemDiscount)
    VALUES (@SaleID, @ProductID, @Quantity, @UnitPrice, @ItemDiscount);

    UPDATE dbo.Products
    SET SIH = ISNULL(SIH, 0) - @Quantity
    WHERE ProductID = @ProductID;
END;
