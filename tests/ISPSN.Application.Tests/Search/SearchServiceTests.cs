using ISPSN.Application.Abstractions;
using ISPSN.Application.Categories;
using ISPSN.Application.Listings;
using ISPSN.Application.Search;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Enums;
using NSubstitute;

namespace ISPSN.Application.Tests.Search;

public class SearchServiceTests
{
    private static readonly Guid CompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly IListingRepository _listings = Substitute.For<IListingRepository>();
    private readonly Category _root = Category.CreateRoot("Pumps");
    private readonly Category _seals;
    private readonly Category _impellers;
    private readonly SearchService _service;
    private ListingSearchQuery? _captured;

    public SearchServiceTests()
    {
        _seals = _root.AddSubcategory("Seals");
        _impellers = _root.AddSubcategory("Impellers");
        _currentUser.CompanyId.Returns(CompanyId);
        _categories.GetByIdAsync(_root.Id, Arg.Any<CancellationToken>()).Returns(_root);
        _categories.GetByIdAsync(_seals.Id, Arg.Any<CancellationToken>()).Returns(_seals);
        _categories.GetChildrenAsync(_root.Id, Arg.Any<CancellationToken>()).Returns([_seals, _impellers]);
        _listings.SearchAsync(Arg.Do<ListingSearchQuery>(q => _captured = q), Arg.Any<CancellationToken>())
            .Returns([]);
        _service = new SearchService(_currentUser, _categories, _listings);
    }

    [Fact]
    public async Task Search_excludes_the_current_users_company()
    {
        await _service.SearchAsync(EmptyCriteria());

        Assert.NotNull(_captured);
        Assert.Equal(CompanyId, _captured.ExcludeCompanyId);
    }

    [Fact]
    public async Task Search_by_root_category_includes_the_root_and_all_its_subcategories()
    {
        await _service.SearchAsync(EmptyCriteria() with { CategoryId = _root.Id });

        Assert.NotNull(_captured);
        Assert.NotNull(_captured.CategoryIds);
        Assert.Equal(
            new[] { _root.Id, _seals.Id, _impellers.Id }.Order(),
            _captured.CategoryIds.Order());
    }

    [Fact]
    public async Task Search_by_subcategory_uses_only_that_subcategory()
    {
        await _service.SearchAsync(EmptyCriteria() with { CategoryId = _seals.Id });

        Assert.NotNull(_captured);
        Assert.NotNull(_captured.CategoryIds);
        Assert.Equal([_seals.Id], _captured.CategoryIds);
        await _categories.DidNotReceive().GetChildrenAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_with_unknown_category_returns_no_results_without_querying_listings()
    {
        _categories.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Category?)null);

        var result = await _service.SearchAsync(EmptyCriteria() with { CategoryId = Guid.NewGuid() });

        Assert.Empty(result);
        await _listings.DidNotReceive().SearchAsync(Arg.Any<ListingSearchQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_trims_text_and_treats_blank_values_as_no_filter()
    {
        await _service.SearchAsync(new ListingSearchCriteria("  SKF-6205  ", "   ", null, PartCondition.UsedGood, ""));

        Assert.NotNull(_captured);
        Assert.Equal("SKF-6205", _captured.PartNumber);
        Assert.Null(_captured.Manufacturer);
        Assert.Null(_captured.Text);
        Assert.Null(_captured.CategoryIds);
        Assert.Equal(PartCondition.UsedGood, _captured.Condition);
    }

    [Fact]
    public async Task Search_passes_the_max_results_limit()
    {
        await _service.SearchAsync(EmptyCriteria());

        Assert.NotNull(_captured);
        Assert.Equal(SearchService.MaxResults, _captured.MaxResults);
    }

    [Fact]
    public async Task Search_without_company_throws_InvalidOperationException()
    {
        _currentUser.CompanyId.Returns((Guid?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SearchAsync(EmptyCriteria()));

        await _listings.DidNotReceive().SearchAsync(Arg.Any<ListingSearchQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetDetails_excludes_the_current_users_company()
    {
        var listingId = Guid.NewGuid();

        var result = await _service.GetDetailsAsync(listingId);

        Assert.Null(result);
        await _listings.Received(1).GetSearchableAsync(listingId, CompanyId, Arg.Any<CancellationToken>());
    }

    // NFR-02: search results must never carry the owner company.
    [Fact]
    public void Search_result_models_contain_no_owner_fields()
    {
        var propertyNames = typeof(ListingSearchItem).GetProperties()
            .Concat(typeof(ListingDetailsItem).GetProperties())
            .Select(p => p.Name);

        Assert.All(propertyNames, name =>
        {
            Assert.DoesNotContain("Company", name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Owner", name, StringComparison.OrdinalIgnoreCase);
        });
    }

    private static ListingSearchCriteria EmptyCriteria()
    {
        return new ListingSearchCriteria(null, null, null, null, null);
    }
}
