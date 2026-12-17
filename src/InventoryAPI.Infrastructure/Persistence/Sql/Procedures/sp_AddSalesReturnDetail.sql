-- Adds one line to a sales return and puts the stock back.
--
-- Refuses (THROW 5011x) to return:
--   * a product that is not on the referenced invoice line of this sale;
--   * at a unit price above what the customer paid (UnitPrice less the line's ItemDiscount %);
--   * more than that line sold, less what earlier returns already took back;
--   * more to a batch (@GRNID = PurchaseID) than that batch supplied to this sale, less earlier
--     returns credited to it. Sales recorded before batch allocation existed have no allocation
--     rows; their returns are accepted without a batch, as before.
-- The returned quantity is credited back to the batch through SalesReturnDetails.GRNID, which
-- fn_GetBatchAvailability adds back. PurchaseID is written too so the stock report sees it.
CREATE OR ALTER PROCEDURE [dbo].[sp_AddSalesReturnDetail]
    @SalesReturnID INT,
    @ProductID INT,
    @Quantity DECIMAL(18,2),
    @UnitPrice DECIMAL(18,2),
    @GRNID INT = NULL,
    @SalesDetailID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @msg NVARCHAR(400);

    IF @Quantity IS NULL OR @Quantity <= 0
        THROW 50110, N'Return quantity must be greater than zero.', 1;

    DECLARE @SaleID INT = (SELECT SaleID FROM dbo.SalesReturns WHERE SalesReturnID = @SalesReturnID);

    -- Serialise against other postings of this product before reading what is returnable.
    DECLARE @Product NVARCHAR(400);
    SELECT @Product = ProductDescription
    FROM dbo.Products WITH (UPDLOCK, HOLDLOCK)
    WHERE ProductID = @ProductID;

    IF @@ROWCOUNT = 0
    BEGIN
        SET @msg = CONCAT(N'Product ', @ProductID, N' does not exist.');
        THROW 50111, @msg, 1;
    END

    DECLARE @SoldQty DECIMAL(18,2), @PaidUnitPrice DECIMAL(18,2);
    SELECT @SoldQty = Quantity,
           @PaidUnitPrice = ROUND(UnitPrice * (100 - ISNULL(ItemDiscount, 0)) / 100, 2)  -- ItemDiscount is a %
    FROM dbo.SaleDetails
    WHERE SaleDetailID = @SalesDetailID AND SaleID = @SaleID AND ProductID = @ProductID;

    IF @SoldQty IS NULL
    BEGIN
        SET @msg = CONCAT(N'"', @Product, N'" is not on that line of the sales invoice.');
        THROW 50112, @msg, 1;
    END

    -- A refund cannot be at a higher price than the customer paid for the unit.
    IF @UnitPrice < 0 OR @UnitPrice > @PaidUnitPrice
    BEGIN
        SET @msg = CONCAT(N'Refund price ', FORMAT(@UnitPrice, '0.00'), N' for "', @Product,
                          N'" is not allowed: the customer paid ', FORMAT(@PaidUnitPrice, '0.00'), N' per unit.');
        THROW 50116, @msg, 1;
    END

    DECLARE @AlreadyReturned DECIMAL(18,2) =
        (SELECT ISNULL(SUM(Quantity), 0) FROM dbo.SalesReturnDetails WHERE SalesDetailID = @SalesDetailID);

    IF @AlreadyReturned + @Quantity > @SoldQty
    BEGIN
        SET @msg = CONCAT(N'Cannot return ', FORMAT(@Quantity, '0.##'), N' of "', @Product, N'": the invoice sold ',
                          FORMAT(@SoldQty, '0.##'), N' and ', FORMAT(@AlreadyReturned, '0.##'), N' were already returned.');
        THROW 50113, @msg, 1;
    END

    DECLARE @HasAllocation BIT =
        CASE WHEN EXISTS (SELECT 1 FROM dbo.SalesWiseGRNDetails
                          WHERE SalesInvoiceID = @SaleID AND ProductID = @ProductID) THEN 1 ELSE 0 END;

    IF @HasAllocation = 1
    BEGIN
        IF @GRNID IS NULL
        BEGIN
            SET @msg = CONCAT(N'Say which purchase batch the returned "', @Product, N'" goes back to.');
            THROW 50114, @msg, 1;
        END

        DECLARE @FromBatch DECIMAL(18,2) =
            (SELECT ISNULL(SUM(SalesQty), 0) FROM dbo.SalesWiseGRNDetails
             WHERE SalesInvoiceID = @SaleID AND PurchaseID = @GRNID AND ProductID = @ProductID);

        DECLARE @ReturnedToBatch DECIMAL(18,2) =
            (SELECT ISNULL(SUM(d.Quantity), 0)
             FROM dbo.SalesReturnDetails d
             JOIN dbo.SalesReturns r ON r.SalesReturnID = d.SalesReturnID
             WHERE r.SaleID = @SaleID AND d.GRNID = @GRNID AND d.ProductID = @ProductID);

        IF @ReturnedToBatch + @Quantity > @FromBatch
        BEGIN
            SET @msg = CONCAT(N'Cannot return ', FORMAT(@Quantity, '0.##'), N' of "', @Product, N'" to purchase ', @GRNID,
                              N': this sale took ', FORMAT(@FromBatch, '0.##'), N' from it and ',
                              FORMAT(@ReturnedToBatch, '0.##'), N' were already returned to it.');
            THROW 50115, @msg, 1;
        END
    END
    ELSE
        SET @GRNID = NULL;  -- legacy sale with no batch allocation: nothing to credit

    INSERT INTO dbo.SalesReturnDetails (SalesReturnID, ProductID, Quantity, UnitPrice, GRNID, PurchaseID, SalesDetailID)
    VALUES (@SalesReturnID, @ProductID, @Quantity, @UnitPrice, @GRNID, @GRNID, @SalesDetailID);

    UPDATE dbo.Products SET SIH = ISNULL(SIH, 0) + @Quantity WHERE ProductID = @ProductID;
END
