using ISPSN.Domain.Entities;
using ISPSN.Domain.Enums;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Tests.Entities;

public class ListingTests
{
    private const string ValidPartNumber = "6204-2RS";
    private const string ValidManufacturer = "Demo Bearings Co";

    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly DateTimeOffset CreatedAt = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LaterAt = CreatedAt.AddHours(2);

    private static Category CreateSubcategory()
    {
        return Category.CreateRoot("Bearings").AddSubcategory("Ball Bearings");
    }

    private static ListingPhoto CreatePhoto()
    {
        return ListingPhoto.Create(ListingPhoto.JpegContentType, [1, 2, 3], [4, 5], CreatedAt);
    }

    private static Listing CreateValidListing(int quantity = 5)
    {
        return Listing.Create(
            CompanyId,
            CreateSubcategory(),
            ValidPartNumber,
            ValidManufacturer,
            PartCondition.UsedGood,
            quantity,
            RequestType.Loan,
            "Spare bearing, unused for a year.",
            CreatePhoto(),
            CreatedAt);
    }

    // Calls Listing.Create with valid defaults; only the given arguments are changed.
    private static Listing CreateWith(
        Guid? companyId = null,
        Category? category = null,
        string partNumber = ValidPartNumber,
        string manufacturer = ValidManufacturer,
        PartCondition condition = PartCondition.New,
        int quantity = 1,
        RequestType allowedRequestType = RequestType.Replacement,
        string? description = null,
        bool nullCategory = false,
        bool nullPhoto = false)
    {
        return Listing.Create(
            companyId ?? CompanyId,
            nullCategory ? null! : category ?? CreateSubcategory(),
            partNumber,
            manufacturer,
            condition,
            quantity,
            allowedRequestType,
            description,
            nullPhoto ? null! : CreatePhoto(),
            CreatedAt);
    }

    // ---------- Create ----------

    [Fact]
    public void Create_ValidArguments_SetsFields()
    {
        var category = CreateSubcategory();
        var photo = CreatePhoto();

        var listing = Listing.Create(
            CompanyId,
            category,
            "  6204-2RS  ",
            "  Demo Bearings Co  ",
            PartCondition.UsedGood,
            5,
            RequestType.Loan,
            "  Spare bearing.  ",
            photo,
            CreatedAt);

        Assert.NotEqual(Guid.Empty, listing.Id);
        Assert.Equal(CompanyId, listing.CompanyId);
        Assert.Equal(category.Id, listing.CategoryId);
        Assert.Equal("6204-2RS", listing.PartNumber);
        Assert.Equal("Demo Bearings Co", listing.Manufacturer);
        Assert.Equal(PartCondition.UsedGood, listing.Condition);
        Assert.Equal(5, listing.Quantity);
        Assert.Equal(0, listing.ReservedQuantity);
        Assert.Equal(listing.Quantity, listing.AvailableQuantity);
        Assert.Equal(RequestType.Loan, listing.AllowedRequestType);
        Assert.Equal("Spare bearing.", listing.Description);
        Assert.False(listing.IsRemoved);
        Assert.Equal(CreatedAt, listing.CreatedAt);
        Assert.Equal(CreatedAt, listing.UpdatedAt);
        Assert.Same(photo, listing.Photo);
        Assert.Equal(listing.Id, photo.ListingId);
    }

    [Fact]
    public void Create_RootCategory_ThrowsDomainRuleException()
    {
        var root = Category.CreateRoot("Bearings");

        Assert.Throws<DomainRuleException>(() => CreateWith(category: root));
    }

