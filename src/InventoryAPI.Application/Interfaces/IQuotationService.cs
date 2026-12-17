using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IQuotationService
    {
        /// <summary>Saves header and lines atomically; returns the quotation with its id and number.</summary>
        Task<QuotationHeader> CreateAsync(QuotationHeader quotation);
    }
}
