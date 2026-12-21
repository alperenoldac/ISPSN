using System.ComponentModel.DataAnnotations;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Enums;

namespace ISPSN.Web.Models.Search;

public class SearchInputModel
{
    [StringLength(Listing.PartNumberMaxLength)]
    [Display(Name = "Part number")]
    public string? PartNumber { get; set; }

    [StringLength(Listing.ManufacturerMaxLength)]
    public string? Manufacturer { get; set; }

    [Display(Name = "Category")]
    public Guid? CategoryId { get; set; }

    public PartCondition? Condition { get; set; }

    [StringLength(200)]
    [Display(Name = "Description contains")]
    public string? Text { get; set; }
}
