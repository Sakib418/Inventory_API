-- The shop's local date and time (Bangladesh, UTC+06:00). Use it wherever "now" or "today" means
-- a business date: document dates and numbering periods, report defaults, audit timestamps.
--
-- GETDATE() is the database server's clock, which is UTC on Azure SQL and in the Docker image:
-- before 06:00 in Dhaka it was still the previous day, so a sale made at 05:30 was dated, numbered
-- and reported as yesterday's.
--
-- A fixed offset, not AT TIME ZONE: Bangladesh has not observed daylight saving since 2009, and
-- this works on any SQL Server version regardless of the server's own time zone. The C# side
-- uses the same offset (InventoryAPI.Domain.Common.BusinessClock); change both together.
CREATE OR ALTER FUNCTION [dbo].[fn_BusinessNow]()
RETURNS DATETIME
AS
BEGIN
    RETURN CAST(DATEADD(MINUTE, 360, SYSUTCDATETIME()) AS DATETIME);
END
