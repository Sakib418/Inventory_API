
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllReferenceTypes]
 
AS
BEGIN
    SET NOCOUNT ON;
	Select RefTypeID,RefTypeName from ReferenceType;
end

