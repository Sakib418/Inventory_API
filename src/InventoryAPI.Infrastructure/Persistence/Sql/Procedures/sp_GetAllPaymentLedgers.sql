
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllPaymentLedgers]
 
AS
BEGIN
    SET NOCOUNT ON;
	--Select * from GeneralLedger

	Select LedgerID,LedgerName,LedgerType, OpeningBalance from GeneralLedger 
	--where LedgerName like 'Cash%' OR LedgerName like 'Bank%' OR LedgerName like 'Mobile%' order by LedgerName

end

