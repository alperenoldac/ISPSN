namespace ISPSN.Domain.Exceptions;

/// <summary>
/// Thrown when an operation would break a business rule of the domain model.
/// </summary>
public class DomainRuleException : Exception
{
    public DomainRuleException(string message)
        : base(message)
    {
    }
}
