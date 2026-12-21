using ISPSN.Domain.Enums;

namespace ISPSN.Application.Search;

public sealed record ListingSearchCriteria(
    string? PartNumber,
    string? Manufacturer,
    Guid? CategoryId,
    PartCondition? Condition,
    string? Text);

public sealed record ListingSearchQuery(
    Guid ExcludeCompanyId,
    string? PartNumber,
    string? Manufacturer,
    IReadOnlyCollection<Guid>? CategoryIds,
    PartCondition? Condition,
    string? Text,
    int MaxResults);

/// <summary>
/// One search result row. It deliberately contains no owner/company fields (FR-08, NFR-02).
/// </summary>
public sealed record ListingSearchItem(
    Guid Id,
    Guid PhotoId,
    string PartNumber,
    string Manufacturer,
    string CategoryPath,
    PartCondition Condition,
    int AvailableQuantity,
    RequestType AllowedRequestType);

/// <summary>
/// The details of a searchable listing. It deliberately contains no owner/company fields (FR-08, NFR-02).
/// </summary>
public sealed record ListingDetailsItem(
    Guid Id,
    Guid PhotoId,
    string PartNumber,
    string Manufacturer,
    string CategoryPath,
    PartCondition Condition,
    int AvailableQuantity,
    RequestType AllowedRequestType,
    string? Description);
