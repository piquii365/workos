namespace WorkOS.Core.Auth.Interfaces;

/// <summary>Raised when the server rejects our token, so the app can send the user back to sign-in.</summary>
public interface ISessionEvents
{
    event EventHandler? Expired;
    void RaiseExpired();
}
