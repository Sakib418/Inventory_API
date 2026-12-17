namespace InventoryAPI.Domain.Entities
{
    /// <summary>
    /// Maps to table <c>ReferenceType</c>. Classifies what an <see cref="AccountTransaction"/>
    /// refers to; the reports match on <see cref="RefTypeName"/> rather than the id.
    /// </summary>
    public class ReferenceType
    {
        public int RefTypeID { get; set; }

        public string RefTypeName { get; set; } = string.Empty;
    }
}
