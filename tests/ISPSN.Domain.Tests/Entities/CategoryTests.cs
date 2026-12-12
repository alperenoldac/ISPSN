using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Tests.Entities;

public class CategoryTests
{
    [Fact]
    public void CreateRoot_ValidName_CreatesNonSystemRoot()
    {
        var category = Category.CreateRoot("Bearings");

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Bearings", category.Name);
        Assert.Null(category.ParentId);
        Assert.True(category.IsRoot);
        Assert.False(category.IsSystem);
    }

    [Fact]
    public void CreateRoot_NameWithSpaces_TrimsNameAndSetsUpperCaseNormalizedName()
    {
        var category = Category.CreateRoot("  Ball Bearings  ");

        Assert.Equal("Ball Bearings", category.Name);
        Assert.Equal("BALL BEARINGS", category.NormalizedName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateRoot_EmptyName_ThrowsDomainRuleException(string name)
    {
        Assert.Throws<DomainRuleException>(() => Category.CreateRoot(name));
    }

    [Fact]
    public void CreateRoot_NameLongerThanMax_ThrowsDomainRuleException()
    {
        var name = new string('a', Category.NameMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => Category.CreateRoot(name));
    }

    [Fact]
    public void CreateRoot_NameAtMaxLength_IsAccepted()
    {
        var name = new string('a', Category.NameMaxLength);

        var category = Category.CreateRoot(name);

        Assert.Equal(name, category.Name);
    }

    [Fact]
    public void AddSubcategory_OnRoot_SetsParentIdToRootId()
    {
        var root = Category.CreateRoot("Bearings");

        var sub = root.AddSubcategory(" Ball Bearings ");

        Assert.NotEqual(Guid.Empty, sub.Id);
        Assert.NotEqual(root.Id, sub.Id);
        Assert.Equal(root.Id, sub.ParentId);
        Assert.False(sub.IsRoot);
        Assert.False(sub.IsSystem);
        Assert.Equal("Ball Bearings", sub.Name);
        Assert.Equal("BALL BEARINGS", sub.NormalizedName);
    }

    [Fact]
    public void AddSubcategory_OnSubcategory_ThrowsDomainRuleException()
    {
        var sub = Category.CreateRoot("Bearings").AddSubcategory("Ball Bearings");

        Assert.Throws<DomainRuleException>(() => sub.AddSubcategory("Small Ball Bearings"));
    }

    [Fact]
    public void AddSubcategory_on_system_root_throws()
    {
        var otherRoot = Category.CreateSystemOtherRoot();

        Assert.Throws<DomainRuleException>(() => otherRoot.AddSubcategory("Seals"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddSubcategory_EmptyName_ThrowsDomainRuleException(string name)
    {
        var root = Category.CreateRoot("Bearings");

        Assert.Throws<DomainRuleException>(() => root.AddSubcategory(name));
    }

    [Fact]
    public void AddSubcategory_NameLongerThanMax_ThrowsDomainRuleException()
    {
        var root = Category.CreateRoot("Bearings");
        var name = new string('a', Category.NameMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => root.AddSubcategory(name));
    }

    [Fact]
    public void CreateSystemOtherRoot_Always_CreatesSystemRootNamedOther()
    {
        var other = Category.CreateSystemOtherRoot();

        Assert.Equal(Category.OtherName, other.Name);
        Assert.Equal("OTHER", other.NormalizedName);
        Assert.True(other.IsRoot);
        Assert.True(other.IsSystem);
    }

    [Fact]
    public void AddSystemOtherSubcategory_OnRoot_CreatesSystemSubcategoryNamedOther()
    {
        var root = Category.CreateRoot("Bearings");

        var other = root.AddSystemOtherSubcategory();

        Assert.Equal(Category.OtherName, other.Name);
        Assert.Equal(root.Id, other.ParentId);
        Assert.False(other.IsRoot);
        Assert.True(other.IsSystem);
    }

    [Fact]
    public void AddSystemOtherSubcategory_OnSubcategory_ThrowsDomainRuleException()
    {
        var sub = Category.CreateRoot("Bearings").AddSubcategory("Ball Bearings");

        Assert.Throws<DomainRuleException>(() => sub.AddSystemOtherSubcategory());
    }

    [Fact]
    public void Rename_NormalCategory_ChangesNameAndNormalizedName()
    {
        var category = Category.CreateRoot("Bearings");

        category.Rename("  Seals  ");

        Assert.Equal("Seals", category.Name);
        Assert.Equal("SEALS", category.NormalizedName);
    }

    [Fact]
    public void Rename_SystemRoot_ThrowsDomainRuleException()
    {
        var other = Category.CreateSystemOtherRoot();

        Assert.Throws<DomainRuleException>(() => other.Rename("Miscellaneous"));
        Assert.Equal(Category.OtherName, other.Name);
    }

    [Fact]
    public void Rename_SystemSubcategory_ThrowsDomainRuleException()
    {
        var other = Category.CreateRoot("Bearings").AddSystemOtherSubcategory();

        Assert.Throws<DomainRuleException>(() => other.Rename("Miscellaneous"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_EmptyName_ThrowsDomainRuleException(string name)
    {
        var category = Category.CreateRoot("Bearings");

        Assert.Throws<DomainRuleException>(() => category.Rename(name));
        Assert.Equal("Bearings", category.Name);
    }

    [Fact]
    public void Rename_NameLongerThanMax_ThrowsDomainRuleException()
    {
        var category = Category.CreateRoot("Bearings");
        var name = new string('a', Category.NameMaxLength + 1);

        Assert.Throws<DomainRuleException>(() => category.Rename(name));
    }

    [Fact]
    public void EnsureCanDelete_SystemCategory_ThrowsDomainRuleException()
    {
        var other = Category.CreateSystemOtherRoot();

        Assert.Throws<DomainRuleException>(() => other.EnsureCanDelete(hasListings: false, hasSubcategories: false));
    }

    [Fact]
    public void EnsureCanDelete_HasListings_ThrowsDomainRuleException()
    {
        var category = Category.CreateRoot("Bearings");

        Assert.Throws<DomainRuleException>(() => category.EnsureCanDelete(hasListings: true, hasSubcategories: false));
    }

    [Fact]
    public void EnsureCanDelete_HasSubcategories_ThrowsDomainRuleException()
    {
        var category = Category.CreateRoot("Bearings");

        Assert.Throws<DomainRuleException>(() => category.EnsureCanDelete(hasListings: false, hasSubcategories: true));
    }

    [Fact]
    public void EnsureCanDelete_NormalEmptyCategory_DoesNotThrow()
    {
        var category = Category.CreateRoot("Bearings");

        var exception = Record.Exception(() => category.EnsureCanDelete(hasListings: false, hasSubcategories: false));

        Assert.Null(exception);
    }
}
