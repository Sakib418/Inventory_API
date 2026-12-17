namespace InventoryAPI.Application.DTOs.Auth
{
    /// <summary>
    /// Body of <c>POST /api/Auth/refresh</c>. Tokens travel in the body, never the query string,
    /// so they stay out of server, proxy and browser-history logs.
    /// </summary>
    public class RefreshTokenRequest
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }
}
