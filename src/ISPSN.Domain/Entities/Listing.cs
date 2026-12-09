using ISPSN.Domain.Enums;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Entities;

/// <summary>
/// A spare part that a company offers to the network. Part of the quantity can be
/// reserved by accepted requests; a removed listing is kept for history (soft delete).
/// </summary>
public class Listing
{
    public const int PartNumberMaxLength = 100;
    public const int ManufacturerMaxLength = 100;
    public const int DescriptionMaxLength = 1000;

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string PartNumber { get; private set; } = string.Empty;
    public string Manufacturer { get; private set; } = string.Empty;
    public PartCondition Condition { get; private set; }
    public int Quantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public RequestType AllowedRequestType { get; private set; }
    public string? Description { get; private set; }
    public bool IsRemoved { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public ListingPhoto? Photo { get; private set; }

    public int AvailableQuantity => Quantity - ReservedQuantity;

    // Used by EF Core to materialize entities from the database (configured in a later PR).
    private Listing()
    {
    }

    public static Listing Create(
        Guid companyId,
        Category category,
        string partNumber,
        string manufacturer,
        PartCondition condition,
        int quantity,
        RequestType allowedRequestType,
        string? description,
        ListingPhoto photo,
        DateTimeOffset now)
    {
        if (companyId == Guid.Empty)
        {
            throw new DomainRuleException("Listing company is required.");
        }

        var details = ValidateDetails(
            category, partNumber, manufacturer, condition, quantity, allowedRequestType, description);

        if (photo is null)
        {
            throw new DomainRuleException("Listing photo is required.");
        }

        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            ReservedQuantity = 0,
            IsRemoved = false,
            CreatedAt = now,
        };

        listing.ApplyDetails(details, now);
        photo.AttachTo(listing.Id);
        listing.Photo = photo;
        return listing;
    }

    public void Update(
        Category category,
        string partNumber,
        string manufacturer,
        PartCondition condition,
        int quantity,
        RequestType allowedRequestType,
        string? description,
        DateTimeOffset now)
    {
        EnsureNotRemoved();

        // Validate everything first so a failed update leaves the entity unchanged.
        var details = ValidateDetails(
            category, partNumber, manufacturer, condition, quantity, allowedRequestType, description);

        if (details.Quantity < ReservedQuantity)
        {
            throw new DomainRuleException(
                $"Listing quantity cannot be lower than the reserved quantity ({ReservedQuantity}).");
        }

        ApplyDetails(details, now);
    }

    public void ReplacePhoto(ListingPhoto photo, DateTimeOffset now)
    {
        EnsureNotRemoved();

        if (photo is null)
        {
            throw new DomainRuleException("Listing photo is required.");
        }

        photo.AttachTo(Id);
        Photo = photo;
        UpdatedAt = now;
    }

    public void Reserve(int quantity)
    {
        EnsureNotRemoved();

        if (quantity <= 0)
        {
            throw new DomainRuleException("Reserved quantity must be greater than zero.");
        }

        if (quantity > AvailableQuantity)
        {
            throw new DomainRuleException(
                $"Cannot reserve {quantity}; only {AvailableQuantity} available.");
        }

        ReservedQuantity += quantity;
    }

    public void Release(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainRuleException("Released quantity must be greater than zero.");
        }

        if (quantity > ReservedQuantity)
        {
            throw new DomainRuleException(
                $"Cannot release {quantity}; only {ReservedQuantity} reserved.");
        }

        ReservedQuantity -= quantity;
    }

    public void Remove(bool hasOpenRequests, DateTimeOffset now)
    {
        EnsureNotRemoved();

        if (hasOpenRequests)
        {
            throw new DomainRuleException("A listing that has open requests cannot be removed.");
        }

        IsRemoved = true;
        Photo = null;
        UpdatedAt = now;
    }

    private void EnsureNotRemoved()
    {
        if (IsRemoved)
        {
            throw new DomainRuleException("The listing has been removed.");
        }
    }

    private void ApplyDetails(ListingDetails details, DateTimeOffset now)
    {
        CategoryId = details.CategoryId;
        PartNumber = details.PartNumber;
        Manufacturer = details.Manufacturer;
        Condition = details.Condition;
        Quantity = details.Quantity;
        AllowedRequestType = details.AllowedRequestType;
        Description = details.Description;
        UpdatedAt = now;
    }

    // Shared by Create and Update; returns cleaned values without changing the entity.
    private static ListingDetails ValidateDetails(
        Category category,
        string partNumber,
        string manufacturer,
        PartCondition condition,
        int quantity,
        RequestType allowedRequestType,
        string? description)
    {
        if (category is null)
        {
            throw new DomainRuleException("Listing category is required.");
        }

        if (category.IsRoot)
        {
            throw new DomainRuleException("A listing must use a subcategory, not a root category.");
        }

        var validPartNumber = RequireText(partNumber, "part number", PartNumberMaxLength);
        var validManufacturer = RequireText(manufacturer, "manufacturer", ManufacturerMaxLength);

        if (!Enum.IsDefined(condition))
        {
            throw new DomainRuleException("Listing condition is not valid.");
        }

        if (quantity < 1)
        {
            throw new DomainRuleException("Listing quantity must be at least 1.");
        }

        if (!Enum.IsDefined(allowedRequestType))
        {
            throw new DomainRuleException("Listing allowed request type is not valid.");
        }

        string? validDescription = null;
        if (!string.IsNullOrWhiteSpace(description))
        {
            validDescription = description.Trim();
            if (validDescription.Length > DescriptionMaxLength)
            {
                throw new DomainRuleException(
                    $"Listing description must be at most {DescriptionMaxLength} characters.");
            }
        }

        return new ListingDetails(
            category.Id,
            validPartNumber,
            validManufacturer,
            condition,
            quantity,
            allowedRequestType,
            validDescription);
    }

    private static string RequireText(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainRuleException($"Listing {fieldName} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainRuleException($"Listing {fieldName} must be at most {maxLength} characters.");
        }

        return trimmed;
    }

    private sealed record ListingDetails(
        Guid CategoryId,
        string PartNumber,
        string Manufacturer,
        PartCondition Condition,
        int Quantity,
        RequestType AllowedRequestType,
        string? Description);
}
