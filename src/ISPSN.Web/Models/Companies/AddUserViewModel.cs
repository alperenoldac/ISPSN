namespace ISPSN.Web.Models.Companies;

public class AddUserViewModel
{
    public Guid CompanyId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public NewUserInputModel Input { get; set; } = new();
}
