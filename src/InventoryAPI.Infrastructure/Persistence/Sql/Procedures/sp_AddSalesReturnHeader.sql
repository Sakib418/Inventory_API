

CREATE OR ALTER PROCEDURE [dbo].[sp_AddSalesReturnHeader]
@SaleID INT,
    @ReturnDate DATETIME,
    @Reason NVARCHAR(250),
    @UserID VARCHAR(155),
    @TotalReturnAmount DECIMAL (18,2) = NULL,
    @CustomerID INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;  -- any error aborts the caller's posting transaction

    -- Next sales return number, e.g. SR26-12-000042, allocated atomically (see usp_NextDocumentNumber).
    DECLARE @SalesReturnNo NVARCHAR(50), @Serial INT, @Period VARCHAR(8) = FORMAT(dbo.fn_BusinessNow(), 'yy-MM');
    EXEC dbo.usp_NextDocumentNumber @Series = 'SR', @Period = @Period, @Next = @Serial OUTPUT;
    SET @SalesReturnNo = 'SR' + @Period + '-' + FORMAT(@Serial, 'D6');

    -- Insert into SalesReturns
    INSERT INTO SalesReturns (SaleID, SalesReturnNo, ReturnDate, Reason, UserID, TotalReturnAmount, CustomerID)
    VALUES (@SaleID, @SalesReturnNo, @ReturnDate, @Reason, @UserID, @TotalReturnAmount, @CustomerID);
    DECLARE @SalesReturnID INT = SCOPE_IDENTITY(), @Voucher NVARCHAR(50);

    DECLARE @Description NVARCHAR(256) = N'Sales Return No '+@SalesReturnNo;

    EXEC dbo.usp_InsertAccountTransaction_Fix
     @ReturnDate,         --@TransDate
     'Return',           --@TransType
     'Customer',         --@RefType
     @CustomerID,	    --- Supplier ID (@RefID)
     'Cash',             --@PaymentMethod
     NULL,               --@PaymentLedger
     @TotalReturnAmount,	    -- @Amount
     15,		            --- Sales Return GL id (@OtherLedgerID)
     @Description,       --@Description
     @UserID,            --@UserID
     NULL,               --@ChequeNo
     NULL,               --@ChequeDate
     @VoucherNoOut = @Voucher OUTPUT;
    INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID) VALUES (@Voucher, 'SalesReturn', @SalesReturnID);
    RETURN @SalesReturnID;
END

