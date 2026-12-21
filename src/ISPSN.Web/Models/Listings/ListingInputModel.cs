using System.ComponentModel.DataAnnotations;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Enums;

namespace ISPSN.Web.Models.Listings;

public class ListingInputModel
{
    [Required(ErrorMessage = "Select a subcategory.")]
    [Display(Name = "Subcategory")]
    public Guid? CategoryId { get; set; }

    [Required]
    [StringLength(Listing.PartNumberMaxLength)]
    [Display(Name = "Part number")]
    public string PartNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(Listing.ManufacturerMaxLength)]
    public string Manufacturer { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a condition.")]
    public PartCondition? Condition { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Required(ErrorMessage = "Select a request type.")]
    [Display(Name = "Allowed request type")]
    public RequestType? AllowedRequestType { get; set; }

    [StringLength(Listing.DescriptionMaxLength)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Select a photo.")]
    public IFormFile? Photo { get; set; }
}
