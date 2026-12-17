CREATE OR ALTER PROCEDURE [dbo].[sp_AddPurchaseReturnHeader]
    @PurchaseID INT,
    @Reason NVARCHAR(255),
    @UserID VARCHAR(256),
    @TotalReturnAmount DECIMAL(18,2) = NULL,
    @SupplierID INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;  -- any error aborts the caller's posting transaction

    -- Next purchase return number, e.g. PR26-12-000042, allocated atomically (see usp_NextDocumentNumber).
    DECLARE @PurchaseReturnNo NVARCHAR(100), @Serial INT, @Period VARCHAR(8) = FORMAT(dbo.fn_BusinessNow(), 'yy-MM');
    EXEC dbo.usp_NextDocumentNumber @Series = 'PR', @Period = @Period, @Next = @Serial OUTPUT;
    SET @PurchaseReturnNo = 'PR' + @Period + '-' + FORMAT(@Serial, 'D6');

    -- insert into table
    INSERT INTO PurchaseReturns
    (
        PurchaseID,
        PurchaseReturnNo,
        ReturnDate,
        Reason,
        UserID,
        TotalReturnAmount,
        SupplierID
    )
    VALUES
    (
        @PurchaseID,
        @PurchaseReturnNo,
        dbo.fn_BusinessNow(),
        @Reason,
        @UserID,
        @TotalReturnAmount,
        @SupplierID
    );

    DECLARE @PurchaseReturnID INT = SCOPE_IDENTITY(), @Voucher NVARCHAR(50);

    DECLARE @TransDate DateTime = dbo.fn_BusinessNow();
    DECLARE @Description NVARCHAR(256) = N'Purchase Return No '+@PurchaseReturnNo;

       EXEC dbo.usp_InsertAccountTransaction_Fix
       @TransDate,         --@TransDate
       'Return',           --@TransType
       'Supplier',         --@RefType
       @SupplierID,	    --- Supplier ID (@RefID)
       'Cash',             --@PaymentMethod
       NULL,               --@PaymentLedger
       @TotalReturnAmount,	    -- @Amount
       17,		            --- Purchase Return GL id (@OtherLedgerID); 18 does not exist and failed the FK
       @Description,       --@Description
       @UserID,            --@UserID
       NULL,               --@ChequeNo
       NULL,               --@ChequeDate
       @VoucherNoOut = @Voucher OUTPUT;
    INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID) VALUES (@Voucher, 'PurchaseReturn', @PurchaseReturnID);
	RETURN @PurchaseReturnID;
END

