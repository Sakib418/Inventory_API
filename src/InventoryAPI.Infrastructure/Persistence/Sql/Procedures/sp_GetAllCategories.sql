CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllCategories]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CategoryID, CategoryName,CreatedBy, CreatedAt,UpdatedBy, UpdatedAt
    FROM Categories;
END

