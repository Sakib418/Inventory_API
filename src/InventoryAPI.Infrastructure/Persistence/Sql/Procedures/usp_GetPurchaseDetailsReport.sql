
--  [dbo].[usp_GetPurchaseDetailsReport] '2025-09-01','2025-10-07'
CREATE OR ALTER PROCEDURE [dbo].[usp_GetPurchaseDetailsReport]
(
    @FromDate DATE,
    @ToDate   DATE
)
AS
BEGIN
    SET NOCOUNT ON;

    /*  Main purchase details with supplier & product wise totals
        Includes any return qty/amount against each purchase line */
    
	
	SELECT (select CompanyName  from Company) Company,
		(select +'Address : '+Address + CHAR(13) + CHAR(10) +'Tel : '+  Phone +CHAR(13) + CHAR(10) +'Email : '+ Email   from Company) Comapny_Address,* 
		FROM
	(
	SELECT
        p.PurchaseID,
        p.PurchaseDate,
        p.InvoiceNo,
        p.SupplierInvoiceNo,
		Sup.SupplierName,
        p.SupplierID,
        pd.Quantity       AS PurchaseQty,
        pd.UnitPrice,
        pd.LineTotal      AS PurchaseLineTotal,
		pro.ProductDescription ,
		Pro.Model , Pro.Size,Pro.Code ,
        -- Return info aggregated per PurchaseDetail row
        ISNULL(ret.TotalReturnQty,   0) AS ReturnQty,
        ISNULL(ret.TotalReturnAmount,0) AS ReturnAmount,

        -- Net figures after returns
        (pd.Quantity - ISNULL(ret.TotalReturnQty,0))                 AS NetQty,
        (pd.LineTotal - ISNULL(ret.TotalReturnAmount,0))             AS NetLineTotal
   
    FROM Purchases p
    INNER JOIN PurchaseDetails pd
        ON p.PurchaseID = pd.PurchaseID
	INNER JOIN Products Pro ON Pro.ProductID = pd.ProductID   
    LEFT OUTER JOIN Suppliers Sup ON Sup.SupplierID= p.SupplierID
	OUTER APPLY
    (
        SELECT
            SUM(prd.Quantity)                AS TotalReturnQty,
            SUM(prd.Subtotal)                AS TotalReturnAmount
        FROM PurchaseReturns pr
        INNER JOIN PurchaseReturnDetails prd
            ON pr.PurchaseReturnID = prd.PurchaseReturnID
        WHERE pr.PurchaseID = p.PurchaseID
          AND prd.ProductID  = pd.ProductID
    ) ret
    -- Whole days: PurchaseDate is a datetime, so "<= @ToDate" (midnight) dropped the last day.
    WHERE CAST(p.PurchaseDate AS DATE) BETWEEN @FromDate AND @ToDate
    
) A
ORDER BY A.PurchaseDate, A.PurchaseID, A.ProductDescription;
END


