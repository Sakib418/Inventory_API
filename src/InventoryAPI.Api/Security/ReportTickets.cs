using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;

namespace InventoryAPI.Api.Security
{
    /// <summary>
    /// Short-lived, single-report download tickets. Report files are opened in a new browser tab
    /// (<c>window.open</c>), which cannot send the JWT header; instead the signed-in page asks for a
    /// ticket and appends it to the report URL.
    /// </summary>
    /// <remarks>
    /// A ticket is bound to the exact report request (endpoint, report name, format and every
    /// parameter) and expires after <see cref="Lifetime"/>, so a URL that leaks into a log or
    /// browser history can only re-download that same report, briefly. Tickets are signed and
    /// timed by ASP.NET Data Protection; nothing is stored server-side.
    /// </remarks>
    public sealed class ReportTickets
    {
        public const string QueryKey = "ticket";

        private readonly ITimeLimitedDataProtector _protector;

        public ReportTickets(IDataProtectionProvider provider, IConfiguration configuration)
            : this(provider, TimeSpan.FromSeconds(configuration.GetValue("Reports:TicketLifetimeSeconds", 120)))
        {
        }

        public ReportTickets(IDataProtectionProvider provider, TimeSpan lifetime)
        {
            _protector = provider.CreateProtector("InventoryAPI.ReportTickets.v1").ToTimeLimitedDataProtector();
            Lifetime = lifetime;
        }

        public TimeSpan Lifetime { get; }

        /// <summary>Issues a ticket for one report request on behalf of <paramref name="userId"/>.</summary>
        public string Issue(string userId, string endpoint, IEnumerable<KeyValuePair<string, string>> query)
            => _protector.Protect(userId + "\n" + Canonical(endpoint, query), Lifetime);

        /// <summary>True when the ticket is genuine, unexpired and was issued for exactly this request.</summary>
        public bool IsValidFor(string? ticket, string endpoint, IEnumerable<KeyValuePair<string, string>> query)
        {
            if (string.IsNullOrWhiteSpace(ticket))
                return false;

            try
            {
                var payload = _protector.Unprotect(ticket);
                var newline = payload.IndexOf('\n');
                return newline >= 0 && payload[(newline + 1)..] == Canonical(endpoint, query);
            }
            catch (CryptographicException)
            {
                return false; // tampered, expired, or signed with another key
            }
        }

        /// <summary>
        /// Order-independent form of a request: keys are case-insensitive (as model binding is),
        /// values are exact, and the ticket itself is left out.
        /// </summary>
        private static string Canonical(string endpoint, IEnumerable<KeyValuePair<string, string>> query)
            => endpoint.ToLowerInvariant() + "?" + string.Join("&", query
                .Where(p => !p.Key.Equals(QueryKey, StringComparison.OrdinalIgnoreCase))
                .Select(p => (Key: p.Key.ToLowerInvariant(), p.Value))
                .OrderBy(p => p.Key, StringComparer.Ordinal)
                .ThenBy(p => p.Value, StringComparer.Ordinal)
                .Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)));
    }
}
