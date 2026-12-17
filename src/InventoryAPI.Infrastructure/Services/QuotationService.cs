using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class QuotationService : BaseService, IQuotationService
    {
        private readonly IStoredProcedureExecutor<QuotationHeader> _quotationRepository;
        private readonly IStoredProcedureExecutor<QuotationDetail> _quotationDetailRepository;

        public QuotationService(IStoredProcedureExecutor<QuotationHeader> quotationRepository, IStoredProcedureExecutor<QuotationDetail> quotationDetailRepository, InventoryDbContext context) : base(context)
        {
            _quotationRepository = quotationRepository;
            _quotationDetailRepository = quotationDetailRepository;
        }

        /// <summary>
        /// Saves a quotation, header and lines, in one transaction: a failing line no longer leaves
        /// a header without lines behind. The quotation number is allocated by the header procedure
        /// (usp_NextDocumentNumber) and read back, so concurrent quotations get distinct numbers.
        /// Totals are checked against the lines first (<see cref="DocumentTotals.ApplyTo(QuotationHeader)"/>).
        /// </summary>
        public Task<QuotationHeader> CreateAsync(QuotationHeader quotation)
        {
            RequireLines(quotation.QuotationDetails, "quotation", d => d.Quantity);
            DocumentTotals.ApplyTo(quotation); // totals come from the lines, never as sent

            return ExecuteInTransactionAsync(async () =>
            {
                var id = await _quotationRepository.ExecuteScalarAsync("sp_AddQuotationHeader", new
                {
                    quotation.CustomerID,
                    quotation.QuotationDate,
                    quotation.TotalAmount,
                    quotation.VatPercent,
                    quotation.GrandTotal,
                    quotation.UserID,
                    quotation.IsSendMail,
                    quotation.Email,
                });

                foreach (var detail in quotation.QuotationDetails)
                {
                    await _quotationDetailRepository.ExecuteNonQueryAsync("sp_AddQuotationDetails", new
                    {
                        QuotationHeaderID = id,
                        detail.ProductID,
                        detail.Quantity,
                        detail.UnitPrice,
                        detail.NetAmount,
                    });
                }

                quotation.QuotationHeaderID = id;
                quotation.QuotationNo = await _context.Set<QuotationHeader>().AsNoTracking()
                    .Where(q => q.QuotationHeaderID == id)
                    .Select(q => q.QuotationNo)
                    .SingleAsync();
                return quotation;
            });
        }
    }
}
