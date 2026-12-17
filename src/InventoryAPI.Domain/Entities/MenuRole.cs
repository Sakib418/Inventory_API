using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>MenuRoles</c>.</summary>
    public class MenuRole
    {
        public int MenuRoleId { get; set; }

        // Foreign key to Menu
        public int MenuId { get; set; }
        public virtual Menu? Menu { get; set; }

        // Foreign key to the Identity role (AspNetRoles.Id). Kept as a raw Guid so the Domain
        // layer carries no dependency on ASP.NET Identity; the role itself is resolved in the
        // Infrastructure layer where Identity lives.
        public Guid RoleId { get; set; }
    }
}
