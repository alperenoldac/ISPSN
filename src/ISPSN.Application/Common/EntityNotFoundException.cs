namespace ISPSN.Application.Common;

/// <summary>
/// Thrown when a requested entity does not exist (the web layer turns it into a 404).
/// </summary>
public class EntityNotFoundException : Exception
{
    public EntityNotFoundException(string message)
        : base(message)
    {
    }
}
