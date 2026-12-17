-- EXEC sp_ZakatCalculation

CREATE PROCEDURE [dbo].[sp_ZakatCalculation]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE 
        @TotalCash DECIMAL(18,2),
        @TotalBank DECIMAL(18,2),
		@TotalMobileBank DECIMAL(18,2),
        @TotalCustomerDue DECIMAL(18,2),
        @TotalSupplierDue DECIMAL(18,2),
        @TotalInventory DECIMAL(18,2),
        @NetAsset DECIMAL(18,2),
        @ZakatAmount DECIMAL(18,2),
		@TotalAsset DECIMAL(18,2)

    ---------------------- TOTAL CASH ----------------------
    SET @TotalCash =
        (	SELECT 
				SUM(CASE WHEN DrCrType='Dr' THEN Amount ELSE -Amount END)
			FROM AccountTransactions t 
			INNER JOIN GeneralLedger GL ON t.RefID = GL.LedgerID 
			WHERE t.RefType='GL'
			and GL.LedgerName like 'CASH%');

    ---------------------- TOTAL BANK BALANCE ----------------------
    SET @TotalBank =
        (	SELECT 
				SUM(CASE WHEN DrCrType='Dr' THEN Amount ELSE -Amount END)
			FROM AccountTransactions t 
			INNER JOIN GeneralLedger GL ON t.RefID = GL.LedgerID 
			WHERE t.RefType='GL'
			and GL.LedgerName like 'Bank%');

	---------------------- TOTAL MOBILE BANK BALANCE ----------------------
    SET @TotalBank =
        (	SELECT 
				SUM(CASE WHEN DrCrType='Dr' THEN Amount ELSE -Amount END)
			FROM AccountTransactions t 
			INNER JOIN GeneralLedger GL ON t.RefID = GL.LedgerID 
			WHERE t.RefType='GL'
			and GL.LedgerName like 'Mobile%');

    ---------------------- TOTAL CUSTOMER DUE ----------------------
    SET @TotalCustomerDue =
    (
        SELECT 
            SUM(CASE WHEN ISNULL(x.OutstandingBalance, 0) > 0 THEN x.OutstandingBalance ELSE 0 END)
        FROM Customers c
        CROSS APPLY (
            SELECT 
                ISNULL(c.OpeningBalance, 0) +
                ISNULL(SUM(CASE WHEN t.DrCrType = 'Dr' THEN t.Amount ELSE -t.Amount END), 0) AS OutstandingBalance
            FROM AccountTransactions t
            WHERE t.RefType = 'Customer' AND t.RefID = c.CustomerID
        ) AS x
    );

    ---------------------- TOTAL SUPPLIER DUE ----------------------
    SET @TotalSupplierDue =
    (
        SELECT 
            SUM(CASE WHEN ISNULL(x.OutstandingBalance, 0) > 0 THEN x.OutstandingBalance ELSE 0 END)
        FROM Suppliers s
        CROSS APPLY (
            SELECT 
                ISNULL(s.OpeningBalance, 0) +
                ISNULL(SUM(CASE WHEN t.DrCrType = 'Dr' THEN t.Amount ELSE -t.Amount END), 0) AS OutstandingBalance
            FROM AccountTransactions t
            WHERE t.RefType = 'Supplier' AND t.RefID = s.SupplierID
        ) AS x
    );

    ---------------------- TOTAL INVENTORY VALUE ----------------------
    SET @TotalInventory =
        (SELECT ISNULL(SUM(SIH*UnitPrice),0) TotalInventory FROM
	(
	
	SELECT 
		ISNULL((TotalPurchaseQty-TotalPurchaseReturnQty)-(TotalSalesQty-TotalSalesReturnQty),0) AS SIH ,
		* 
		FROM
		(
			select ITEM.ProductDescription, 
					P.InvoiceNo AS PurchaseInvoiceNo,
					P.PurchaseDate ,
					ISNULL(PQty,0) AS TotalPurchaseQty, ISNULL(SalesQty,0) AS TotalSalesQty,
					ISNULL(PRET.TotalPurchaseReturnQty,0) as TotalPurchaseReturnQty,
					ISNULL(SRET.TotalSalesReturnQty,0) as TotalSalesReturnQty,
					P.PurchaseID , PD.ProductID,
					pd.UnitPrice 
				
				FROM Purchases P
				INNER JOIN PurchaseDetails PD ON P.PurchaseID = PD.PurchaseID
				INNER JOIN Products ITEM ON PD.ProductID = ITEM.ProductID
	
				LEFT OUTER JOIN  --- GET Purchase qty
				(
					SELECT ProductID, PurchaseID,ISNULL(SUM(Quantity),0) AS PQty 
					FROM PurchaseDetails 
					GROUP BY ProductID,PurchaseID
				) PDT ON PD.ProductID = PDT.ProductID and PDT.PurchaseID=PD.PurchaseID
	
				LEFT OUTER JOIN --- GET Sales qty
				(
					SELECT ProductID,PurchaseID,ISNULL(SUM(SalesQty),0) SalesQty   
					FROM [dbo].[SalesWiseGRNDetails]
					GROUP BY ProductID,PurchaseID
				) GRN ON GRN.ProductID=PD.ProductID and GRN.PurchaseID = PD.PurchaseID  

				LEFT OUTER JOIN --- GET Purchase Return qty
				(
					SELECT ProductID,PurchaseID,SUM(Quantity) AS TotalPurchaseReturnQty
					FROM PurchaseReturnDetails    
					GROUP BY ProductID,PurchaseID
				) PRET ON PRET.ProductID=PD.ProductID  and PRET.PurchaseID=PD.PurchaseID
	
				LEFT OUTER JOIN --- GET Sales Return qty
				(
					SELECT ProductID,PurchaseID,SUM(Quantity) AS TotalSalesReturnQty
					FROM SalesReturnDetails    
					GROUP BY ProductID,PurchaseID
				) SRET ON SRET.ProductID=PD.ProductID  and SRET.PurchaseID=PD.PurchaseID

		) A 
) B);

    ---------------------- FINAL CALCULATION ----------------------
    SET @NetAsset = ISNULL(@TotalCash,0) + ISNULL(@TotalBank,0)+ ISNULL(@TotalMobileBank,0)  + ISNULL(@TotalCustomerDue,0) + ISNULL(@TotalInventory,0) - ISNULL(@TotalSupplierDue,0);
    SET @ZakatAmount = @NetAsset * 0.025;

	SET @TotalAsset = ISNULL(@TotalCash,0) + ISNULL(@TotalBank,0)+ ISNULL(@TotalMobileBank,0)  + ISNULL(@TotalCustomerDue,0) + ISNULL(@TotalInventory,0);

    ---------------------- RESULT ----------------------
    SELECT
	(SELECT CompanyName FROM Company) AS Company,
            (SELECT 'Address : ' + Address + CHAR(13) + CHAR(10) +
                    'Tel : ' + Phone + CHAR(13) + CHAR(10) +
                    'Email : ' + Email
             FROM Company) AS Comapny_Address,
        GETDATE() AS ReportDate,
        ISNULL(@TotalCash,0) AS TotalCash,
        ISNULL(@TotalBank,0) AS TotalBank,
		ISNULL(@TotalMobileBank,0) AS TotalMobileBank,
        ISNULL(@TotalCustomerDue,0) AS TotalCustomerDue,
        ISNULL(@TotalSupplierDue,0) AS TotalSupplierDue,
        ISNULL(@TotalInventory,0) AS TotalInventory,
        ISNULL(@NetAsset,0) AS NetAsset,
        ISNULL(@ZakatAmount,0) AS ZakatAmount,
		 ISNULL(@TotalAsset,0) AS TotalAsset,
		'NetAsset = (Total Cash + Total Bank+ Total Mobile Bank  + Total Customer Due + Total Inventory) - Total Supplier Due' NetAssetCalculation,
		'ZakatAmount = NetAsset * 0.025' ZakatAmountCalculation

END

