using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Entities;

/// <summary>
/// A factory that is a member of the network. Its identity stays hidden
/// from other companies until a request is accepted.
/// </summary>
public class Company
{
    public const int NameMaxLength = 200;
    public const int ContactPersonMaxLength = 100;
    public const int PhoneMaxLength = 30;
    public const int EmailMaxLength = 256;
    public const int AddressMaxLength = 300;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string ContactPerson { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    // Used by EF Core to materialize entities from the database (configured in a later PR).
    private Company()
    {
    }

    public static Company Create(
        string name,
        string contactPerson,
        string phone,
        string email,
        string address,
        DateTimeOffset createdAt)
    {
        var company = new Company
        {
            Id = Guid.NewGuid(),
            CreatedAt = createdAt,
        };

        company.UpdateDetails(name, contactPerson, phone, email, address);
        return company;
    }

    public void UpdateDetails(string name, string contactPerson, string phone, string email, string address)
    {
        // Validate everything first so a failed update leaves the entity unchanged.
        var validName = RequireText(name, nameof(Name), NameMaxLength);
        var validContactPerson = RequireText(contactPerson, nameof(ContactPerson), ContactPersonMaxLength);
        var validPhone = RequireText(phone, nameof(Phone), PhoneMaxLength);
        var validEmail = RequireText(email, nameof(Email), EmailMaxLength);
        var validAddress = RequireText(address, nameof(Address), AddressMaxLength);

        Name = validName;
        ContactPerson = validContactPerson;
        Phone = validPhone;
        Email = validEmail;
        Address = validAddress;
    }

    private static string RequireText(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainRuleException($"Company {fieldName} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainRuleException($"Company {fieldName} must be at most {maxLength} characters.");
        }

        return trimmed;
    }
}
