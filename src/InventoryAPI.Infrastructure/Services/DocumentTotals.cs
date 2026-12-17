using InventoryAPI.Application.Exceptions;
using InventoryAPI.Domain.Entities;

namespace InventoryAPI.Infrastructure.Services
{
    /// <summary>
    /// The money rules for posted documents. The server derives every total from the lines and
    /// either stores its own figure or rejects the request; it never stores a header total the
    /// lines do not support.
    /// </summary>
    /// <remarks>
    /// Client totals are compared rather than silently overwritten, so what the customer was shown
    /// at the counter and what is booked cannot differ by more than rounding. Clients compute in
    /// floating point and round per line, hence the tolerance of a cent per line.
    /// </remarks>
    public static class DocumentTotals
    {
        /// <summary>
        /// Checks a sale against its lines and replaces the header with the server's figures.
        /// <list type="bullet">
        /// <item>Subtotal = Σ Quantity × UnitPrice (before any discount), as the POS sends it.</item>
        /// <item>ItemDiscount is a percentage of each line; Discount is the invoice-level discount
        /// plus those line discounts, so it can be no less than the line discounts and no more
        /// than the subtotal.</item>
        /// <item>VAT is computed from <see cref="Sale.VatPercent"/> when sent; otherwise the amount
        /// must lie between zero and the taxable amount.</item>
        /// <item>PaidAmount is cash received: anything above the grand total was change given
        /// back, so it is capped at the grand total.</item>
        /// </list>
        /// </summary>
        public static void ApplyTo(Sale sale)
        {
            foreach (var line in sale.SaleDetails)
            {
                if (line.UnitPrice < 0)
                    throw new BusinessRuleException("A sale line's unit price cannot be negative.");
                if (line.ItemDiscount is < 0 or > 100)
                    throw new BusinessRuleException("A line discount is a percentage and must be between 0 and 100.");
            }

            var tolerance = Tolerance(sale.SaleDetails.Count);
            var subtotal = sale.SaleDetails.Sum(l => Money(l.Quantity * l.UnitPrice));
            var lineDiscounts = sale.SaleDetails.Sum(l => Money(l.Quantity * l.UnitPrice * l.ItemDiscount / 100));

            RequireMatch("Subtotal", sale.Subtotal, subtotal, tolerance);

            var discount = Money(sale.Discount);
            if (discount < lineDiscounts - tolerance)
                throw new BusinessRuleException(
                    $"Discount {discount:0.00} is less than the line discounts it must include ({lineDiscounts:0.00}).");
            discount = Math.Max(discount, lineDiscounts);
            if (discount > subtotal)
                throw new BusinessRuleException($"Discount {discount:0.00} is more than the subtotal {subtotal:0.00}.");

            var taxable = subtotal - discount;
            var vat = Vat(sale.VAT, sale.VatPercent, taxable, tolerance);
            var grandTotal = taxable + vat;

            if (sale.PaidAmount < 0)
                throw new BusinessRuleException("Amount received cannot be negative.");

            sale.Subtotal = subtotal;
            sale.Discount = discount;
            sale.VAT = vat;
            sale.PaidAmount = Math.Min(Money(sale.PaidAmount), grandTotal);
        }

        /// <summary>
        /// Checks a purchase against its lines: Subtotal = Σ Quantity × UnitPrice, a discount
        /// between zero and the subtotal, non-negative VAT (the supplier's invoice amount), and a
        /// paid amount no larger than the grand total.
        /// </summary>
        public static void ApplyTo(Purchase purchase)
        {
            var tolerance = Tolerance(purchase.PurchaseDetails.Count);
            var subtotal = purchase.PurchaseDetails.Sum(l => Money(l.Quantity * l.UnitPrice));
            RequireMatch("Subtotal", purchase.Subtotal, subtotal, tolerance);

            var discount = Money(purchase.Discount);
            if (discount < 0 || discount > subtotal)
                throw new BusinessRuleException($"Discount must be between 0 and the subtotal {subtotal:0.00}.");

            var vat = Money(purchase.VAT);
            if (vat < 0)
                throw new BusinessRuleException("VAT cannot be negative.");

            var grandTotal = subtotal - discount + vat;
            var paid = Money(purchase.PaidAmount);
            if (paid > grandTotal + tolerance)
                throw new BusinessRuleException($"Paid amount {paid:0.00} is more than the purchase total {grandTotal:0.00}.");

            purchase.Subtotal = subtotal;
            purchase.Discount = discount;
            purchase.VAT = vat;
            purchase.PaidAmount = Math.Min(paid, grandTotal);
        }

