CREATE OR ALTER PROCEDURE [dbo].[sp_AddCategory]
    @CategoryName NVARCHAR(100),
	@CreatedBy uniqueidentifier
	
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Categories (CategoryName,CreatedBy,CreatedAt,UpdatedBy,UpdatedAt)
    VALUES (@CategoryName,@CreatedBy,dbo.fn_BusinessNow(),@CreatedBy,dbo.fn_BusinessNow());

    -- Return the newly inserted CategoryID
    RETURN CAST(SCOPE_IDENTITY() AS INT);
END

