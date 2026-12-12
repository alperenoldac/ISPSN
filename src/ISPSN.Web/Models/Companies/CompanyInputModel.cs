using System.ComponentModel.DataAnnotations;
using ISPSN.Domain.Entities;

namespace ISPSN.Web.Models.Companies;

public class CompanyInputModel
{
    [Required]
    [StringLength(Company.NameMaxLength)]
    [Display(Name = "Company name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(Company.ContactPersonMaxLength)]
    [Display(Name = "Contact person")]
    public string ContactPerson { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(Company.PhoneMaxLength)]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(Company.EmailMaxLength)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(Company.AddressMaxLength)]
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;
}
