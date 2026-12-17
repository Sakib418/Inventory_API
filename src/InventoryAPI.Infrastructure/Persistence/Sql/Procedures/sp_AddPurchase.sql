-- Posts a purchase (GRN) header and its ledger entries. The lines follow through
-- sp_AddPurchaseItem in the same transaction (PurchaseService).
--
-- Ledger:
--   Purchase  Dr GL 16 "Purchase"   / Cr Supplier   for the grand total
--   Payment   Dr Supplier           / Cr @PaymentLedgerID (cash/bank)   for @PaidAmount, if any
-- Until this version purchases debited GL 17 "Purchase Return" and never posted the paid amount,
-- so the supplier still showed the full invoice as owed.
CREATE OR ALTER PROCEDURE [dbo].[sp_AddPurchase]
    @SupplierID INT,
    @PurchaseDate DATETIME,
    @SupplierInvoiceNo NVARCHAR(50),
    @Subtotal DECIMAL(18,2),
    @Discount DECIMAL(18,2),
    @VAT DECIMAL(18,2),
    @PaidAmount DECIMAL(18,2),
    @PaymentLedgerID INT = NULL,
    @UserID INT = NULL,
    @PostedBy NVARCHAR(200) = NULL,   -- authenticated user id (API); recorded on the ledger rows
    @Note NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;  -- any error aborts the caller's posting transaction

    -- Validate before writing anything.
    IF ISNULL(@PaidAmount, 0) < 0
        THROW 50130, N'Paid amount cannot be negative.', 1;

    -- Money can only be paid from a cash, bank or mobile-banking (Asset) ledger.
    IF @PaidAmount > 0 AND (@PaymentLedgerID IS NULL
                            OR NOT EXISTS (SELECT 1 FROM dbo.GeneralLedger WHERE LedgerID = @PaymentLedgerID AND LedgerType = 'Asset'))
        THROW 50131, N'Choose the cash, bank or mobile-banking ledger the purchase was paid from.', 1;

    -- How the money moved, from the ledger it went through (the daily cash report picks cash
    -- ledgers by the same "Cash..." naming): bank transfer, mobile banking or cash.
    DECLARE @Method VARCHAR(20) = CASE
        WHEN EXISTS (SELECT 1 FROM dbo.GeneralLedger WHERE LedgerID = @PaymentLedgerID AND LedgerName LIKE 'Bank%')   THEN 'BankTransfer'
        WHEN EXISTS (SELECT 1 FROM dbo.GeneralLedger WHERE LedgerID = @PaymentLedgerID AND LedgerName LIKE 'Mobile%') THEN 'MobileBanking'
        ELSE 'Cash' END;

    -- Next purchase (GRN) number, e.g. P26-12-000042, allocated atomically (see usp_NextDocumentNumber).
    DECLARE @InvoiceNo NVARCHAR(20), @Serial INT, @Period VARCHAR(8) = FORMAT(dbo.fn_BusinessNow(), 'yy-MM');
    EXEC dbo.usp_NextDocumentNumber @Series = 'P', @Period = @Period, @Next = @Serial OUTPUT;
    SET @InvoiceNo = 'P' + @Period + '-' + FORMAT(@Serial, 'D6');

    INSERT INTO Purchases (SupplierID, PurchaseDate, InvoiceNo, SupplierInvoiceNo, Subtotal, Discount, VAT, PaidAmount, Note, UserID)
    VALUES (@SupplierID, @PurchaseDate, @InvoiceNo, @SupplierInvoiceNo, @Subtotal, @Discount, @VAT, @PaidAmount, @Note, @UserID);

    DECLARE @PurchaseID INT = SCOPE_IDENTITY();
    DECLARE @Voucher NVARCHAR(50);  -- each voucher posted is linked to the purchase (DocumentVouchers)
    DECLARE @GrandTotal DECIMAL(18,2) = @Subtotal - @Discount + @VAT;
    DECLARE @Description NVARCHAR(256) = N'Purchase Invoice ' + @InvoiceNo;
    -- Ledger rows need a user (NOT NULL). Used to be hard-coded to 1.
    SET @PostedBy = COALESCE(NULLIF(@PostedBy, N''), CONVERT(NVARCHAR(200), @UserID), N'unknown');

    EXEC dbo.usp_InsertAccountTransaction_Fix
     @TransDate     = @PurchaseDate,
     @TransType     = 'Purchase',
     @RefType       = 'Supplier',
     @RefID         = @SupplierID,
     @PaymentMethod = 'Credit',
     @Amount        = @GrandTotal,
     @OtherLedgerID = 16,            -- Purchase GL
     @Description   = @Description,
     @UserID        = @PostedBy,
     @VoucherNoOut  = @Voucher OUTPUT;
    INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID) VALUES (@Voucher, 'Purchase', @PurchaseID);

    IF @PaidAmount > 0
    BEGIN
        SET @Description = CASE WHEN @PaidAmount = @GrandTotal THEN N'Full payment for ' ELSE N'Partial payment for ' END + @InvoiceNo;

        EXEC dbo.usp_InsertAccountTransaction_Fix
         @TransDate     = @PurchaseDate,
         @TransType     = 'Payment',
         @RefType       = 'Supplier',
         @RefID         = @SupplierID,
         @PaymentMethod = @Method,
         @PaymentLedger = @PaymentLedgerID,
         @Amount        = @PaidAmount,
         @Description   = @Description,
         @UserID        = @PostedBy,
         @VoucherNoOut  = @Voucher OUTPUT;
        INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID) VALUES (@Voucher, 'Purchase', @PurchaseID);
    END

    RETURN @PurchaseID;
END
