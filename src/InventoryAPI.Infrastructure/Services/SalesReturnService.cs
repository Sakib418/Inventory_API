using InventoryAPI.Application.DTOs.Sales;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class SalesReturnService : BaseService, ISalesReturnService
    {
        private readonly IStoredProcedureExecutor<SalesReturn> _salesReturn;
        private readonly IStoredProcedureExecutor<SalesReturnDetail> _salesReturnDetail;
        private readonly IStoredProcedureExecutor<InvoiceWiseSaleDetailDTO> _invoiceWiseSaleDetail;
        private readonly IStoredProcedureExecutor<CustomerWiseSalesInvoiceDTO> _customerWiseSalesInvoice;

        public SalesReturnService(
            IStoredProcedureExecutor<SalesReturn> salesReturn,
            IStoredProcedureExecutor<SalesReturnDetail> salesReturnDetail,
            IStoredProcedureExecutor<InvoiceWiseSaleDetailDTO> invoiceWiseSaleDetail,
            IStoredProcedureExecutor<CustomerWiseSalesInvoiceDTO> customerWiseSalesInvoice,
            InventoryDbContext context) : base(context)
        {
            _salesReturn = salesReturn;
            _salesReturnDetail = salesReturnDetail;
            _invoiceWiseSaleDetail = invoiceWiseSaleDetail;
            _customerWiseSalesInvoice = customerWiseSalesInvoice;
        }

        /// <summary>
        /// Posts a sales return atomically. Each line is checked by <c>sp_AddSalesReturnDetail</c>
        /// against what that invoice line sold (less earlier returns) and against what the named
        /// batch supplied to the invoice; any rejected line rolls back the whole return.
        /// </summary>
        public Task<int> AddAsync(SalesReturn salesReturn)
        {
            RequireLines(salesReturn.SalesReturnDetails, "sales return", d => d.Quantity);
            salesReturn.TotalReturnAmount = DocumentTotals.ReturnTotal(
                salesReturn.TotalReturnAmount, salesReturn.SalesReturnDetails.Select(d => (d.Quantity, d.UnitPrice)).ToList());
            return ExecuteInTransactionAsync(() => PostSalesReturnAsync(salesReturn));
        }

        private async Task<int> PostSalesReturnAsync(SalesReturn salesReturn)
        {
            var headerId = await _salesReturn.ExecuteScalarAsync("sp_AddSalesReturnHeader", new
            {
                salesReturn.SaleID,
                salesReturn.ReturnDate,
                salesReturn.Reason,
                salesReturn.UserID,
                salesReturn.TotalReturnAmount,
                salesReturn.CustomerID,
            });

            foreach (var detail in salesReturn.SalesReturnDetails)
            {
                detail.SalesReturnID = headerId;
                await _salesReturnDetail.ExecuteScalarAsync("sp_AddSalesReturnDetail", new
                {
                    SalesReturnID = headerId,
                    detail.ProductID,
                    detail.Quantity,
                    detail.UnitPrice,
                    detail.GRNID,
                    detail.SalesDetailID,
                });
            }

            return headerId;
        }

        public async Task<IEnumerable<InvoiceWiseSaleDetailDTO?>> GetInvoiceWiseSaleDetailAsync(int id)
            => await _invoiceWiseSaleDetail.GetAllAsync("sp_GetSalesDetailByInvoiceID", new { SaleID = id });

        public async Task<IEnumerable<CustomerWiseSalesInvoiceDTO?>> GetCustomerWiseSalesInvoiceAsync(int id)
            => await _customerWiseSalesInvoice.GetAllAsync("sp_GetCustomerWiseSalesInvoice", new { CustomerID = id });

        /// <summary>
        /// Reads back a posted return with its lines. <c>sp_GetSalesReturnDetails</c> does not
        /// exist in the database, so this projects the same shape from the tables directly.
        /// </summary>
        public async Task<SalesReturnDTO?> GetByIdAsync(int id)
        {
            return await (from header in _context.SalesReturns
                          join detail in _context.SalesReturnDetails
                              on header.SalesReturnID equals detail.SalesReturnID
                          join product in _context.Products
                              on detail.ProductID equals product.ProductID
                          where header.SalesReturnID == id
                          select new SalesReturnDTO
                          {
                              SRDetailID = detail.SRDetailID,
                              SalesReturnNo = header.SalesReturnNo,
                              ReturnDate = header.ReturnDate,
                              Reason = header.Reason,
                              UserID = header.UserID,
                              ProductDescription = product.ProductDescription,
                              Quantity = detail.Quantity,
                              UnitPrice = detail.UnitPrice,
                              Subtotal = detail.Subtotal,
                              GRNNo = detail.GRNID,
                          }).AsNoTracking().FirstOrDefaultAsync();
        }
    }
}
