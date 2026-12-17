-- Records which purchase batch (GRN) a quantity of a sold product came from.
-- Refuses to take more from a batch than it has left (see fn_GetBatchAvailability). The
-- Products row lock serialises this check against other postings of the same product.
CREATE OR ALTER PROCEDURE [dbo].[SaveSalesWiseGRNDetail]
    @SalesInvoiceID INT,
    @ProductID INT,
    @PurchaseID INT,
    @SalesQty DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @msg NVARCHAR(400);

    IF @SalesQty IS NULL OR @SalesQty <= 0
        THROW 50103, N'Batch allocation quantity must be greater than zero.', 1;

    DECLARE @Product NVARCHAR(400);
    SELECT @Product = ProductDescription
    FROM dbo.Products WITH (UPDLOCK, HOLDLOCK)
    WHERE ProductID = @ProductID;

    DECLARE @Available DECIMAL(18,2), @Batch NVARCHAR(50);
    SELECT @Available = b.AvailableQty, @Batch = p.InvoiceNo
    FROM dbo.fn_GetBatchAvailability(@ProductID) b
    JOIN dbo.Purchases p ON p.PurchaseID = b.PurchaseID
    WHERE b.PurchaseID = @PurchaseID;

    IF @Available IS NULL
    BEGIN
        SET @msg = CONCAT(N'Purchase ', @PurchaseID, N' has no batch of "', @Product, N'".');
        THROW 50104, @msg, 1;
    END

    IF @Available < @SalesQty
    BEGIN
        SET @msg = CONCAT(N'Batch ', @Batch, N' has only ', FORMAT(@Available, '0.##'), N' of "', @Product,
                          N'" left; ', FORMAT(@SalesQty, '0.##'), N' requested.');
        THROW 50105, @msg, 1;
    END

    INSERT INTO dbo.SalesWiseGRNDetails (SalesInvoiceID, ProductID, PurchaseID, SalesQty)
    VALUES (@SalesInvoiceID, @ProductID, @PurchaseID, @SalesQty);
END
