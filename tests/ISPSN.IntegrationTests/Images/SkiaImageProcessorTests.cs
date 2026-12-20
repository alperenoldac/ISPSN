using System.Buffers.Binary;
using System.Text;
using ISPSN.Application.Images;
using ISPSN.Infrastructure.Images;
using SkiaSharp;

namespace ISPSN.IntegrationTests.Images;

// These tests use the real SkiaSharp library but no database. All test images are created in code.
public class SkiaImageProcessorTests
{
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly SkiaImageProcessor _processor = new();

    [Fact]
    public async Task Jpeg_with_exif_and_gps_is_stored_without_exif_segment()
    {
        var input = WithExif(CreateJpeg(40, 20), orientation: 1);
        Assert.True(ContainsBytes(input, Encoding.ASCII.GetBytes("Exif\0\0")));

        var result = await _processor.ProcessAsync(new MemoryStream(input));

        var exifHeader = Encoding.ASCII.GetBytes("Exif\0\0");
        Assert.False(ContainsBytes(result.ImageData, exifHeader));
        Assert.False(ContainsBytes(result.ThumbnailData, exifHeader));
        Assert.Equal("image/jpeg", result.ContentType);
        Assert.True(result.ImageData.AsSpan().StartsWith(JpegSignature));
    }

    [Fact]
    public async Task Exif_orientation_is_applied_before_metadata_is_removed()
    {
        var input = WithExif(CreateJpeg(40, 20), orientation: 6);

        var result = await _processor.ProcessAsync(new MemoryStream(input));

        Assert.Equal((20, 40), DecodeSize(result.ImageData));
    }

    [Fact]
    public async Task Png_text_chunk_is_removed()
    {
        var input = WithPngTextChunk(CreatePng(40, 20));
        Assert.True(ContainsBytes(input, Encoding.ASCII.GetBytes("tEXt")));

        var result = await _processor.ProcessAsync(new MemoryStream(input));

        Assert.Equal("image/png", result.ContentType);
        foreach (var chunkType in new[] { "tEXt", "iTXt", "zTXt", "eXIf" })
        {
            Assert.False(ContainsBytes(result.ImageData, Encoding.ASCII.GetBytes(chunkType)));
        }

        Assert.True(result.ImageData.AsSpan().StartsWith(PngSignature));
    }

    [Fact]
    public async Task Large_image_is_scaled_to_1600_and_thumbnail_to_320()
    {
        var input = CreateJpeg(3200, 1600);

        var result = await _processor.ProcessAsync(new MemoryStream(input));

        Assert.Equal((1600, 800), DecodeSize(result.ImageData));
        Assert.Equal((320, 160), DecodeSize(result.ThumbnailData));
    }

    [Fact]
    public async Task Small_image_is_not_upscaled()
    {
        var input = CreateJpeg(100, 50);

        var result = await _processor.ProcessAsync(new MemoryStream(input));

        Assert.Equal((100, 50), DecodeSize(result.ImageData));
        Assert.Equal((100, 50), DecodeSize(result.ThumbnailData));
    }

    [Fact]
    public async Task Thumbnail_of_png_is_jpeg()
    {
        var input = CreatePng(40, 20);

        var result = await _processor.ProcessAsync(new MemoryStream(input));

        Assert.True(result.ThumbnailData.AsSpan().StartsWith(JpegSignature));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("gif")]
    [InlineData("text")]
    [InlineData("jpeg-signature-with-garbage")]
    [InlineData("too-large")]
    public async Task Invalid_input_is_rejected(string inputCase)
    {
        byte[] input = inputCase switch
        {
            "empty" => [],
            "gif" => [.. Encoding.ASCII.GetBytes("GIF89a"), 0x01, 0x00, 0x01, 0x00, 0x00],
            "text" => Encoding.ASCII.GetBytes("hello"),
            "jpeg-signature-with-garbage" => [0xFF, 0xD8, 0xFF, 0x12, 0x34, 0x56, 0x78, 0x9A, 0xBC, 0xDE],
            "too-large" => CreateOversizedJpegLikeBytes(),
            _ => throw new ArgumentOutOfRangeException(nameof(inputCase)),
        };

        await Assert.ThrowsAsync<ImageRejectedException>(() => _processor.ProcessAsync(new MemoryStream(input)));
    }

    private static byte[] CreateOversizedJpegLikeBytes()
    {
        var bytes = new byte[ImageRules.MaxFileSizeBytes + 1];
        JpegSignature.CopyTo(bytes, 0);
        return bytes;
    }

    private static byte[] CreateJpeg(int width, int height) => Create(width, height, SKEncodedImageFormat.Jpeg);

    private static byte[] CreatePng(int width, int height) => Create(width, height, SKEncodedImageFormat.Png);

