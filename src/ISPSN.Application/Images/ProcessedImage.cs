using ISPSN.Domain.Entities;

namespace ISPSN.Application.Images;

/// <summary>
/// A validated, re-encoded photo without metadata.
/// <see cref="ContentType"/> is <see cref="ListingPhoto.JpegContentType"/> or <see cref="ListingPhoto.PngContentType"/>.
/// <see cref="ThumbnailData"/> is always JPEG.
/// </summary>
public sealed record ProcessedImage(string ContentType, byte[] ImageData, byte[] ThumbnailData);
