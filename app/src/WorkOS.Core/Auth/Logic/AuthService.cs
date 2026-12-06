using WorkOS.Core.Auth.Dto;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Sync.Interfaces;

namespace WorkOS.Core.Auth.Logic;

public class AuthService(IApiGateway api, ITokenStore tokens, ISyncStore sync, IDeviceIdentity device)
{
    public async Task<bool> IsSignedInAsync() => !string.IsNullOrEmpty(await tokens.GetAsync());

    /// <summary>Returns the user's name. Wrong credentials surface as <see cref="DomainException"/>.</summary>
    public async Task<string> SignInAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            throw new DomainException("Enter your email and password.");
        try
        {
            var res = await api.LoginAsync(new LoginRequestDto(email.Trim(), password, device.DeviceName));
            await tokens.SetAsync(res.Token);
            return res.Name;
        }
        catch (ApiException ex) when (ex.StatusCode is 401 or 422)
        {
            throw new DomainException("That email and password don't match.");
        }
    }

    public async Task SignOutAsync()
    {
        tokens.Clear();
        await sync.ResetAsync();
    }
}
