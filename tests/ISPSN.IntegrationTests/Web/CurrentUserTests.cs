using System.Security.Claims;
using ISPSN.Application.Security;
using ISPSN.Web.Security;
using Microsoft.AspNetCore.Http;

namespace ISPSN.IntegrationTests.Web;

public class CurrentUserTests
{
    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CompanyId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public void CompanyId_is_read_from_the_company_claim()
    {
        var currentUser = CreateCurrentUser(new Claim(IspsnClaimTypes.CompanyId, CompanyId.ToString()));

        Assert.Equal(CompanyId, currentUser.CompanyId);
    }

    [Fact]
    public void CompanyId_is_null_without_company_claim()
    {
        var currentUser = CreateCurrentUser();

        Assert.Null(currentUser.CompanyId);
    }

    [Fact]
    public void CompanyId_throws_for_an_invalid_company_claim()
    {
        var currentUser = CreateCurrentUser(new Claim(IspsnClaimTypes.CompanyId, "not-a-guid"));

        Assert.Throws<InvalidOperationException>(() => currentUser.CompanyId);
    }

    private static CurrentUser CreateCurrentUser(params Claim[] extraClaims)
    {
        Claim[] claims = [new Claim(ClaimTypes.NameIdentifier, UserId.ToString()), .. extraClaims];
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test")),
        };

        return new CurrentUser(new HttpContextAccessor { HttpContext = httpContext });
    }
}
