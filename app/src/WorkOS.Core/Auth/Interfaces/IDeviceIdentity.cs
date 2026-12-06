namespace WorkOS.Core.Auth.Interfaces;

public interface IDeviceIdentity      // not IDeviceInfo: MAUI already has a type with that name
{
    string DeviceName { get; }
}
