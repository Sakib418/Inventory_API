namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    /// <summary>
    /// The default for date columns: the shop's local time (UTC+06:00), as an inline expression.
    /// Deliberately not <c>dbo.fn_BusinessNow()</c>: a default constraint that references a function
    /// makes SQL Server refuse every later <c>CREATE OR ALTER</c> of that function. Same offset as
    /// fn_BusinessNow and <see cref="Domain.Common.BusinessClock"/>; change all three together.
    /// </summary>
    internal static class BusinessTimeSql
    {
        public const string Now = "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))";
    }
}