    [Fact]
    public void Create_NullCategory_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(nullCategory: true));
    }

    [Fact]
    public void Create_EmptyCompanyId_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(companyId: Guid.Empty));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_QuantityBelowOne_ThrowsDomainRuleException(int quantity)
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(quantity: quantity));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyPartNumber_ThrowsDomainRuleException(string partNumber)
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(partNumber: partNumber));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyManufacturer_ThrowsDomainRuleException(string manufacturer)
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(manufacturer: manufacturer));
    }

    [Fact]
    public void Create_PartNumberLongerThanMax_ThrowsDomainRuleException()
    {
        var partNumber = new string('a', Listing.PartNumberMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => CreateWith(partNumber: partNumber));
    }

    [Fact]
    public void Create_ManufacturerLongerThanMax_ThrowsDomainRuleException()
    {
        var manufacturer = new string('a', Listing.ManufacturerMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => CreateWith(manufacturer: manufacturer));
    }

    [Fact]
    public void Create_DescriptionAtMaxLength_IsAccepted()
    {
        var description = new string('a', Listing.DescriptionMaxLength);

        var listing = CreateWith(description: description);

        Assert.Equal(description, listing.Description);
    }

    [Fact]
    public void Create_DescriptionLongerThanMax_ThrowsDomainRuleException()
    {
        var description = new string('a', Listing.DescriptionMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => CreateWith(description: description));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhitespaceDescription_SetsDescriptionToNull(string description)
    {
        var listing = CreateWith(description: description);

        Assert.Null(listing.Description);
    }

    [Fact]
    public void Create_NullPhoto_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(nullPhoto: true));
    }

    [Fact]
    public void Create_UndefinedCondition_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(condition: (PartCondition)99));
    }

    [Fact]
    public void Create_UndefinedRequestType_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(() => CreateWith(allowedRequestType: (RequestType)99));
    }

    // ---------- Reserve / Release ----------

    [Fact]
    public void Reserve_ValidQuantity_ReducesAvailableQuantity()
    {
        var listing = CreateValidListing(quantity: 5);

        listing.Reserve(2);

        Assert.Equal(2, listing.ReservedQuantity);
        Assert.Equal(3, listing.AvailableQuantity);
        Assert.Equal(5, listing.Quantity);
    }

    [Fact]
    public void Reserve_AllAvailable_LeavesZeroAvailable()
    {
        var listing = CreateValidListing(quantity: 5);

        listing.Reserve(5);

        Assert.Equal(0, listing.AvailableQuantity);
    }

    [Fact]
    public void Reserve_MoreThanAvailable_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing(quantity: 5);
        listing.Reserve(4);

        Assert.Throws<DomainRuleException>(() => listing.Reserve(2));
        Assert.Equal(4, listing.ReservedQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Reserve_ZeroOrNegative_ThrowsDomainRuleException(int quantity)
    {
        var listing = CreateValidListing();

        Assert.Throws<DomainRuleException>(() => listing.Reserve(quantity));
    }

    [Fact]
    public void Release_ValidQuantity_RestoresAvailableQuantity()
    {
        var listing = CreateValidListing(quantity: 5);
        listing.Reserve(3);

        listing.Release(2);

        Assert.Equal(1, listing.ReservedQuantity);
        Assert.Equal(4, listing.AvailableQuantity);
    }

    [Fact]
    public void Release_MoreThanReserved_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing(quantity: 5);
        listing.Reserve(2);

        Assert.Throws<DomainRuleException>(() => listing.Release(3));
        Assert.Equal(2, listing.ReservedQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Release_ZeroOrNegative_ThrowsDomainRuleException(int quantity)
    {
        var listing = CreateValidListing();
        listing.Reserve(1);

        Assert.Throws<DomainRuleException>(() => listing.Release(quantity));
    }

    // ---------- Update ----------

    [Fact]
    public void Update_ValidArguments_ChangesFieldsAndUpdatedAt()
    {
        var listing = CreateValidListing();
        var newCategory = CreateSubcategory();

        listing.Update(
            newCategory,
            "  NEW-123  ",
            "  Other Maker  ",
            PartCondition.UsedFair,
            8,
            RequestType.Replacement,
            "   ",
            LaterAt);

        Assert.Equal(newCategory.Id, listing.CategoryId);
        Assert.Equal("NEW-123", listing.PartNumber);
        Assert.Equal("Other Maker", listing.Manufacturer);
        Assert.Equal(PartCondition.UsedFair, listing.Condition);
        Assert.Equal(8, listing.Quantity);
        Assert.Equal(RequestType.Replacement, listing.AllowedRequestType);
        Assert.Null(listing.Description);
        Assert.Equal(CreatedAt, listing.CreatedAt);
        Assert.Equal(LaterAt, listing.UpdatedAt);
    }

    [Fact]
    public void Update_QuantityEqualToReserved_IsAccepted()
    {
        var listing = CreateValidListing(quantity: 5);
        listing.Reserve(3);

        listing.Update(
            CreateSubcategory(), ValidPartNumber, ValidManufacturer, PartCondition.New, 3, RequestType.Loan, null, LaterAt);

        Assert.Equal(3, listing.Quantity);
        Assert.Equal(0, listing.AvailableQuantity);
    }

    [Fact]
    public void Update_QuantityBelowReserved_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing(quantity: 5);
        listing.Reserve(3);

        Assert.Throws<DomainRuleException>(() => listing.Update(
            CreateSubcategory(), ValidPartNumber, ValidManufacturer, PartCondition.New, 2, RequestType.Loan, null, LaterAt));
        Assert.Equal(5, listing.Quantity);
        Assert.Equal(CreatedAt, listing.UpdatedAt);
    }

    [Fact]
    public void Update_RootCategory_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();
        var originalCategoryId = listing.CategoryId;

        Assert.Throws<DomainRuleException>(() => listing.Update(
            Category.CreateRoot("Seals"), ValidPartNumber, ValidManufacturer, PartCondition.New, 1, RequestType.Loan, null, LaterAt));
        Assert.Equal(originalCategoryId, listing.CategoryId);
    }

    [Fact]
    public void Update_RemovedListing_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();
        listing.Remove(hasOpenRequests: false, CreatedAt);

        Assert.Throws<DomainRuleException>(() => listing.Update(
            CreateSubcategory(), ValidPartNumber, ValidManufacturer, PartCondition.New, 1, RequestType.Loan, null, LaterAt));
    }

    // ---------- Remove ----------

    [Fact]
    public void Remove_HasOpenRequests_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();

        Assert.Throws<DomainRuleException>(() => listing.Remove(hasOpenRequests: true, LaterAt));
        Assert.False(listing.IsRemoved);
        Assert.NotNull(listing.Photo);
    }

    [Fact]
    public void Remove_NoOpenRequests_SetsIsRemovedAndClearsPhoto()
    {
        var listing = CreateValidListing();

        listing.Remove(hasOpenRequests: false, LaterAt);

        Assert.True(listing.IsRemoved);
        Assert.Null(listing.Photo);
        Assert.Equal(LaterAt, listing.UpdatedAt);
    }

    [Fact]
    public void Remove_AlreadyRemoved_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();
        listing.Remove(hasOpenRequests: false, LaterAt);

        Assert.Throws<DomainRuleException>(() => listing.Remove(hasOpenRequests: false, LaterAt));
    }

    [Fact]
    public void Reserve_AfterRemove_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();
        listing.Remove(hasOpenRequests: false, LaterAt);

        Assert.Throws<DomainRuleException>(() => listing.Reserve(1));
    }

    // ---------- ReplacePhoto ----------

    [Fact]
    public void ReplacePhoto_ValidPhoto_ReplacesAndAttachesNewPhoto()
    {
        var listing = CreateValidListing();
        var newPhoto = ListingPhoto.Create(ListingPhoto.PngContentType, [9, 9], [8], LaterAt);

        listing.ReplacePhoto(newPhoto, LaterAt);

        Assert.Same(newPhoto, listing.Photo);
        Assert.Equal(listing.Id, newPhoto.ListingId);
        Assert.Equal(LaterAt, listing.UpdatedAt);
    }

    [Fact]
    public void ReplacePhoto_NullPhoto_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();

        Assert.Throws<DomainRuleException>(() => listing.ReplacePhoto(null!, LaterAt));
    }

    [Fact]
    public void ReplacePhoto_RemovedListing_ThrowsDomainRuleException()
    {
        var listing = CreateValidListing();
        listing.Remove(hasOpenRequests: false, CreatedAt);

        Assert.Throws<DomainRuleException>(() => listing.ReplacePhoto(CreatePhoto(), LaterAt));
    }
}
