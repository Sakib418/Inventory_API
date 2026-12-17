
CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateCategory]
    @CategoryID INT,
    @CategoryName NVARCHAR(100),
	@UpdatedBy uniqueidentifier
AS
BEGIN
    SET NOCOUNT ON;

    -- Save old data into history before update
    INSERT INTO CategoryHistory (CategoryID, CategoryName, ActionType,CreatedBy,CreateAt)
    SELECT CategoryID, CategoryName, 'UPDATE',CreatedBy,CreatedAt
    FROM Categories
    WHERE CategoryID = @CategoryID;

    -- Perform update
    UPDATE Categories
    SET CategoryName = @CategoryName,UpdatedBy = @UpdatedBy,UpdatedAt = dbo.fn_BusinessNow()
    WHERE CategoryID = @CategoryID;
END

