-- Issues the next number of a numbering series within a period, safely under concurrency.
--
--   @Series  document prefix: 'S' (sale), 'P' (purchase), 'SR' (sales return), 'PR' (purchase return)
--            or ledger voucher prefix: 'PA', 'RC', 'PU', 'SA', 'RT', 'TR', 'TX'
--            or 'Q' (quotation, numbered ETQ-MM-yyyy-0001)
--   @Period  'yy-MM' for documents, 'yy-MM-dd' for vouchers, 'MM-yyyy' for quotations
--            (numbering restarts each period)
--
-- Replaces the old "read MAX()+1 then insert" pattern, where two postings at the same moment read
-- the same MAX and one of them died on the unique index. Here the counter row is incremented by a
-- single UPDATE, whose row lock is held until the caller's transaction ends: concurrent postings
-- queue on it, and a posting that rolls back gives its number back (numbering stays gapless).
--
-- The first call for a series+period creates the counter row, seeded from the highest number
-- already issued in that period. Documents created before this counter existed are therefore
-- respected, and no number is ever issued twice. (UPDLOCK, HOLDLOCK) makes that create-if-missing
-- race-free: a second caller waits, then finds the row.
CREATE OR ALTER PROCEDURE [dbo].[usp_NextDocumentNumber]
    @Series VARCHAR(4),
    @Period VARCHAR(8),
    @Next   INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;  -- nests inside the caller's transaction; makes a standalone call safe too

    IF NOT EXISTS (SELECT 1 FROM dbo.DocumentNumberCounters WITH (UPDLOCK, HOLDLOCK)
                   WHERE Series = @Series AND Period = @Period)
    BEGIN
        DECLARE @Seed INT;
        DECLARE @Prefix VARCHAR(16);

        IF @Series IN ('S', 'P', 'SR', 'PR')
        BEGIN
            SET @Prefix = @Series + @Period + '-';                 -- e.g. 'S26-12-'
            SELECT @Seed = MAX(TRY_CAST(SUBSTRING(No, LEN(@Prefix) + 1, 20) AS INT))
            FROM (
                SELECT InvoiceNo AS No FROM dbo.Sales WHERE @Series = 'S' AND InvoiceNo LIKE @Prefix + '%'
                UNION ALL
                SELECT InvoiceNo FROM dbo.Purchases WHERE @Series = 'P' AND InvoiceNo LIKE @Prefix + '%'
                UNION ALL
                SELECT SalesReturnNo FROM dbo.SalesReturns WHERE @Series = 'SR' AND SalesReturnNo LIKE @Prefix + '%'
                UNION ALL
                SELECT PurchaseReturnNo FROM dbo.PurchaseReturns WHERE @Series = 'PR' AND PurchaseReturnNo LIKE @Prefix + '%'
            ) issued;
        END
        ELSE IF @Series = 'Q'
        BEGIN
            SET @Prefix = 'ETQ-' + @Period + '-';                  -- e.g. 'ETQ-12-2026-'
            SELECT @Seed = MAX(TRY_CAST(SUBSTRING(QuotationNo, LEN(@Prefix) + 1, 20) AS INT))
            FROM dbo.QuotationHeader
            WHERE QuotationNo LIKE @Prefix + '%';
        END
        ELSE
        BEGIN
            SET @Prefix = @Series + '-' + @Period + '-';           -- e.g. 'SA-26-12-03-'
            SELECT @Seed = MAX(TRY_CAST(SUBSTRING(VoucherNo, LEN(@Prefix) + 1, 20) AS INT))
            FROM dbo.AccountTransactions
            WHERE VoucherNo LIKE @Prefix + '%';
        END

        INSERT INTO dbo.DocumentNumberCounters (Series, Period, LastNumber)
        VALUES (@Series, @Period, ISNULL(@Seed, 0));
    END

    UPDATE dbo.DocumentNumberCounters
    SET @Next = LastNumber = LastNumber + 1
    WHERE Series = @Series AND Period = @Period;

    COMMIT;
END
