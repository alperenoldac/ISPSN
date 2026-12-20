namespace ISPSN.Application.Images;

public interface IImageProcessor
{
    /// <summary>
    /// Validates an uploaded photo by checking its content (never the file name or Content-Type),
    /// removes all metadata by re-encoding it and creates a thumbnail.
    /// </summary>
    /// <exception cref="ImageRejectedException">The content is not a valid JPEG or PNG photo within the limits.</exception>
    Task<ProcessedImage> ProcessAsync(Stream content, CancellationToken ct = default);
}
