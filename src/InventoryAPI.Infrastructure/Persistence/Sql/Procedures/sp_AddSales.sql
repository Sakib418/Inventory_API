


CREATE OR ALTER PROCEDURE [dbo].[sp_AddSales]
    @CustomerID INT = 0,
    @Subtotal DECIMAL(18,2) = 0,
    @Discount DECIMAL(18,2) = 0,
    @VAT DECIMAL(18,2) = 0,
    @PaidAmount DECIMAL(18,2) = 0,
    @UserID int = 0,
	@PostedBy NVARCHAR(200) = NULL,   -- authenticated user id (API); recorded on the ledger rows
	@PaymentLedgerID int = 0,
	@ChequeNo NVARCHAR(250) = '',
	@ChequeDate datetime = ''
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;  -- any error aborts the caller's posting transaction

    -- Validate before writing anything: a payment needs a cash/bank ledger to land in.
    -- Money can only be received into a cash, bank or mobile-banking (Asset) ledger, not e.g. "Shop Rent".
    IF @PaidAmount > 0 AND (@PaymentLedgerID IS NULL OR @PaymentLedgerID = 0
                            OR NOT EXISTS (SELECT 1 FROM dbo.GeneralLedger WHERE LedgerID = @PaymentLedgerID AND LedgerType = 'Asset'))
        THROW 50109, N'Choose the cash, bank or mobile-banking ledger the payment was received into.', 1;

    -- How the money moved, from the ledger it went through (the daily cash report picks cash
    -- ledgers by the same "Cash..." naming): cheque, bank transfer, mobile banking or cash.
    DECLARE @Method VARCHAR(20) = CASE
        WHEN NULLIF(@ChequeNo, N'') IS NOT NULL THEN 'Cheque'
        WHEN EXISTS (SELECT 1 FROM dbo.GeneralLedger WHERE LedgerID = @PaymentLedgerID AND LedgerName LIKE 'Bank%')   THEN 'BankTransfer'
        WHEN EXISTS (SELECT 1 FROM dbo.GeneralLedger WHERE LedgerID = @PaymentLedgerID AND LedgerName LIKE 'Mobile%') THEN 'MobileBanking'
        ELSE 'Cash' END;

    -- Next invoice number, e.g. S26-12-000042. Allocated atomically (see usp_NextDocumentNumber):
    -- the old "TOP 1 ... + 1" read let two concurrent sales pick the same number.
    DECLARE @InvoiceNo NVARCHAR(20), @Serial INT, @Period VARCHAR(8) = FORMAT(dbo.fn_BusinessNow(), 'yy-MM');
    EXEC dbo.usp_NextDocumentNumber @Series = 'S', @Period = @Period, @Next = @Serial OUTPUT;
    SET @InvoiceNo = 'S' + @Period + '-' + FORMAT(@Serial, 'D6');

    -- Insert into Sales (GrandTotal and DueAmount auto-calculated)
    INSERT INTO Sales (InvoiceNo, CustomerID, Subtotal, Discount, VAT, PaidAmount, UserID, PaymentLedgerID, ChequeNo, ChequeDate)
    VALUES (@InvoiceNo, @CustomerID, @Subtotal, @Discount, @VAT, @PaidAmount, NULLIF(@UserID, 0), NULLIF(@PaymentLedgerID, 0), NULLIF(@ChequeNo, N''), @ChequeDate);

    -- Ledger rows need a user (NOT NULL): the authenticated user from the API, else the legacy
    -- int id, else 'unknown'. The client-supplied UserID is no longer accepted (it was a GUID).
    SET @PostedBy = COALESCE(NULLIF(@PostedBy, N''), CONVERT(NVARCHAR(200), NULLIF(@UserID, 0)), N'unknown');



  --  -- Return inserted values
	 --RETURN CAST(SCOPE_IDENTITY() AS INT);



	 Declare 
	 @SaleID int,
	 
	@TransDate      DATE,
    @TransType      VARCHAR(10),        -- Payment / Receive / Purchase / Sales / Return / Transfer
    @RefType        VARCHAR(20),        -- Customer / Supplier / GL ...
    @RefID          INT      = NULL,    -- Counterparty ID
    @PaymentMethod  VARCHAR(20) = NULL, -- Cash / Cheque / BankTransfer / MobileBanking
    @PaymentLedger  INT      = NULL,    -- GL LedgerID for Cash/Bank
    @Amount         DECIMAL(18,2),
    @OtherLedgerID  INT      = NULL,    -- Used for Sales Income / Purchase / Return / Transfer source
    @Description    NVARCHAR(MAX) = NULL
    --@UserID         VARCHAR(150),
    --@ChequeNo       NVARCHAR(50) = NULL, -- optional for Cheque
    --@ChequeDate     DATE        = NULL   -- optional for Cheque
	--@InvoiceNo     NVARCHAR(50) = NULL
	 SET @SaleID = SCOPE_IDENTITY();
	 DECLARE @Voucher NVARCHAR(50);  -- each voucher posted is linked to the sale (DocumentVouchers)

     --SELECT @SaleID AS SaleID;
	 Select @TransDate = SaleDate,
	 @RefID = CustomerID,
	 @Amount = GrandTotal,
	 @Description = 'Sales Invoice '+InvoiceNo
	 from Sales where SaleID = @SaleID;

