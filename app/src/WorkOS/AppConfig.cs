namespace WorkOS;

/// <summary>
/// Where the API lives. Must end with "/". Debug points at the Android emulator's view of your PC
/// (10.0.2.2) or localhost on Windows; set the release URL before publishing.
/// </summary>
public static class AppConfig
{
#if DEBUG
#if ANDROID
    public const string ApiBaseUrl = "http://10.0.2.2:8000/api/";
#else
    public const string ApiBaseUrl = "http://localhost:8000/api/";
#endif
#else
    public const string ApiBaseUrl = "https://workos.example.com/api/";   // TODO: your production API
#endif
}
