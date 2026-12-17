CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateCustomer]
(
    @CustomerID INT,
    @CustomerName NVARCHAR(200),
    @Phone NVARCHAR(50) = NULL,
    @Email NVARCHAR(100) = NULL,
    @Address NVARCHAR(500) = NULL,
    @OpeningBalance DECIMAL(18,2) = 0,
    @OutstandingBalance DECIMAL (18,2) = 0,
    @CreditPeriod INT = NULL,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreateAt DATETIME = NULL,
    @CreditLimit DECIMAL (18,2) = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Customers
    SET 
        CustomerName = @CustomerName,
        Phone = @Phone,
        Email = @Email,
        Address = @Address,
        OpeningBalance = @OpeningBalance,
        OutstandingBalance = @OutstandingBalance,
        CreditPeriod = @CreditPeriod,
        CreatedBy = @CreatedBy,
        CreateAt = @CreateAt,
        CreditLimit = @CreditLimit
    WHERE CustomerID = @CustomerID;
END

