
CREATE OR ALTER PROCEDURE [dbo].[sp_AddQuotationDetails]
    @QuotationHeaderID INT,
    @ProductID INT,
    @Quantity DECIMAL(18,2),
    @UnitPrice DECIMAL(18,2),
    @NetAmount DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [dbo].[QuotationDetails]
    (
        QuotationHeaderID,
        ProductID,
        Quantity,
        UnitPrice,
        NetAmount
    )
    VALUES
    (
        @QuotationHeaderID,
        @ProductID,
        @Quantity,
        @UnitPrice,
        @NetAmount
    );
END

