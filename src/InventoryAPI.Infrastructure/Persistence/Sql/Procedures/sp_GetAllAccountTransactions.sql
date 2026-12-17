
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAllAccountTransactions]
 
AS
BEGIN
    SET NOCOUNT ON;
	Select 
	  [TransactionID]
      ,[TransDate]
      ,[VoucherNo]
      ,[TransType]
      ,[RefType]
      ,[RefID]
      ,[PaymentMethod]
      --,[PaymentLedger]
      --,[ChequeNo]
      --,[ChequeDate]
      ,[Amount]
      ,[DrCrType]
      ,[Description]
      ,[UserID]
      ,[CreatedDate] from AccountTransactions
end

