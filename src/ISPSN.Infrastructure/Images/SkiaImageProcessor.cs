using ISPSN.Application.Images;
using ISPSN.Domain.Entities;
using SkiaSharp;

namespace ISPSN.Infrastructure.Images;

/// <summary>
/// Validates, re-encodes and resizes photos with SkiaSharp. Stateless.
/// </summary>
public sealed class SkiaImageProcessor : IImageProcessor
{
    private const string NoContentMessage = "Upload a JPEG or PNG photo.";
    private const string TooLargeMessage = "The photo must be at most 5 MB.";
    private const string WrongFormatMessage = "The photo must be a JPEG or PNG file.";
    private const string CouldNotReadMessage = "The photo could not be read. Upload a valid JPEG or PNG file.";
    private const string DimensionsTooLargeMessage = "The photo dimensions are too large.";

    private const int ReadChunkSize = 81_920;
    private const int JpegQuality = 85;
    private const int ThumbnailJpegQuality = 80;

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public async Task<ProcessedImage> ProcessAsync(Stream content, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var bytes = await ReadLimitedAsync(content, ct);

        SKEncodedImageFormat expectedFormat;
        if (StartsWith(bytes, JpegSignature))
        {
            expectedFormat = SKEncodedImageFormat.Jpeg;
        }
        else if (StartsWith(bytes, PngSignature))
        {
            expectedFormat = SKEncodedImageFormat.Png;
        }
        else
        {
            throw new ImageRejectedException(WrongFormatMessage);
        }

        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data) ?? throw new ImageRejectedException(CouldNotReadMessage);

        if (codec.EncodedFormat != expectedFormat)
        {
            throw new ImageRejectedException(WrongFormatMessage);
        }

        if ((long)codec.Info.Width * codec.Info.Height > ImageRules.MaxDecodedPixels)
        {
            throw new ImageRejectedException(DimensionsTooLargeMessage);
        }

        using var decoded = SKBitmap.Decode(codec) ?? throw new ImageRejectedException(CouldNotReadMessage);

        // Re-encoding with SkiaSharp writes no EXIF, GPS or text metadata; this is how metadata is removed (FR-31, NFR-17).
        using var rotated = ApplyOrientation(decoded, codec.EncodedOrigin);
        var oriented = rotated ?? decoded;

        var isJpeg = expectedFormat == SKEncodedImageFormat.Jpeg;
        var imageData = EncodeFullImage(oriented, expectedFormat, isJpeg ? JpegQuality : 100);
        var thumbnailData = EncodeThumbnail(oriented);

        var contentType = isJpeg ? ListingPhoto.JpegContentType : ListingPhoto.PngContentType;
        return new ProcessedImage(contentType, imageData, thumbnailData);
    }

    private static async Task<byte[]> ReadLimitedAsync(Stream content, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[ReadChunkSize];
        long total = 0;

        int read;
        while ((read = await content.ReadAsync(chunk.AsMemory(), ct)) > 0)
        {
            total += read;
            if (total > ImageRules.MaxFileSizeBytes)
            {
                throw new ImageRejectedException(TooLargeMessage);
            }

            buffer.Write(chunk, 0, read);
        }

        if (total == 0)
        {
            throw new ImageRejectedException(NoContentMessage);
        }

        return buffer.ToArray();
    }

    private static bool StartsWith(byte[] bytes, byte[] signature) =>
        bytes.Length >= signature.Length && bytes.AsSpan(0, signature.Length).SequenceEqual(signature);

    private static byte[] EncodeFullImage(SKBitmap oriented, SKEncodedImageFormat format, int quality)
    {
        var (width, height) = FitWithin(oriented.Width, oriented.Height, ImageRules.MaxImageLongEdge);
        var needsResize = width != oriented.Width || height != oriented.Height;

        using var resized = needsResize
            ? oriented.Resize(new SKImageInfo(width, height), Sampling) ?? throw new ImageRejectedException(CouldNotReadMessage)
            : null;

        return Encode(resized ?? oriented, format, quality);
    }

    private static byte[] EncodeThumbnail(SKBitmap oriented)
    {
        var (width, height) = FitWithin(oriented.Width, oriented.Height, ImageRules.MaxThumbnailLongEdge);

        using var resized = oriented.Resize(new SKImageInfo(width, height), Sampling)
            ?? throw new ImageRejectedException(CouldNotReadMessage);

        // White background, so transparent PNG areas do not turn black in the JPEG thumbnail.
        using var thumbnail = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(thumbnail))
        {
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(resized, 0, 0);
        }

        return Encode(thumbnail, SKEncodedImageFormat.Jpeg, ThumbnailJpegQuality);
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format, int quality)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(format, quality) ?? throw new ImageRejectedException(CouldNotReadMessage);
        return encoded.ToArray();
    }

    // Applies the EXIF orientation so the picture stays upright after the metadata is removed.
    // Returns null when the image is already upright (TopLeft).
    // TopLeft = unchanged; TopRight = mirror horizontally; BottomRight = rotate 180°; BottomLeft = mirror vertically;
    // LeftTop = transpose; RightTop = rotate 90° clockwise; RightBottom = transverse; LeftBottom = rotate 90° counter-clockwise.
    // For the last four, width and height are swapped.
    private static SKBitmap? ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin == SKEncodedOrigin.TopLeft)
        {
            return null;
        }

        int w = source.Width;
        int h = source.Height;
        var swapsSides = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

        var result = swapsSides ? new SKBitmap(new SKImageInfo(h, w)) : new SKBitmap(new SKImageInfo(w, h));
        using var canvas = new SKCanvas(result);

        // Canvas transforms apply to the drawn pixels in reverse call order (the last call acts first).
        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Translate(w, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.Translate(w, h);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Translate(0, h);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop:
                // (x, y) -> (y, x)
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.RightTop:
                // (x, y) -> (h - y, x)
                canvas.Translate(h, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                // (x, y) -> (h - y, w - x)
                canvas.Translate(h, w);
                canvas.RotateDegrees(-90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftBottom:
                // (x, y) -> (y, w - x)
                canvas.Translate(0, w);
                canvas.RotateDegrees(-90);
                break;
        }

        canvas.DrawBitmap(source, 0, 0);
        return result;
    }

    private static (int Width, int Height) FitWithin(int width, int height, int maxLongEdge)
    {
        var longEdge = Math.Max(width, height);
        if (longEdge <= maxLongEdge)
        {
            return (width, height);
        }

        var scale = (double)maxLongEdge / longEdge;
        var newWidth = Math.Max(1, (int)Math.Round(width * scale));
        var newHeight = Math.Max(1, (int)Math.Round(height * scale));
        return (newWidth, newHeight);
    }
}
