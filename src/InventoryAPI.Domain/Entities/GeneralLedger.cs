namespace InventoryAPI.Domain.Entities
{
    /// <summary>
    /// Chart of accounts. Maps to table <c>GeneralLedger</c>; surfaced through the API as
    /// "payment ledger".
    /// </summary>
    public class GeneralLedger
    {
        public int LedgerID { get; set; }

        public string LedgerName { get; set; } = string.Empty;

        public string LedgerType { get; set; } = string.Empty;

        public decimal? OpeningBalance { get; set; }
    }
}
