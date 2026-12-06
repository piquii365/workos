namespace WorkOS.Core.Auth.Interfaces;

public interface ITokenStore
{
    Task<string?> GetAsync();
    Task SetAsync(string token);
    void Clear();
}
