namespace InventoryAPI.Domain.Common
{
    /// <summary>
    /// The shop's local date and time: Bangladesh, UTC+06:00. Use it wherever "now" or "today"
    /// means a business date (document dates, created-on stamps, report file names).
    /// <see cref="DateTime.Now"/> is the web server's clock, which is UTC on Azure App Service, so
    /// a sale made before 06:00 in Dhaka was dated the previous day. Token expiry and other
    /// security timestamps stay on <see cref="DateTime.UtcNow"/>.
    /// A fixed offset: Bangladesh has no daylight saving (since 2009), and it needs no time-zone
    /// database in the container. The database's <c>dbo.fn_BusinessNow()</c> uses the same
    /// offset; change both together.
    /// </summary>
    public static class BusinessClock
    {
        public static readonly TimeSpan UtcOffset = TimeSpan.FromHours(6);

        /// <summary>Local business time, as an unspecified-kind DateTime (what the columns hold).</summary>
        public static DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow + UtcOffset, DateTimeKind.Unspecified);

        public static DateTime Today => Now.Date;
    }
}
