using ISPSN.Application.Abstractions;
using ISPSN.Application.Categories;
using ISPSN.Application.Common;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;
using NSubstitute;

namespace ISPSN.Application.Tests.Categories;

public class CategoryServiceTests
{
    private readonly ICategoryRepository _repository = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _service = new CategoryService(_repository, _unitOfWork);
    }

    [Fact]
    public async Task CreateRoot_adds_root_and_system_Other_subcategory_and_saves_once()
    {
        var added = new List<Category>();
        _repository.Add(Arg.Do<Category>(added.Add));

        await _service.CreateRootAsync("Bearings");

        Assert.Equal(2, added.Count);
        var root = Assert.Single(added, c => c.IsRoot);
        Assert.Equal("Bearings", root.Name);
        Assert.False(root.IsSystem);
        var other = Assert.Single(added, c => !c.IsRoot);
        Assert.Equal(root.Id, other.ParentId);
        Assert.True(other.IsSystem);
        Assert.Equal(Category.OtherName, other.Name);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateRoot_with_existing_root_name_throws_and_never_saves()
    {
        _repository.NameExistsAmongSiblingsAsync(null, "BEARINGS", null, Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.CreateRootAsync("Bearings"));

        _repository.DidNotReceive().Add(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddSubcategory_with_unknown_parent_throws_EntityNotFoundException()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Category?)null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.AddSubcategoryAsync(Guid.NewGuid(), "Ball Bearings"));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddSubcategory_with_existing_sibling_name_throws_and_never_saves()
    {
        var root = Category.CreateRoot("Bearings");
        _repository.GetByIdAsync(root.Id, Arg.Any<CancellationToken>()).Returns(root);
        _repository.NameExistsAmongSiblingsAsync(root.Id, "BALL BEARINGS", null, Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.AddSubcategoryAsync(root.Id, "Ball Bearings"));

        _repository.DidNotReceive().Add(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddSubcategory_to_system_Other_root_throws_and_never_saves()
    {
        var otherRoot = Category.CreateSystemOtherRoot();
        _repository.GetByIdAsync(otherRoot.Id, Arg.Any<CancellationToken>()).Returns(otherRoot);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.AddSubcategoryAsync(otherRoot.Id, "Seals"));

        _repository.DidNotReceive().Add(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rename_of_system_category_throws_and_never_saves()
    {
        var other = Category.CreateRoot("Bearings").AddSystemOtherSubcategory();
        _repository.GetByIdAsync(other.Id, Arg.Any<CancellationToken>()).Returns(other);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.RenameAsync(other.Id, "Miscellaneous"));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rename_to_sibling_name_throws_excluding_own_id_and_never_saves()
    {
        var root = Category.CreateRoot("Bearings");
        var sub = root.AddSubcategory("Ball Bearings");
        _repository.GetByIdAsync(sub.Id, Arg.Any<CancellationToken>()).Returns(sub);
        _repository.NameExistsAmongSiblingsAsync(root.Id, "ROLLER BEARINGS", sub.Id, Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.RenameAsync(sub.Id, "Roller Bearings"));

        await _repository.Received(1)
            .NameExistsAmongSiblingsAsync(root.Id, "ROLLER BEARINGS", sub.Id, Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_of_root_with_only_system_Other_child_and_no_listings_removes_both_and_saves_once()
    {
        var root = Category.CreateRoot("Bearings");
        var other = root.AddSystemOtherSubcategory();
        _repository.GetByIdAsync(root.Id, Arg.Any<CancellationToken>()).Returns(root);
        _repository.GetChildrenAsync(root.Id, Arg.Any<CancellationToken>()).Returns([other]);

        await _service.DeleteAsync(root.Id);

        _repository.Received(1).Remove(other);
        _repository.Received(1).Remove(root);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_of_root_with_non_system_subcategory_throws_and_never_removes_or_saves()
    {
        var root = Category.CreateRoot("Bearings");
        var other = root.AddSystemOtherSubcategory();
        var sub = root.AddSubcategory("Ball Bearings");
        _repository.GetByIdAsync(root.Id, Arg.Any<CancellationToken>()).Returns(root);
        _repository.GetChildrenAsync(root.Id, Arg.Any<CancellationToken>()).Returns([other, sub]);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.DeleteAsync(root.Id));

        _repository.DidNotReceive().Remove(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_of_root_whose_system_Other_child_has_listings_throws_and_never_saves()
    {
        var root = Category.CreateRoot("Bearings");
        var other = root.AddSystemOtherSubcategory();
        _repository.GetByIdAsync(root.Id, Arg.Any<CancellationToken>()).Returns(root);
        _repository.GetChildrenAsync(root.Id, Arg.Any<CancellationToken>()).Returns([other]);
        _repository.HasListingsAsync(other.Id, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.DeleteAsync(root.Id));

        _repository.DidNotReceive().Remove(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_of_subcategory_with_listings_throws_and_never_saves()
    {
        var sub = Category.CreateRoot("Bearings").AddSubcategory("Ball Bearings");
        _repository.GetByIdAsync(sub.Id, Arg.Any<CancellationToken>()).Returns(sub);
        _repository.HasListingsAsync(sub.Id, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.DeleteAsync(sub.Id));

        _repository.DidNotReceive().Remove(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_of_system_category_throws_and_never_saves()
    {
        var otherRoot = Category.CreateSystemOtherRoot();
        _repository.GetByIdAsync(otherRoot.Id, Arg.Any<CancellationToken>()).Returns(otherRoot);
        _repository.GetChildrenAsync(otherRoot.Id, Arg.Any<CancellationToken>()).Returns([]);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.DeleteAsync(otherRoot.Id));

        _repository.DidNotReceive().Remove(Arg.Any<Category>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetTree_orders_non_system_by_name_and_puts_system_last_at_both_levels()
    {
        var otherRoot = Category.CreateSystemOtherRoot();
        var seals = Category.CreateRoot("seals");
        var bearings = Category.CreateRoot("Bearings");
        var bearingsOther = bearings.AddSystemOtherSubcategory();
        var roller = bearings.AddSubcategory("roller");
        var ball = bearings.AddSubcategory("Ball");
        _repository.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns([otherRoot, seals, bearingsOther, roller, bearings, ball]);

        var tree = await _service.GetTreeAsync();

        Assert.Equal(["Bearings", "seals", Category.OtherName], tree.Select(r => r.Name));
        Assert.True(tree[2].IsSystem);
        Assert.Equal(["Ball", "roller", Category.OtherName], tree[0].Subcategories.Select(s => s.Name));
        Assert.True(tree[0].Subcategories[2].IsSystem);
    }
}
