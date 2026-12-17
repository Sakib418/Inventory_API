using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>
    /// Audit trail for category changes. Written by the <c>sp_UpdateCategory</c> and
    /// <c>sp_DeleteCategory</c> stored procedures, so the table must exist even though no
    /// C# code reads or writes it directly.
    /// </summary>
    public class CategoryHistory
    {
        public int HistoryID { get; set; }

        public int? CategoryID { get; set; }

        public string? CategoryName { get; set; }

        public string? ActionType { get; set; }

        public DateTime? ActionDate { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? CreateAt { get; set; }

        public Guid? UpdatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
