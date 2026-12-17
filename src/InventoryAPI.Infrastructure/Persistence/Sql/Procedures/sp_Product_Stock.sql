-- Backs the "StockDetails" report in ReportCatalog: a plain stock-on-hand listing.
-- The Company / Comapny_Address columns supply the report header and are shaped exactly as
-- the other report procedures shape them (the misspelling is deliberate and matched by
-- ReportDefinition.CompanyAddressField).
CREATE OR ALTER PROCEDURE [dbo].[sp_Product_Stock]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT (SELECT TOP 1 CompanyName FROM Company) AS Company,
           (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10)
                       + 'Tel : ' + Phone + CHAR(13) + CHAR(10)
                       + 'Email : ' + Email FROM Company) AS Comapny_Address,
           P.ProductID   AS ProductId,
           P.ProductCode,
           P.ProductDescription,
           ISNULL(P.SIH, 0) AS SIH
    FROM Products P
    WHERE P.IsActive = 1
    ORDER BY P.ProductCode;
END
