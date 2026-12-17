namespace InventoryAPI.Domain.Entities
{
    /// <summary>
    /// Maps to table <c>DocumentNumberCounters</c>: the last number issued for one numbering series
    /// in one period, e.g. <c>("S", "26-12")</c> → <c>S26-12-000042</c>, or a ledger voucher series
    /// per day, e.g. <c>("SA", "26-12-03")</c> → <c>SA-26-12-03-0007</c>.
    /// </summary>
    /// <remarks>
    /// Written only by <c>usp_NextDocumentNumber</c>, which increments the row atomically inside
    /// the posting transaction: concurrent postings queue on the row instead of reading the same
    /// MAX()+1, and a rolled-back posting gives its number back, so numbering stays gapless.
    /// </remarks>
    public class DocumentNumberCounter
    {
        /// <summary>Document prefix (<c>S</c>, <c>P</c>, <c>SR</c>, <c>PR</c>) or voucher prefix (<c>SA</c>, <c>RC</c>, ...).</summary>
        public string Series { get; set; } = string.Empty;

        /// <summary><c>yy-MM</c> for documents, <c>yy-MM-dd</c> for vouchers.</summary>
        public string Period { get; set; } = string.Empty;

        public int LastNumber { get; set; }
    }
}
