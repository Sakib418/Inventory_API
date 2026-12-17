
-- EXEC [dbo].[sp_Dashboard]
CREATE OR ALTER PROCEDURE [dbo].[sp_Dashboard]

AS
BEGIN
    SET NOCOUNT ON;
			

	DECLARE 
	@TodaySales DECIMAL(18,2),
	@MonthlySales DECIMAL(18,2),
	@TodayPurchases DECIMAL(18,2),
	@MonthlyPurchases DECIMAL(18,2),
	@TotalCustomerDue DECIMAL(18,2),
	@TotalSupplierDue DECIMAL(18,2),
	@TodayPurchasesReturn  DECIMAL(18,2),
	@TodaySalesReturn  DECIMAL(18,2)

	-- "Monthly" = this calendar month of this year. It used to compare MONTH() only, so every
	-- earlier year's same month was added in.
	-- The shop's date, read once (see fn_BusinessNow) rather than per row in each WHERE.
	DECLARE @Today DATE = CAST(dbo.fn_BusinessNow() AS DATE);
	DECLARE @MonthStart DATE = DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1)


	SET @TodaySales				=		(SELECT ISNULL(SUM(GrandTotal),0) TodaySales FROM Sales where CAST(SaleDate AS DATE) =@Today)

	SET @MonthlySales			=		(SELECT ISNULL(SUM(GrandTotal),0) MonthlySales FROM Sales where SaleDate >= @MonthStart AND SaleDate < DATEADD(MONTH, 1, @MonthStart))

	SET @TodayPurchases			=		(SELECT ISNULL(SUM(GrandTotal),0) TodayPurchases FROM Purchases where CAST(PurchaseDate AS DATE) =@Today)

	SET @MonthlyPurchases		=		(SELECT ISNULL(SUM(GrandTotal),0) MonthlyPurchases FROM Purchases where PurchaseDate >= @MonthStart AND PurchaseDate < DATEADD(MONTH, 1, @MonthStart))

	SET @TodayPurchasesReturn	=		(
											SELECT ISNULL(SUM(prd.Subtotal),0) AS TotalPurchaseReturnAmount
											FROM PurchaseReturns pr INNER JOIN PurchaseReturnDetails prd ON pr.PurchaseReturnID = prd.PurchaseReturnID
											where CAST(ReturnDate AS DATE) =@Today 
										)

	SET @TodaySalesReturn		=		(
											SELECT ISNULL(SUM(srd.Subtotal),0) AS TotalSalesReturnAmount
											FROM SalesReturns sr INNER JOIN SalesReturnDetails srd ON sr.SalesReturnID = srd.SalesReturnID
											where CAST(ReturnDate AS DATE) =@Today 
										)

	----------- TOTAL CUSTOMER DUE
	SET @TotalCustomerDue	=
								(
								SELECT 
									SUM(CASE WHEN ISNULL(x.OutstandingBalance, 0) > 0 THEN x.OutstandingBalance ELSE 0 END) AS TotalCustomerDue
								FROM Customers c
								CROSS APPLY (
									SELECT 
										ISNULL(c.OpeningBalance, 0) +
										ISNULL(SUM(CASE WHEN t.DrCrType = 'Dr' THEN t.Amount ELSE -t.Amount END), 0) AS OutstandingBalance
									FROM AccountTransactions t
									WHERE t.RefType = 'Customer' AND t.RefID = c.CustomerID
								) AS x

								)
----------- TOTAL Suppliers DUE (Payment Pending)
		
	SET @TotalSupplierDue	=
								(
								SELECT 
									SUM(CASE WHEN ISNULL(x.OutstandingBalance, 0) > 0 THEN x.OutstandingBalance ELSE 0 END) AS TotalSupplierDue
								FROM Suppliers s
								CROSS APPLY (
									SELECT 
										-- What we owe: a supplier's balance is a credit (purchases post Cr Supplier,
										-- payments Dr Supplier). It used to compute Dr - Cr, which is negative for
										-- every unpaid supplier, so the "> 0" filter above always showed 0.
										ISNULL(s.OpeningBalance, 0) +
										ISNULL(SUM(CASE WHEN t.DrCrType = 'Cr' THEN t.Amount ELSE -t.Amount END), 0) AS OutstandingBalance
									FROM AccountTransactions t
									WHERE t.RefType = 'Supplier' AND t.RefID = s.SupplierID
								) AS x
								)


	--SELECT 
	--ISNULL(20222.00, 0) AS TodaySales
	--, ISNULL(1009209.00, 0) AS MonthlySales
	--,ISNULL(380283.00, 0) AS TodayPurchases
	--,ISNULL(859838.00, 0) AS MonthlyPurchases
	--,ISNULL(131356.00, 0) AS TotalSupplierDue
	--,ISNULL(156678.00, 0) AS TotalCustomerDue
	--,ISNULL(24562.00, 0) AS TodayPurchasesReturn
	--,ISNULL(1564.00, 0) AS TodaySalesReturn

	SELECT 
	@TodaySales AS TodaySales, 
	@MonthlySales AS MonthlySales, 
	@TodayPurchases AS TodayPurchases,
	@MonthlyPurchases AS MonthlyPurchases,
	ISNULL(@TotalSupplierDue, 0) AS TotalSupplierDue,
	ISNULL(@TotalCustomerDue, 0) AS TotalCustomerDue,
	@TodayPurchasesReturn AS TodayPurchasesReturn, 
	@TodaySalesReturn AS TodaySalesReturn



	END;