---- কাস্টমার ১ থেকে ২৫,০০০ টাকার সেলস, ১০,০০০ টাকার রিসিভ  (Using Sales Entry form)
EXEC dbo.usp_InsertAccountTransaction_Fix
 @TransDate = @TransDate,
 @TransType='Sales',
 @RefType='Customer',
 @RefID=@RefID,
 @PaymentMethod='Credit',
 @Amount=@Amount,   --- Full invoice Qty
 @OtherLedgerID=14,        -- Sales Income GL
 @ChequeNo = @ChequeNo,
 @ChequeDate = @ChequeDate,
 @Description=@Description,
 @UserID=@PostedBy,
 @VoucherNoOut=@Voucher OUTPUT;
 INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID) VALUES (@Voucher, 'Sale', @SaleID);

 IF(@PaidAmount > 0)
  BEGIN
	----- Partial Receved from customer (use this Transaction IF Customer Pay Partial Amount when create Sales Invoice )
	IF(@PaidAmount = @Amount)
	BEGIN
	 SET @Description = 'Full paid for ' + @InvoiceNo
	END
	ELSE
	BEGIN 
		SET @Description = 'Partial payment for  '+ @InvoiceNo
	END

	EXEC dbo.usp_InsertAccountTransaction_Fix
	@TransDate=@TransDate,
	@TransType='Receive',
	@RefType='Customer',
	@RefID=@RefID,
	@PaymentMethod=@Method,
	@PaymentLedger=@PaymentLedgerID,         -- Cash-1 GL 
	@Amount=@PaidAmount,  --- Partial Amount IF Customer Pay
	@ChequeNo = @ChequeNo,
	@ChequeDate = @ChequeDate, 
	@Description=@Description,
	@UserID=@PostedBy,
	@VoucherNoOut=@Voucher OUTPUT;
	INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID) VALUES (@Voucher, 'Sale', @SaleID);
  END

  -- Return inserted values
	 RETURN @SaleID;
    --SELECT SCOPE_IDENTITY() AS id;

	--Select * from Sales

END;

--Test case:

--{
--  "salesDate": "2025-10-08T17:10:55.056Z",
--  "customerID": 1,
--  "subtotal": 200,
--  "discount": 10,
--  "vat": 10,
--  "paidAmount": 2000,
--  "dueAmount": 3000,
--  "userID": 2,
--  "paymentLedgerID": 7,
--  "chequeNo": "string",
--  "chequeDate": "2025-10-08T17:10:55.056Z",
--  "saleDetails": [
--    {
--      "salesDetailsID": 0,
--      "saleID": 0,
--      "productID": 1,
--      "quantity": 5,
--      "unitPrice":10,
--      "itemDiscount": 5,
--      "lineTotal": 0
--    }
--  ],
--  "salesWiseGRNDetails": [
--    {
--      "salesWiseGRNDetailId": 0,
--      "salesInvoiceID": 0,
--      "productID": 1,
--      "purchaseID": 5,
--      "salesQty": 5
--    }
--  ]
--}


--Select * from Customers

--Select * from Users

--Select * from Purchases

--Select * from Sales

--Select * from AccountTransactions

