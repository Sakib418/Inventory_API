namespace InventoryAPI.Application.Exceptions
{
    /// <summary>
    /// A request that is well-formed but breaks a business rule (insufficient stock, a return
    /// larger than what was sold, ...). The API turns it into a 400 with <see cref="Exception.Message"/>
    /// as the error text, so the message must be safe to show to the user.
    /// </summary>
    /// <remarks>
    /// Stored procedures signal the same thing with <c>THROW 50000+</c>; <c>SqlHelper</c> converts
    /// those into this exception so callers handle one type.
    /// </remarks>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message) { }

        public BusinessRuleException(string message, Exception innerException) : base(message, innerException) { }
    }
}
