using System.ComponentModel.DataAnnotations;
using ISPSN.Domain.Entities;

namespace ISPSN.Web.Models.Categories;

public class CategoryNameInputModel
{
    [Required]
    [StringLength(Category.NameMaxLength)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;
}
