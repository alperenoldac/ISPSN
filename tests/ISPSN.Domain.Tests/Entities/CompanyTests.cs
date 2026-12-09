using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Tests.Entities;

public class CompanyTests
{
    private const string ValidName = "Demo Machine Works";
    private const string ValidContactPerson = "Demo Contact";
    private const string ValidPhone = "+90 555 000 00 00";
    private const string ValidEmail = "manager1@demo.local";
    private const string ValidAddress = "Demo Industrial Zone, Street 1";

    private static readonly DateTimeOffset CreatedAt = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private static Company CreateValidCompany()
    {
        return Company.Create(ValidName, ValidContactPerson, ValidPhone, ValidEmail, ValidAddress, CreatedAt);
    }

    // Returns the five text arguments with the given field replaced by the given value.
    private static (string Name, string ContactPerson, string Phone, string Email, string Address) ArgsWith(
        string field,
        string value)
    {
        return (
            field == "name" ? value : ValidName,
            field == "contactPerson" ? value : ValidContactPerson,
            field == "phone" ? value : ValidPhone,
            field == "email" ? value : ValidEmail,
            field == "address" ? value : ValidAddress);
    }

    [Fact]
    public void Create_ValidInput_SetsAllFields()
    {
        var company = CreateValidCompany();

        Assert.NotEqual(Guid.Empty, company.Id);
        Assert.Equal(ValidName, company.Name);
        Assert.Equal(ValidContactPerson, company.ContactPerson);
        Assert.Equal(ValidPhone, company.Phone);
        Assert.Equal(ValidEmail, company.Email);
        Assert.Equal(ValidAddress, company.Address);
        Assert.Equal(CreatedAt, company.CreatedAt);
    }

    [Fact]
    public void Create_ValuesWithSurroundingSpaces_TrimsAllFields()
    {
        var company = Company.Create(
            "  Demo Machine Works  ",
            " Demo Contact ",
            " +90 555 000 00 00 ",
            " manager1@demo.local ",
            "  Demo Industrial Zone, Street 1  ",
            CreatedAt);

        Assert.Equal(ValidName, company.Name);
        Assert.Equal(ValidContactPerson, company.ContactPerson);
        Assert.Equal(ValidPhone, company.Phone);
        Assert.Equal(ValidEmail, company.Email);
        Assert.Equal(ValidAddress, company.Address);
    }

    [Fact]
    public void Create_TwoCompanies_GetDifferentIds()
    {
        var first = CreateValidCompany();
        var second = CreateValidCompany();

        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData("name", "")]
    [InlineData("name", "   ")]
    [InlineData("contactPerson", "")]
    [InlineData("contactPerson", "   ")]
    [InlineData("phone", "")]
    [InlineData("phone", "   ")]
    [InlineData("email", "")]
    [InlineData("email", "   ")]
    [InlineData("address", "")]
    [InlineData("address", "   ")]
    public void Create_EmptyField_ThrowsDomainRuleException(string field, string value)
    {
        var args = ArgsWith(field, value);

        Assert.Throws<DomainRuleException>(() => Company.Create(
            args.Name, args.ContactPerson, args.Phone, args.Email, args.Address, CreatedAt));
    }

    [Theory]
    [InlineData("name", Company.NameMaxLength)]
    [InlineData("contactPerson", Company.ContactPersonMaxLength)]
    [InlineData("phone", Company.PhoneMaxLength)]
    [InlineData("email", Company.EmailMaxLength)]
    [InlineData("address", Company.AddressMaxLength)]
    public void Create_FieldLongerThanMax_ThrowsDomainRuleException(string field, int maxLength)
    {
        var args = ArgsWith(field, new string('a', maxLength + 1));

        Assert.Throws<DomainRuleException>(() => Company.Create(
            args.Name, args.ContactPerson, args.Phone, args.Email, args.Address, CreatedAt));
    }

    [Fact]
    public void Create_NameAtMaxLength_IsAccepted()
    {
        var name = new string('a', Company.NameMaxLength);

        var company = Company.Create(name, ValidContactPerson, ValidPhone, ValidEmail, ValidAddress, CreatedAt);

        Assert.Equal(name, company.Name);
    }

    [Fact]
    public void Create_NameAtMaxLengthWithSurroundingSpaces_IsAcceptedAfterTrim()
    {
        var name = new string('a', Company.NameMaxLength);

        var company = Company.Create($"  {name}  ", ValidContactPerson, ValidPhone, ValidEmail, ValidAddress, CreatedAt);

        Assert.Equal(name, company.Name);
    }

    [Fact]
    public void UpdateDetails_ValidInput_ChangesFieldsAndTrims()
    {
        var company = CreateValidCompany();
        var originalId = company.Id;

        company.UpdateDetails(
            " New Name ",
            " New Contact ",
            " +90 555 111 11 11 ",
            " manager2@demo.local ",
            " New Address ");

        Assert.Equal("New Name", company.Name);
        Assert.Equal("New Contact", company.ContactPerson);
        Assert.Equal("+90 555 111 11 11", company.Phone);
        Assert.Equal("manager2@demo.local", company.Email);
        Assert.Equal("New Address", company.Address);
        Assert.Equal(originalId, company.Id);
        Assert.Equal(CreatedAt, company.CreatedAt);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("contactPerson")]
    [InlineData("phone")]
    [InlineData("email")]
    [InlineData("address")]
    public void UpdateDetails_EmptyField_ThrowsDomainRuleException(string field)
    {
        var company = CreateValidCompany();
        var args = ArgsWith(field, " ");

        Assert.Throws<DomainRuleException>(() => company.UpdateDetails(
            args.Name, args.ContactPerson, args.Phone, args.Email, args.Address));
    }

    [Fact]
    public void UpdateDetails_NameLongerThanMax_ThrowsDomainRuleException()
    {
        var company = CreateValidCompany();
        var tooLongName = new string('a', Company.NameMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => company.UpdateDetails(
            tooLongName, ValidContactPerson, ValidPhone, ValidEmail, ValidAddress));
    }

    [Fact]
    public void UpdateDetails_InvalidField_LeavesCompanyUnchanged()
    {
        var company = CreateValidCompany();

        Assert.Throws<DomainRuleException>(() => company.UpdateDetails(
            "New Name", "New Contact", "+90 555 111 11 11", "manager2@demo.local", " "));

        Assert.Equal(ValidName, company.Name);
        Assert.Equal(ValidContactPerson, company.ContactPerson);
        Assert.Equal(ValidPhone, company.Phone);
        Assert.Equal(ValidEmail, company.Email);
        Assert.Equal(ValidAddress, company.Address);
    }
}
