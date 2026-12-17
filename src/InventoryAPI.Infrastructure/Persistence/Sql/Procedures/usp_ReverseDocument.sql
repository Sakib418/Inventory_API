-- Reverses every ledger voucher a document posted, when the document is deleted.
--
--   @SourceType  'Sale', 'Purchase', 'PurchaseReturn' or 'SalesReturn' (as in DocumentVouchers)
--   @SourceID    the document's id
--   @UserID      who deleted it (recorded on the reversing rows)
--
-- Each voucher linked to the document (DocumentVouchers) gets a contra voucher, RV-yy-MM-dd-0001,
-- dated on the ORIGINAL voucher's date: the same rows with Dr and Cr swapped, described
-- "Reversal of <voucher>: <original description>". Every period therefore nets to zero, as if the
-- document had never been posted, while the original rows stay as an audit trail. The link
-- records the reversal (ReversalVoucherNo), so a voucher is never reversed twice.
--
-- A document with no linked voucher is refused: its ledger rows cannot be identified (posted
-- before DocumentVouchers existed, and not matched by the backfill), and deleting the document
-- would leave them behind.
CREATE OR ALTER PROCEDURE [dbo].[usp_ReverseDocument]
    @SourceType VARCHAR(20),
    @SourceID   INT,
    @UserID     NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @Vouchers TABLE (VoucherNo NVARCHAR(50) PRIMARY KEY, TransDate DATE NOT NULL);

    INSERT INTO @Vouchers (VoucherNo, TransDate)
    SELECT d.VoucherNo, MIN(t.TransDate)
    FROM dbo.DocumentVouchers d WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN dbo.AccountTransactions t ON t.VoucherNo = d.VoucherNo
    WHERE d.SourceType = @SourceType AND d.SourceID = @SourceID AND d.ReversalVoucherNo IS NULL
    GROUP BY d.VoucherNo;

    IF NOT EXISTS (SELECT 1 FROM @Vouchers)
       AND NOT EXISTS (SELECT 1 FROM dbo.DocumentVouchers
                       WHERE SourceType = @SourceType AND SourceID = @SourceID)
        THROW 50040, 'This document''s ledger entries cannot be identified, so it cannot be deleted. Reverse them with a manual voucher first.', 1;

    DECLARE @VoucherNo NVARCHAR(50), @TransDate DATE, @Serial INT, @Period VARCHAR(8), @Reversal NVARCHAR(50);

    WHILE EXISTS (SELECT 1 FROM @Vouchers)
    BEGIN
        SELECT TOP 1 @VoucherNo = VoucherNo, @TransDate = TransDate FROM @Vouchers ORDER BY VoucherNo;

        SET @Period = FORMAT(@TransDate, 'yy-MM-dd');
        EXEC dbo.usp_NextDocumentNumber @Series = 'RV', @Period = @Period, @Next = @Serial OUTPUT;
        SET @Reversal = 'RV-' + @Period + '-' + FORMAT(@Serial, 'D4');

        INSERT INTO dbo.AccountTransactions
            (TransDate, VoucherNo, TransType, RefType, RefID, PaymentMethod, PaymentLedger,
             ChequeNo, ChequeDate, Amount, DrCrType, Description, UserID, CreatedDate)
        SELECT TransDate, @Reversal, TransType, RefType, RefID, PaymentMethod, PaymentLedger,
               ChequeNo, ChequeDate, Amount,
               CASE DrCrType WHEN 'Dr' THEN 'Cr' ELSE 'Dr' END,
               N'Reversal of ' + VoucherNo + N': ' + ISNULL(Description, N''),
               @UserID, dbo.fn_BusinessNow()
        FROM dbo.AccountTransactions
        WHERE VoucherNo = @VoucherNo;

        UPDATE dbo.DocumentVouchers SET ReversalVoucherNo = @Reversal WHERE VoucherNo = @VoucherNo;
        DELETE FROM @Vouchers WHERE VoucherNo = @VoucherNo;
    END

    COMMIT;
END
