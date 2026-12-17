
CREATE OR ALTER PROCEDURE [dbo].[sp_GetCategoryById]
    @CategoryID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CategoryID, CategoryName,CreatedBy, CreatedAt,UpdatedBy, UpdatedAt
    FROM Categories
    WHERE CategoryID = @CategoryID;
END

