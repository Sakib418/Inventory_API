-- One quotation with its lines, for the report catalog's "Quotation" (printable PDF).
-- Header fields repeat on every line; the renderer lifts them into the document's header and
-- summary. Company / Comapny_Address feed the letterhead like every other report.
--EXEC [dbo].[usp_GetQuotationReport] @QuotationHeaderID = 1
CREATE OR ALTER PROCEDURE [dbo].[usp_GetQuotationReport]
(
    @QuotationHeaderID INT
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Company         = (SELECT TOP 1 CompanyName FROM dbo.Company),
        Comapny_Address = (SELECT TOP 1 'Address : ' + Address + CHAR(13) + CHAR(10) + 'Tel : ' + Phone
                                        + CHAR(13) + CHAR(10) + 'Email : ' + Email FROM dbo.Company),
        h.QuotationNo,
        h.QuotationDate,
        c.CustomerName,
        c.Address,
        c.Phone,
        p.ProductCode,
        p.ProductDescription,
        p.Size,
        p.Model,
        p.MeasureUnit,
        d.Quantity,
        d.UnitPrice,
        LineTotal  = d.Quantity * d.UnitPrice,
        Subtotal   = h.TotalAmount,
        h.VatPercent,
        VatAmount  = ROUND(h.TotalAmount * ISNULL(h.VatPercent, 0) / 100, 2),
        h.GrandTotal
    FROM dbo.QuotationHeader h
    INNER JOIN dbo.QuotationDetails d ON d.QuotationHeaderID = h.QuotationHeaderID
    LEFT JOIN dbo.Customers c ON c.CustomerID = h.CustomerID
    LEFT JOIN dbo.Products p ON p.ProductID = d.ProductID
    WHERE h.QuotationHeaderID = @QuotationHeaderID
    ORDER BY d.QuotationDetailsID;
END