        /// <summary>
        /// A return's total is the sum of its lines; a client total that disagrees is rejected.
        /// (Whether each line's unit price is allowed is checked against the original document by
        /// the detail procedures.)
        /// </summary>
        public static decimal ReturnTotal(decimal? clientTotal, IReadOnlyCollection<(decimal Quantity, decimal UnitPrice)> lines)
        {
            if (lines.Any(l => l.UnitPrice < 0))
                throw new BusinessRuleException("A return line's unit price cannot be negative.");

            var total = lines.Sum(l => Money(l.Quantity * l.UnitPrice));
            if (clientTotal is { } sent)
                RequireMatch("Total return amount", sent, total, Tolerance(lines.Count));
            return total;
        }

        /// <summary>
        /// Checks a quotation against its lines and stores the server's figures, so the PDF the
        /// customer receives can't show totals its lines don't add up to.
        /// <list type="bullet">
        /// <item>Each line's NetAmount = Quantity × UnitPrice (unit price not negative).</item>
        /// <item>TotalAmount = Σ NetAmount.</item>
        /// <item>GrandTotal = TotalAmount + TotalAmount × VatPercent / 100, VatPercent 0–100.</item>
        /// </list>
        /// A client figure further off than rounding (a cent per line) is rejected.
        /// </summary>
        public static void ApplyTo(QuotationHeader quotation)
        {
            if (quotation.VatPercent is < 0 or > 100)
                throw new BusinessRuleException("VAT is a percentage and must be between 0 and 100.");

            foreach (var line in quotation.QuotationDetails)
            {
                if (line.UnitPrice < 0)
                    throw new BusinessRuleException("A quotation line's unit price cannot be negative.");
                var net = Money(line.Quantity * line.UnitPrice);
                if (Math.Abs(line.NetAmount - net) > 0.01m)
                    throw new BusinessRuleException(
                        $"A line's net amount {line.NetAmount:0.00} is not its quantity × unit price ({net:0.00}).");
                line.NetAmount = net;
            }

            var tolerance = Tolerance(quotation.QuotationDetails.Count);
            var total = quotation.QuotationDetails.Sum(l => l.NetAmount);
            RequireMatch("Total", quotation.TotalAmount, total, tolerance);

            var grandTotal = total + Money(total * quotation.VatPercent / 100);
            RequireMatch("Grand total", quotation.GrandTotal, grandTotal, tolerance);

            quotation.TotalAmount = total;
            quotation.GrandTotal = grandTotal;
        }

        private static decimal Vat(decimal clientVat, decimal? percent, decimal taxable, decimal tolerance)
        {
            if (percent is { } rate)
            {
                if (rate is < 0 or > 100)
                    throw new BusinessRuleException("VAT percentage must be between 0 and 100.");
                var vat = Money(taxable * rate / 100);
                if (clientVat != 0)
                    RequireMatch("VAT", clientVat, vat, tolerance);
                return vat;
            }

            var amount = Money(clientVat);
            if (amount < 0 || amount > taxable)
                throw new BusinessRuleException($"VAT {amount:0.00} must be between 0 and the taxable amount {taxable:0.00}.");
            return amount;
        }

        private static void RequireMatch(string field, decimal sent, decimal computed, decimal tolerance)
        {
            if (Math.Abs(sent - computed) > tolerance)
                throw new BusinessRuleException(
                    $"{field} {sent:0.00} does not match the lines, which add up to {computed:0.00}.");
        }

        /// <summary>A cent per line plus one: clients round per line, in floating point.</summary>
        private static decimal Tolerance(int lines) => 0.01m * (lines + 1);

        /// <summary>Rounds like the decimal(18,2) columns do.</summary>
        private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
