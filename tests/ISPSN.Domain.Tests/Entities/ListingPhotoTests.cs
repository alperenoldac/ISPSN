using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Tests.Entities;

public class ListingPhotoTests
{
    private static readonly byte[] ImageData = [1, 2, 3];
    private static readonly byte[] ThumbnailData = [4, 5];
    private static readonly DateTimeOffset UploadedAt = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(ListingPhoto.JpegContentType)]
    [InlineData(ListingPhoto.PngContentType)]
    public void Create_ValidContentType_SetsFields(string contentType)
    {
        var photo = ListingPhoto.Create(contentType, ImageData, ThumbnailData, UploadedAt);

        Assert.NotEqual(Guid.Empty, photo.Id);
        Assert.Equal(Guid.Empty, photo.ListingId);
        Assert.Equal(contentType, photo.ContentType);
        Assert.Equal(ImageData, photo.ImageData);
        Assert.Equal(ThumbnailData, photo.ThumbnailData);
        Assert.Equal(UploadedAt, photo.UploadedAt);
    }

    [Theory]
    [InlineData("image/gif")]
    [InlineData("IMAGE/JPEG")]
    [InlineData("")]
    public void Create_OtherContentType_ThrowsDomainRuleException(string contentType)
    {
        Assert.Throws<DomainRuleException>(
            () => ListingPhoto.Create(contentType, ImageData, ThumbnailData, UploadedAt));
    }

    [Fact]
    public void Create_EmptyImageData_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(
            () => ListingPhoto.Create(ListingPhoto.JpegContentType, [], ThumbnailData, UploadedAt));
    }

    [Fact]
    public void Create_NullImageData_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(
            () => ListingPhoto.Create(ListingPhoto.JpegContentType, null!, ThumbnailData, UploadedAt));
    }

    [Fact]
    public void Create_EmptyThumbnailData_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(
            () => ListingPhoto.Create(ListingPhoto.JpegContentType, ImageData, [], UploadedAt));
    }

    [Fact]
    public void Create_NullThumbnailData_ThrowsDomainRuleException()
    {
        Assert.Throws<DomainRuleException>(
            () => ListingPhoto.Create(ListingPhoto.JpegContentType, ImageData, null!, UploadedAt));
    }
}
