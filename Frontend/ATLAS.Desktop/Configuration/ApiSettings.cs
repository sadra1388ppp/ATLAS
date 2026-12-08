namespace ATLAS.Desktop.Configuration;

public static class ApiSettings
{
    private static readonly Uri DefaultBaseAddress =
        new("http://127.0.0.1:5078/");

    public static Uri GetBaseAddress()
    {
        var configuredAddress =
            Environment.GetEnvironmentVariable("ATLAS_API_BASE_URL");

        if (Uri.TryCreate(
                configuredAddress,
                UriKind.Absolute,
                out var address) &&
            (address.Scheme == Uri.UriSchemeHttp ||
             address.Scheme == Uri.UriSchemeHttps))
        {
            return address;
        }

        return DefaultBaseAddress;
    }
}
