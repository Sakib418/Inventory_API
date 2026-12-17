using System;
using System.Collections.Generic;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Menus</c>.</summary>
    public class Menu
    {
        public int MenuId { get; set; }

        public int? ParentMenuId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Url { get; set; }

        public string? Icon { get; set; }

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Navigation property for parent-child hierarchy
        public virtual Menu? Parent { get; set; }

        public virtual ICollection<Menu> Children { get; set; } = new List<Menu>();

        // Role mapping (menu-to-role join; role is referenced by id, resolved in Infrastructure)
        public virtual ICollection<MenuRole> MenuRoles { get; set; } = new List<MenuRole>();
    }
}
