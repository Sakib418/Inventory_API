using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Application.DTOs.Sales;
using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface ISalesReturnService
    {
        
        Task<int> AddAsync(SalesReturn salesReturn);

        Task<IEnumerable<InvoiceWiseSaleDetailDTO?>> GetInvoiceWiseSaleDetailAsync(int id);

        Task<IEnumerable<CustomerWiseSalesInvoiceDTO?>> GetCustomerWiseSalesInvoiceAsync(int id);

        Task<SalesReturnDTO?> GetByIdAsync(int id);


    }
}
