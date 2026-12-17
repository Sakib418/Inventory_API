 CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllBrands]
AS
BEGIN
    SELECT [BrandID],
           [BrandName],
           [CreatedBy],
           [CreatedAt]
    FROM [dbo].[Brands];
END

