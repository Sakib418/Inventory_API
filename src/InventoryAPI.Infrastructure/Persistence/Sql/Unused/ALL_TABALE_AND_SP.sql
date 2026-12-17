
CREATE PROCEDURE [dbo].[ALL_TABALE_AND_SP]

AS
BEGIN

SELECT 
    TABLE_SCHEMA AS [SchemaName],
    'SELECT * FROM ' + TABLE_NAME AS [TableName]
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_SCHEMA, TABLE_NAME;

SELECT 
    SPECIFIC_SCHEMA AS [SchemaName],
    SPECIFIC_NAME AS [StoredProcedureName]
FROM INFORMATION_SCHEMA.ROUTINES
WHERE ROUTINE_TYPE = 'PROCEDURE'
ORDER BY SPECIFIC_SCHEMA, SPECIFIC_NAME;

--************************** ALL TABLE **********************

-- ***  User & Roles **
	SELECT * FROM AspNetRoleClaims
	SELECT * FROM AspNetRoles
	SELECT * FROM AspNetUserClaims
	SELECT * FROM AspNetUserLogins
	SELECT * FROM AspNetUserRoles
	SELECT * FROM AspNetUsers
	SELECT * FROM AspNetUserTokens
	SELECT * FROM __EFMigrationsHistory

-- *** Master Date **
	SELECT * FROM Company
	SELECT * FROM Categories
	SELECT * FROM Brands
	SELECT * FROM Customers
	SELECT * FROM Suppliers
	SELECT * FROM Products

	--sp_AddCategory
	--sp_AddBrand
	--sp_AddCustomer
	--sp_AddProduct
	--sp_AddSupplier

-- ** Purchases Entry **
	SELECT * FROM Purchases
	SELECT * FROM PurchaseDetails

	--sp_AddPurchase
	--sp_AddPurchaseItem

-- ** Purchases Return **
	SELECT * FROM PurchaseReturns
	SELECT * FROM PurchaseReturnDetails

	--sp_AddPurchaseReturnDetail
	--sp_AddPurchaseReturnHeader

-- ** Sales Entry **
	SELECT * FROM Sales
	SELECT * FROM SaleDetails
	SELECT * FROM SalesWiseGRNDetails

	--sp_AddSales
	--sp_AddSalesItem
	--SaveSalesWiseGRNDetail

-- ** Sales Return **
	SELECT * FROM SalesReturns
	SELECT * FROM SalesReturnDetails

-- ** Accounts **
	SELECT * FROM GeneralLedger
	SELECT * FROM AccountTransactions

	--usp_InsertAccountTransaction_Fix

-- *********** Not Used 

	SELECT * FROM Brand
	SELECT * FROM CategoryHistory
	SELECT * FROM ReferenceType


--- ******************** Other SP ********************


-- ** Get Data ** --

	--sp_Dashbord -- All Dashbord
	--sp_GetAllAccountTransactions
	--sp_GetAllBrands 
	--sp_GetAllCategories
	--sp_GetAllCustomers
	--sp_GetAllPaymentLedgers
	--sp_GetAllProducts
	--sp_GetAllPurchaseReturnsWithDetails
	--sp_GetAllReferenceTypes
	--sp_GetAllSales
	--sp_GetAllSuppliers
	--sp_GetCategoryById
	--sp_GetProductById
	--sp_GetPurchaseByItemID
	--sp_GetPurchaseInvoiceBySupplierID

-- ** Update/Delete/Generate ** --

	--sp_UpdateCategory
	--sp_DeleteCategory
	--sp_GenerateInvoiceNo



-- *** Report ***--

	--** ACCOUNTS Report 
		--usp_GetLedgerReport					-- Ledger Report
		--usp_GetLedgerBalance					-- Ledger Balance
		--usp_DailyCashInHand					-- Daily Cash In Hand
		--usp_GetAgingReport					-- Aging Report
		--usp_GetProfitAndLoss					-- Profit And Loss
		--usp_GetTrialBalance					-- Trial Balance
	
	--** OTHERS Report
		--usp_GetStockDetailsReport				-- Stock Report
		--usp_GetPurchaseDetailsReport			--  Purchase Details Report
		--usp_GetInvoiceReport					-- Invoice Report (Sales Report)
		--[dbo].[usp_GetSalesDetailsReport]		-- Sales Details Report

END

