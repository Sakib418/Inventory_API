-- Adds one GRN line to a purchase, seeds its BalanceQty and raises the product's stock.
-- Runs inside the caller's transaction (PurchaseService posts header + lines atomically), so it
-- neither opens its own transaction nor swallows errors: a failure must reach the caller and
-- roll the whole purchase back.
CREATE OR ALTER PROCEDURE [dbo].[sp_AddPurchaseItem]
    @PurchaseID INT,
    @ProductID INT,
    @Quantity DECIMAL(18,2),
    @UnitPrice DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Quantity IS NULL OR @Quantity <= 0
        THROW 50106, N'Purchase quantity must be greater than zero.', 1;

    IF @UnitPrice IS NULL OR @UnitPrice < 0
        THROW 50107, N'Purchase unit price cannot be negative.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductID = @ProductID)
    BEGIN
        DECLARE @msg NVARCHAR(400) = CONCAT(N'Product ', @ProductID, N' does not exist.');
        THROW 50108, @msg, 1;
    END

    INSERT INTO dbo.PurchaseDetails (PurchaseID, ProductID, Quantity, UnitPrice, BalanceQty)
    VALUES (@PurchaseID, @ProductID, @Quantity, @UnitPrice, @Quantity);

    UPDATE dbo.Products
    SET SIH = ISNULL(SIH, 0) + @Quantity
    WHERE ProductID = @ProductID;
END
