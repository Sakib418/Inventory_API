-- Adds one line to a purchase return: takes the quantity out of the GRN line's BalanceQty and
-- out of stock.
--
-- Refuses (THROW 5012x) to return:
--   * a line that is not on the purchase this return is against;
--   * at a unit price above what the line was bought for;
--   * more than the batch still holds (fn_GetBatchAvailability: bought, less sold, plus customer
--     returns, less earlier supplier returns), so stock that was already sold cannot go back;
--   * more than the GRN line's own BalanceQty, or more than is on hand.
CREATE OR ALTER PROCEDURE [dbo].[sp_AddPurchaseReturnDetail]
    @PurchaseReturnID INT,
    @ProductID INT,
    @Quantity DECIMAL(18,2),
    @UnitPrice DECIMAL(18,2),
    @PurchaseDetailId INT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @msg NVARCHAR(400);

    IF @Quantity IS NULL OR @Quantity <= 0
        THROW 50120, N'Return quantity must be greater than zero.', 1;

    DECLARE @PurchaseID INT = (SELECT PurchaseID FROM dbo.PurchaseReturns WHERE PurchaseReturnID = @PurchaseReturnID);

    -- Serialise against other postings of this product before reading what is returnable.
    DECLARE @OnHand DECIMAL(18,2), @Product NVARCHAR(400);
    SELECT @OnHand = ISNULL(SIH, 0), @Product = ProductDescription
    FROM dbo.Products WITH (UPDLOCK, HOLDLOCK)
    WHERE ProductID = @ProductID;

    DECLARE @LineBalance DECIMAL(18,2), @Batch NVARCHAR(50), @PurchasePrice DECIMAL(18,2);
    SELECT @LineBalance = ISNULL(d.BalanceQty, 0), @Batch = p.InvoiceNo, @PurchasePrice = d.UnitPrice
    FROM dbo.PurchaseDetails d
    JOIN dbo.Purchases p ON p.PurchaseID = d.PurchaseID
    WHERE d.PurchaseDetailID = @PurchaseDetailId AND d.PurchaseID = @PurchaseID AND d.ProductID = @ProductID;

    IF @@ROWCOUNT = 0
    BEGIN
        SET @msg = CONCAT(N'"', ISNULL(@Product, CONCAT(N'Product ', @ProductID)), N'" is not on that line of the purchase.');
        THROW 50121, @msg, 1;
    END

    -- Goods go back to the supplier at no more than they were bought for.
    IF @UnitPrice < 0 OR @UnitPrice > @PurchasePrice
    BEGIN
        SET @msg = CONCAT(N'Return price ', FORMAT(@UnitPrice, '0.00'), N' for "', @Product, N'" is not allowed: ',
                          @Batch, N' bought it at ', FORMAT(@PurchasePrice, '0.00'), N' per unit.');
        THROW 50125, @msg, 1;
    END

    DECLARE @BatchAvailable DECIMAL(18,2) =
        (SELECT AvailableQty FROM dbo.fn_GetBatchAvailability(@ProductID) WHERE PurchaseID = @PurchaseID);

    IF @Quantity > ISNULL(@BatchAvailable, 0)
    BEGIN
        SET @msg = CONCAT(N'Cannot return ', FORMAT(@Quantity, '0.##'), N' of "', @Product, N'" from ', @Batch,
                          N': only ', FORMAT(ISNULL(@BatchAvailable, 0), '0.##'),
                          N' of that batch are still in stock (the rest was sold or already returned).');
        THROW 50122, @msg, 1;
    END

    IF @Quantity > @LineBalance
    BEGIN
        SET @msg = CONCAT(N'Cannot return ', FORMAT(@Quantity, '0.##'), N' of "', @Product, N'" from ', @Batch,
                          N': only ', FORMAT(@LineBalance, '0.##'), N' remain on that purchase line.');
        THROW 50123, @msg, 1;
    END

    IF @Quantity > @OnHand
    BEGIN
        SET @msg = CONCAT(N'Cannot return ', FORMAT(@Quantity, '0.##'), N' of "', @Product, N'": only ',
                          FORMAT(@OnHand, '0.##'), N' on hand.');
        THROW 50124, @msg, 1;
    END

    INSERT INTO dbo.PurchaseReturnDetails (PurchaseReturnID, ProductID, Quantity, UnitPrice, PurchaseID, PurchaseDetailID)
    VALUES (@PurchaseReturnID, @ProductID, @Quantity, @UnitPrice, @PurchaseID, @PurchaseDetailId);

    UPDATE dbo.PurchaseDetails SET BalanceQty = ISNULL(BalanceQty, 0) - @Quantity WHERE PurchaseDetailID = @PurchaseDetailId;
    UPDATE dbo.Products SET SIH = ISNULL(SIH, 0) - @Quantity WHERE ProductID = @ProductID;
END
