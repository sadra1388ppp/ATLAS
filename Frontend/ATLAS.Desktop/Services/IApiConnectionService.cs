namespace ATLAS.Desktop.Services;

public interface IApiConnectionService
{
    Task<bool> IsApiAliveAsync(
        CancellationToken cancellationToken = default);
}
