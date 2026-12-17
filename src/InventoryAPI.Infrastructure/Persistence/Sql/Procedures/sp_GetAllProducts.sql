
--Exec [dbo].[sp_GetAllProducts]

CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllProducts]
AS
BEGIN
    select 
        ProductId, ProductCode, 
        ISNULL(ISNULL(ProductDescription, 'N/A') 
        + ' |Category:' + ISNULL(CA.CategoryName, 'N/A') 
        + ' |Brand:' + ISNULL(BR.BrandName, 'N/A') 
        + ' |SIH:' + CAST(P.SIH AS VARCHAR(20)), 'N/A') AS ProductDescription,
        EnteredOn, IsActive,MeasureUnit,P.CategoryID, 
        P.BrandID,SalePrice, ReorderLevel ,
        Barcode,Size, Code, Model,p.SIH
    from Products P
     LEFT OUTER JOIN Categories CA ON CA.CategoryID = P.CategoryID
     LEFT OUTER JOIN Brands BR ON BR.BrandID = P.BrandID
     ORDER BY 
    CASE 
        WHEN ISNULL(P.SIH, 0) < ISNULL(P.ReorderLevel, 0) THEN 0   -- show first
        WHEN ISNULL(P.SIH, 0) > ISNULL(P.ReorderLevel, 0) THEN 1   -- show second
        ELSE 2                               -- equal goes last
    END,
    P.SIH ASC;  
END

