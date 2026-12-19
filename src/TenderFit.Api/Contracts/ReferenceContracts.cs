namespace TenderFit.Api.Contracts;

/// <summary>Defaults for the profile screen.</summary>
public sealed record ReferenceDefaultsDto(string Category, string Currency);

/// <summary><c>GET /api/reference</c>: options for the profile screen.</summary>
public sealed record ReferenceResponse(
    IReadOnlyList<CategoryRefDto> Categories,
    IReadOnlyList<RegionRefDto> Regions,
    ReferenceDefaultsDto Defaults);
