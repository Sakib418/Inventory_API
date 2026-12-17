CREATE OR ALTER PROCEDURE [dbo].[usp_InsertAccountTransaction_Fix]
(
    @TransDate      DATE,
    @TransType      VARCHAR(10),        -- Payment / Receive / Purchase / Sales / Return / Transfer
    @RefType        VARCHAR(20),        -- Customer / Supplier / GL ...
    @RefID          INT      = NULL,    -- Counterparty ID
    @PaymentMethod  VARCHAR(20) = NULL, -- Cash / Cheque / BankTransfer / MobileBanking
    @PaymentLedger  INT      = NULL,    -- GL LedgerID for Cash/Bank
    @Amount         DECIMAL(18,2),
    @OtherLedgerID  INT      = NULL,    -- Used for Sales Income / Purchase / Return / Transfer source
    @Description    NVARCHAR(MAX) = NULL,
    @UserID         NVARCHAR(200),
    @ChequeNo       NVARCHAR(50) = NULL, -- optional for Cheque
    @ChequeDate     DATE        = NULL,  -- optional for Cheque
    @VoucherNoOut   NVARCHAR(50) = NULL OUTPUT -- the voucher number issued; posting procedures record it
                                               -- in DocumentVouchers so a deleted document can be reversed
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRAN;

        -- ====== Voucher No generation ======
        DECLARE @Prefix NVARCHAR(5) =
            CASE @TransType
                WHEN 'Payment'  THEN 'PA'
                WHEN 'Receive'  THEN 'RC'
                WHEN 'Purchase' THEN 'PU'
                WHEN 'Sales'    THEN 'SA'
                WHEN 'Return'   THEN 'RT'
                WHEN 'Transfer' THEN 'TR'
                ELSE 'TX'
            END;

        -- Allocated atomically per prefix per day (see usp_NextDocumentNumber). The old
        -- MAX(RIGHT(VoucherNo,4))+1 let two concurrent postings share one voucher number, and
        -- RIGHT('0000'+...,4) mangled the 10,000th voucher of a day; 'D4' only pads.
        DECLARE @DatePart VARCHAR(8) = FORMAT(@TransDate,'yy-MM-dd');
        DECLARE @Serial   INT;
        DECLARE @Series   VARCHAR(4) = @Prefix;
        EXEC dbo.usp_NextDocumentNumber @Series = @Series, @Period = @DatePart, @Next = @Serial OUTPUT;

        DECLARE @VoucherNo NVARCHAR(50) =
            @Prefix + '-' + @DatePart + '-' + FORMAT(@Serial, 'D4');

        /* ----------------- RECEIVE ----------------- */
        IF @TransType = 'Receive'
        BEGIN
            IF @PaymentLedger IS NULL
                THROW 50001, 'PaymentLedger (GL) required for Receive', 1;

            -- Dr Cash/Bank
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,'GL',@PaymentLedger,@PaymentMethod,
               @PaymentLedger,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
               @UserID,dbo.fn_BusinessNow());

            -- Cr Customer/Supplier
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,@RefType,@RefID,@PaymentMethod,
               NULL,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
               @UserID,dbo.fn_BusinessNow());
        END

        /* ----------------- PAYMENT ----------------- */
        ELSE IF @TransType = 'Payment'
        BEGIN
            IF @PaymentLedger IS NULL
                THROW 50002, 'PaymentLedger (GL) required for Payment', 1;

            -- Dr Counterparty
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,@RefType,@RefID,@PaymentMethod,
               NULL,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
               @UserID,dbo.fn_BusinessNow());

            -- Cr Cash/Bank
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,'GL',@PaymentLedger,@PaymentMethod,
               @PaymentLedger,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
               @UserID,dbo.fn_BusinessNow());
        END

        /* ----------------- SALES ----------------- */
        ELSE IF @TransType = 'Sales'
        BEGIN
            IF @OtherLedgerID IS NULL
                THROW 50003, 'OtherLedgerID (Sales Income GL) required for Sales', 1;

            -- Dr Customer
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,'Customer',@RefID,@PaymentMethod,
               NULL,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
               @UserID,dbo.fn_BusinessNow());

            -- Cr Sales Income GL
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,'GL',@OtherLedgerID,@PaymentMethod,
               @OtherLedgerID,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
               @UserID,dbo.fn_BusinessNow());
        END

        /* ----------------- PURCHASE ----------------- */
        ELSE IF @TransType = 'Purchase'
        BEGIN
            IF @OtherLedgerID IS NULL
                THROW 50004, 'OtherLedgerID (Purchase GL) required for Purchase', 1;

            -- Dr Purchase/Inventory GL
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,'GL',@OtherLedgerID,@PaymentMethod,
               @OtherLedgerID,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
               @UserID,dbo.fn_BusinessNow());

            -- Cr Supplier
            INSERT INTO AccountTransactions
              (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
               PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
               UserID,CreatedDate)
            VALUES
              (@TransDate,@VoucherNo,@TransType,@RefType,@RefID,@PaymentMethod,
               NULL,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
               @UserID,dbo.fn_BusinessNow());
        END

        /* ----------------- RETURN ----------------- */
        ELSE IF @TransType = 'Return'
        BEGIN
            IF @OtherLedgerID IS NULL
                THROW 50005, 'OtherLedgerID (Return GL) required for Return', 1;

            IF @RefType='Customer'
            BEGIN
                -- Dr Sales Return GL
                INSERT INTO AccountTransactions
                  (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
                   PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
                   UserID,CreatedDate)
                VALUES
                  (@TransDate,@VoucherNo,@TransType,'GL',@OtherLedgerID,@PaymentMethod,
                   @OtherLedgerID,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
                   @UserID,dbo.fn_BusinessNow());

                -- Cr Customer
                INSERT INTO AccountTransactions
                  (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
                   PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
                   UserID,CreatedDate)
                VALUES
                  (@TransDate,@VoucherNo,@TransType,'Customer',@RefID,@PaymentMethod,
                   NULL,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
                   @UserID,dbo.fn_BusinessNow());
            END
            ELSE
            BEGIN
                -- Dr Supplier
                INSERT INTO AccountTransactions
                  (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
                   PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
                   UserID,CreatedDate)
                VALUES
                  (@TransDate,@VoucherNo,@TransType,'Supplier',@RefID,@PaymentMethod,
                   NULL,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
                   @UserID,dbo.fn_BusinessNow());

                -- Cr Purchase Return GL
                INSERT INTO AccountTransactions
                  (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
                   PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
                   UserID,CreatedDate)
                VALUES
                  (@TransDate,@VoucherNo,@TransType,'GL',@OtherLedgerID,@PaymentMethod,
                   @OtherLedgerID,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
                   @UserID,dbo.fn_BusinessNow());
            END
        END

        /* ----------------- TRANSFER ----------------- */
        ELSE IF @TransType = 'Transfer'
        BEGIN
            IF @OtherLedgerID IS NULL OR @PaymentLedger IS NULL
                THROW 50007, 'Both source and destination ledger IDs are required for Transfer', 1;

            -- Dr Destination
            INSERT INTO AccountTransactions
                (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
                 PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
                 UserID,CreatedDate)
            VALUES
                (@TransDate,@VoucherNo,@TransType,'GL',@PaymentLedger,@PaymentMethod,
                 @PaymentLedger,@ChequeNo,@ChequeDate,@Amount,'Dr',@Description,
                 @UserID,dbo.fn_BusinessNow());

            -- Cr Source
            INSERT INTO AccountTransactions
                (TransDate,VoucherNo,TransType,RefType,RefID,PaymentMethod,
                 PaymentLedger,ChequeNo,ChequeDate,Amount,DrCrType,Description,
                 UserID,CreatedDate)
            VALUES
                (@TransDate,@VoucherNo,@TransType,'GL',@OtherLedgerID,@PaymentMethod,
                 @OtherLedgerID,@ChequeNo,@ChequeDate,@Amount,'Cr',@Description,
                 @UserID,dbo.fn_BusinessNow());
        END

        ELSE
        BEGIN
            THROW 50006, 'Unsupported TransType', 1;
        END

        SET @VoucherNoOut = @VoucherNo;
        COMMIT TRAN;
        SELECT @VoucherNo AS VoucherNo;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END

