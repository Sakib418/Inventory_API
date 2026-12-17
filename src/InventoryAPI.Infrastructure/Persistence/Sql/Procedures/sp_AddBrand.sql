
CREATE OR ALTER PROCEDURE [dbo].[sp_AddBrand]
    @BrandName NVARCHAR(100),
    @CreatedBy uniqueidentifier
AS
BEGIN
    INSERT INTO Brands (BrandName,CreatedBy, CreatedAt)
    VALUES (@BrandName, @CreatedBy, dbo.fn_BusinessNow()); -- shop time; GETUTCDATE() dated brands a day early before 06:00

    RETURN CAST(SCOPE_IDENTITY() AS INT);
END