    private static byte[] Create(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.SteelBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    // Inserts an EXIF APP1 segment (orientation + a GPS IFD) right after the 2-byte JPEG SOI marker.
    private static byte[] WithExif(byte[] jpeg, ushort orientation)
    {
        const int tiffHeaderSize = 8;
        const int ifdEntrySize = 12;
        const int ifd0Offset = tiffHeaderSize;
        const int ifd0Size = 2 + (2 * ifdEntrySize) + 4;   // entry count + 2 entries + next-IFD offset
        const int gpsIfdOffset = ifd0Offset + ifd0Size;
        const int gpsIfdSize = 2 + (1 * ifdEntrySize) + 4; // entry count + 1 entry + next-IFD offset
        const int tiffSize = gpsIfdOffset + gpsIfdSize;

        var tiff = new byte[tiffSize];
        var span = tiff.AsSpan();

        // TIFF header: big-endian ("MM"), magic 42, IFD0 at offset 8.
        span[0] = (byte)'M';
        span[1] = (byte)'M';
        BinaryPrimitives.WriteUInt16BigEndian(span[2..], 0x002A);
        BinaryPrimitives.WriteUInt32BigEndian(span[4..], ifd0Offset);

        // IFD0: 2 entries.
        var p = ifd0Offset;
        BinaryPrimitives.WriteUInt16BigEndian(span[p..], 2);
        p += 2;

        // Entry 1: Orientation (0x0112), SHORT (3), count 1, value in the first 2 bytes of the value field.
        BinaryPrimitives.WriteUInt16BigEndian(span[p..], 0x0112);
        BinaryPrimitives.WriteUInt16BigEndian(span[(p + 2)..], 3);
        BinaryPrimitives.WriteUInt32BigEndian(span[(p + 4)..], 1);
        BinaryPrimitives.WriteUInt16BigEndian(span[(p + 8)..], orientation);
        p += ifdEntrySize;

        // Entry 2: GPSInfo pointer (0x8825), LONG (4), count 1, value = offset of the GPS IFD.
        BinaryPrimitives.WriteUInt16BigEndian(span[p..], 0x8825);
        BinaryPrimitives.WriteUInt16BigEndian(span[(p + 2)..], 4);
        BinaryPrimitives.WriteUInt32BigEndian(span[(p + 4)..], 1);
        BinaryPrimitives.WriteUInt32BigEndian(span[(p + 8)..], gpsIfdOffset);
        p += ifdEntrySize;

        // Next-IFD offset: 0 (no more IFDs).
        BinaryPrimitives.WriteUInt32BigEndian(span[p..], 0);

        // GPS IFD: 1 entry.
        p = gpsIfdOffset;
        BinaryPrimitives.WriteUInt16BigEndian(span[p..], 1);
        p += 2;

        // Entry: GPSVersionID (0x0000), BYTE (1), count 4, value 02 03 00 00.
        BinaryPrimitives.WriteUInt16BigEndian(span[p..], 0x0000);
        BinaryPrimitives.WriteUInt16BigEndian(span[(p + 2)..], 1);
        BinaryPrimitives.WriteUInt32BigEndian(span[(p + 4)..], 4);
        span[p + 8] = 0x02;
        span[p + 9] = 0x03;
        span[p + 10] = 0x00;
        span[p + 11] = 0x00;
        p += ifdEntrySize;

        // Next-IFD offset: 0.
        BinaryPrimitives.WriteUInt32BigEndian(span[p..], 0);

        // APP1 segment: marker FF E1, 2-byte length (counts itself + payload), "Exif\0\0", TIFF data.
        var exifHeader = Encoding.ASCII.GetBytes("Exif\0\0");
        var segmentLength = 2 + exifHeader.Length + tiff.Length;
        var app1 = new byte[2 + segmentLength];
        app1[0] = 0xFF;
        app1[1] = 0xE1;
        BinaryPrimitives.WriteUInt16BigEndian(app1.AsSpan(2), (ushort)segmentLength);
        exifHeader.CopyTo(app1, 4);
        tiff.CopyTo(app1, 4 + exifHeader.Length);

        // SOI (2 bytes) + APP1 + the rest of the original JPEG.
        return [.. jpeg.AsSpan(0, 2), .. app1, .. jpeg.AsSpan(2)];
    }

    // Inserts a tEXt chunk right after the IHDR chunk.
    private static byte[] WithPngTextChunk(byte[] png)
    {
        // PNG signature (8) + IHDR chunk: length (4) + type (4) + data (13) + CRC (4).
        const int afterIhdr = 8 + 4 + 4 + 13 + 4;

        var type = Encoding.ASCII.GetBytes("tEXt");
        var data = Encoding.Latin1.GetBytes("Comment\0Demo Factory A GPS 37.0,35.3");

        var chunk = new byte[4 + type.Length + data.Length + 4];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        type.CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);

        // The CRC covers the chunk type and data, not the length.
        var crc = Crc32(chunk.AsSpan(4, type.Length + data.Length));
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length), crc);

        return [.. png.AsSpan(0, afterIhdr), .. chunk, .. png.AsSpan(afterIhdr)];
    }

    // Standard CRC-32 (polynomial 0xEDB88320), as used by PNG.
    private static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static bool ContainsBytes(byte[] haystack, byte[] needle) =>
        haystack.AsSpan().IndexOf(needle) >= 0;

    private static (int Width, int Height) DecodeSize(byte[] image)
    {
        using var bitmap = SKBitmap.Decode(image);
        Assert.NotNull(bitmap);
        return (bitmap.Width, bitmap.Height);
    }
}
