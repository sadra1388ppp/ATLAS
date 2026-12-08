namespace ATLAS.Api.Contracts.Responses;

public sealed record SystemInfoResponse(
    string ApplicationName,
    string ApiVersion);
