using ISPSN.Application.Abstractions;
using ISPSN.Application.Categories;
using ISPSN.Application.Images;
using ISPSN.Application.Listings;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Enums;
using ISPSN.Domain.Exceptions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace ISPSN.Application.Tests.Listings;

public class ListingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid CompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly IListingRepository _listings = Substitute.For<IListingRepository>();
    private readonly IImageProcessor _imageProcessor = Substitute.For<IImageProcessor>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly Category _subcategory = Category.CreateRoot("Pumps").AddSubcategory("Seals");
    private readonly ListingService _service;

    public ListingServiceTests()
    {
        _currentUser.CompanyId.Returns(CompanyId);
        _clock.UtcNow.Returns(Now);
        _categories.GetByIdAsync(_subcategory.Id, Arg.Any<CancellationToken>()).Returns(_subcategory);
        _imageProcessor.ProcessAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new ProcessedImage("image/jpeg", [1, 2, 3], [4, 5, 6]));
        _service = new ListingService(_currentUser, _categories, _listings, _imageProcessor, _unitOfWork, _clock);
    }

    [Fact]
    public async Task Create_adds_a_listing_for_the_current_users_company_with_the_processed_photo_and_saves()
    {
        Listing? added = null;
        _listings.Add(Arg.Do<Listing>(l => added = l));

        var id = await _service.CreateAsync(ValidInput(_subcategory.Id), new MemoryStream([9]));

        Assert.NotNull(added);
        Assert.Equal(added.Id, id);
        Assert.Equal(CompanyId, added.CompanyId);
        Assert.Equal(_subcategory.Id, added.CategoryId);
        Assert.NotNull(added.Photo);
        Assert.Equal([1, 2, 3], added.Photo.ImageData);
        Assert.Equal([4, 5, 6], added.Photo.ThumbnailData);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_with_unknown_category_throws_DomainRuleException_and_does_not_process_the_photo_or_save()
    {
        _categories.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Category?)null);

        await Assert.ThrowsAsync<DomainRuleException>(
            () => _service.CreateAsync(ValidInput(Guid.NewGuid()), new MemoryStream([9])));

        await _imageProcessor.DidNotReceive().ProcessAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        _listings.DidNotReceive().Add(Arg.Any<Listing>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_with_rejected_photo_throws_ImageRejectedException_and_saves_nothing()
    {
        _imageProcessor.ProcessAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ImageRejectedException("The file is not a valid JPEG or PNG image."));

        await Assert.ThrowsAsync<ImageRejectedException>(
            () => _service.CreateAsync(ValidInput(_subcategory.Id), new MemoryStream([9])));

        _listings.DidNotReceive().Add(Arg.Any<Listing>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_without_company_throws_InvalidOperationException()
    {
        _currentUser.CompanyId.Returns((Guid?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateAsync(ValidInput(_subcategory.Id), new MemoryStream([9])));

        _listings.DidNotReceive().Add(Arg.Any<Listing>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetMyListings_queries_the_current_users_company()
    {
        IReadOnlyList<MyListingItem> expected = [];
        _listings.GetCompanyListingsAsync(CompanyId, Arg.Any<CancellationToken>()).Returns(expected);

        var result = await _service.GetMyListingsAsync();

        Assert.Same(expected, result);
        await _listings.Received(1).GetCompanyListingsAsync(CompanyId, Arg.Any<CancellationToken>());
    }

    private static CreateListingInput ValidInput(Guid categoryId)
    {
        return new CreateListingInput(
            categoryId, "SKF-6205", "SKF", PartCondition.New, 2, RequestType.Loan, "Demo description");
    }
}
