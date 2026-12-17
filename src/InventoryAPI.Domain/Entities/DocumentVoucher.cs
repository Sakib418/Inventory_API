namespace InventoryAPI.Domain.Entities
{
    /// <summary>
    /// Links a ledger voucher (both rows of one AccountTransactions entry) to the document that
    /// posted it, so deleting the document can reverse exactly its vouchers.
    /// </summary>
    public class DocumentVoucher
    {
        public string VoucherNo { get; set; } = string.Empty;

        /// <summary>'Sale', 'Purchase', 'PurchaseReturn' or 'SalesReturn'.</summary>
        public string SourceType { get; set; } = string.Empty;

        public int SourceID { get; set; }

        /// <summary>The RV-… voucher that reversed this one, once the document was deleted.</summary>
        public string? ReversalVoucherNo { get; set; }
    }
}
