

CREATE OR ALTER PROCEDURE [dbo].[sp_DeleteCategory]
    @CategoryID INT,
	@CreatedBy int
AS
BEGIN
    SET NOCOUNT ON;

    -- Save old data into history before delete
    INSERT INTO CategoryHistory (CategoryID, CategoryName, ActionType,CreatedBy,CreateAt)
    SELECT CategoryID, CategoryName, 'DELETE',CreatedBy,CreatedAt
    FROM Categories
    WHERE CategoryID = @CategoryID;

    -- Perform delete
    DELETE FROM Categories
    WHERE CategoryID = @CategoryID;
END

