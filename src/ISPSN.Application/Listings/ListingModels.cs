using ISPSN.Domain.Enums;

namespace ISPSN.Application.Listings;

public sealed record CreateListingInput(
    Guid CategoryId,
    string PartNumber,
    string Manufacturer,
    PartCondition Condition,
    int Quantity,
    RequestType AllowedRequestType,
    string? Description);

public sealed record MyListingItem(
    Guid Id,
    Guid PhotoId,
    string PartNumber,
    string Manufacturer,
    string CategoryPath,
    PartCondition Condition,
    int Quantity,
    int AvailableQuantity,
    RequestType AllowedRequestType,
    DateTimeOffset CreatedAt);

public sealed record PhotoContent(byte[] Data, string ContentType);
