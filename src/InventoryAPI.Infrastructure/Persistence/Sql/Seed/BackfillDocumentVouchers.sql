-- Links ledger vouchers posted before DocumentVouchers existed to the document that posted them,
-- so those documents can be deleted (usp_ReverseDocument reverses exactly their vouchers).
--
-- Only exact matches of the descriptions the posting procedures write (every version of them):
-- a manual voucher that merely mentions an invoice number is never swept into that document's
-- reversal. A voucher matching more than one document is left unlinked. Safe to run again.
-- Documents left without a linked voucher cannot be deleted (usp_ReverseDocument refuses them).
WITH Patterns AS
(
    SELECT SourceType = 'Sale', SourceID = s.SaleID, Description = d.Text + s.InvoiceNo
    FROM dbo.Sales s
    CROSS JOIN (VALUES (N'Sales Invoice '), (N'Full paid for '), (N'Partial payment for  '),
                       (N'Partial payment for ')) d(Text)
    UNION ALL
    SELECT 'Purchase', p.PurchaseID, d.Text + p.InvoiceNo
    FROM dbo.Purchases p
    CROSS JOIN (VALUES (N'Purchase Invoice '), (N'Full payment for '), (N'Partial payment for ')) d(Text)
    UNION ALL
    SELECT 'SalesReturn', r.SalesReturnID, N'Sales Return No ' + r.SalesReturnNo FROM dbo.SalesReturns r
    UNION ALL
    SELECT 'PurchaseReturn', r.PurchaseReturnID, N'Purchase Return No ' + r.PurchaseReturnNo FROM dbo.PurchaseReturns r
),
Matches AS
(
    SELECT DISTINCT t.VoucherNo, p.SourceType, p.SourceID
    FROM dbo.AccountTransactions t
    INNER JOIN Patterns p ON p.Description = t.Description
)
INSERT INTO dbo.DocumentVouchers (VoucherNo, SourceType, SourceID)
SELECT m.VoucherNo, MIN(m.SourceType), MIN(m.SourceID)
FROM Matches m
WHERE NOT EXISTS (SELECT 1 FROM dbo.DocumentVouchers d WHERE d.VoucherNo = m.VoucherNo)
GROUP BY m.VoucherNo
HAVING COUNT(*) = 1;

