namespace ISPSN.Application.Images;

/// <summary>
/// Thrown when an uploaded photo is not accepted. The message is shown to the user.
/// </summary>
public class ImageRejectedException : Exception
{
    public ImageRejectedException(string message)
        : base(message)
    {
    }
}
