using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Entities;

/// <summary>
/// The photo of a listing. Image bytes are already re-encoded (no EXIF) when they reach the domain.
/// It is identified only by a random GUID, so it never reveals the owner company.
/// </summary>
public class ListingPhoto
{
    public const string JpegContentType = "image/jpeg";
    public const string PngContentType = "image/png";

    public Guid Id { get; private set; }
    public Guid ListingId { get; private set; }
    public string ContentType { get; private set; } = string.Empty;
    public byte[] ImageData { get; private set; } = [];
    public byte[] ThumbnailData { get; private set; } = [];
    public DateTimeOffset UploadedAt { get; private set; }

    // Used by EF Core to materialize entities from the database (configured in a later PR).
    private ListingPhoto()
    {
    }

    public static ListingPhoto Create(
        string contentType,
        byte[] imageData,
        byte[] thumbnailData,
        DateTimeOffset uploadedAt)
    {
        if (contentType != JpegContentType && contentType != PngContentType)
        {
            throw new DomainRuleException(
                $"Listing photo content type must be '{JpegContentType}' or '{PngContentType}'.");
        }

        if (imageData is null || imageData.Length == 0)
        {
            throw new DomainRuleException("Listing photo image data is required.");
        }

        if (thumbnailData is null || thumbnailData.Length == 0)
        {
            throw new DomainRuleException("Listing photo thumbnail data is required.");
        }

        return new ListingPhoto
        {
            Id = Guid.NewGuid(),
            ContentType = contentType,
            ImageData = imageData,
            ThumbnailData = thumbnailData,
            UploadedAt = uploadedAt,
        };
    }

    // Only Listing links a photo to itself, so the link always matches the owning listing.
    internal void AttachTo(Guid listingId)
    {
        ListingId = listingId;
    }
}
