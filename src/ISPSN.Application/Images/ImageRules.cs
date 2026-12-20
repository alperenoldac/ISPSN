namespace ISPSN.Application.Images;

/// <summary>
/// Limits for uploaded listing photos.
/// </summary>
public static class ImageRules
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;   // 5 MB = 5,242,880 bytes (FR-30, NFR-19)
    public const int MaxImageLongEdge = 1600;
    public const int MaxThumbnailLongEdge = 320;
    public const long MaxDecodedPixels = 50_000_000;          // protects against decompression bombs
}
