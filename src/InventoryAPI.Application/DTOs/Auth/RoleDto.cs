namespace InventoryAPI.Application.DTOs.Auth
{
    // Mirrors the serialized shape of IdentityRole<Guid> so GET /api/Auth/roles keeps the
    // exact same JSON ({id, name, normalizedName, concurrencyStamp}). Keeping this DTO in the
    // Application layer lets IAuthService stay free of any ASP.NET Identity dependency; the
    // mapping from IdentityRole happens in Infrastructure where Identity lives.
    public class RoleDto
    {
        public Guid Id { get; set; }
        public string? Name { get; set; }
        public string? NormalizedName { get; set; }
        public string? ConcurrencyStamp { get; set; }
    }
}
