-- Inserts a quotation header and returns its QuotationHeaderID; the caller reads QuotationNo back.
--
-- The number (ETQ-MM-yyyy-0001, by the quotation's month) is allocated here by
-- usp_NextDocumentNumber, inside the caller's transaction. It used to be "latest + 1" computed in
-- C# before the insert, so two quotations saved at the same moment got the same number.
CREATE OR ALTER PROCEDURE [dbo].[sp_AddQuotationHeader]
    @CustomerID INT,
    @QuotationDate DATETIME,
    @TotalAmount DECIMAL(18,2),
    @VatPercent DECIMAL(18,2),
    @GrandTotal DECIMAL(18,2),
    @UserID NVARCHAR(50) = NULL,
    @IsSendMail BIT = 0,
    @Email NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @QuotationDate = ISNULL(@QuotationDate, dbo.fn_BusinessNow());

    DECLARE @Serial INT, @Period VARCHAR(8) = FORMAT(@QuotationDate, 'MM-yyyy');
    EXEC dbo.usp_NextDocumentNumber @Series = 'Q', @Period = @Period, @Next = @Serial OUTPUT;

    INSERT INTO [dbo].[QuotationHeader]
        (QuotationNo, CustomerID, QuotationDate, TotalAmount, VatPercent, GrandTotal, UserID, IsSendMail, Email)
    VALUES
        ('ETQ-' + @Period + '-' + FORMAT(@Serial, 'D4'), @CustomerID, @QuotationDate, @TotalAmount,
         @VatPercent, @GrandTotal, @UserID, @IsSendMail, @Email);

    RETURN CAST(SCOPE_IDENTITY() AS INT);
END
