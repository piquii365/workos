using WorkOS.Core.Auth.Interfaces;

namespace WorkOS.Core.Auth.Logic;

public sealed class SessionEvents : ISessionEvents
{
    public event EventHandler? Expired;
    public void RaiseExpired() => Expired?.Invoke(this, EventArgs.Empty);
}
