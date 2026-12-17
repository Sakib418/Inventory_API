

CREATE OR ALTER PROCEDURE [dbo].[sp_AddCustomer]
    @CustomerName NVARCHAR(255),
    @Phone NVARCHAR(50) = NULL,
    @Email NVARCHAR(120) = NULL,
    @Address NVARCHAR(255) = NULL,
    @OpeningBalance DECIMAL(18,2) = 0,
	@CreditPeriod int = 0,
    @CreditLimit DECIMAL(18,2) = 0,
    @CreatedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Customers
    (
        CustomerName,
        Phone,
        Email,
        Address,
        OpeningBalance,
		CreditPeriod,
        CreatedBy,
        CreateAt,
        CreditLimit
    )
    VALUES
    (
        @CustomerName,
        @Phone,
        @Email,
        @Address,
        @OpeningBalance,
		@CreditPeriod,
        @CreatedBy,
        dbo.fn_BusinessNow(),
        @CreditLimit
    );

    -- Return the new CustomerID
    SELECT SCOPE_IDENTITY() AS CustomerID;
END

