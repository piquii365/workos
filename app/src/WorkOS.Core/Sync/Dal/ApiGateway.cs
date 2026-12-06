using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using WorkOS.Core.Auth.Dto;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Shared.Dto;
using WorkOS.Core.Sync.Dto;
using WorkOS.Core.Sync.Interfaces;

namespace WorkOS.Core.Sync.Dal;

/// <summary>
/// The Laravel API over HttpClient. Network failures become <see cref="OfflineException"/> and server errors
/// become <see cref="ApiException"/>, so Business never sees HTTP types. (The guide turned 500s into "offline".)
/// </summary>
public class ApiGateway(HttpClient http) : IApiGateway
{
    private static readonly JsonSerializerOptions J = ContractJson.Api;

    public Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default) =>
        Send(ct => http.PostAsJsonAsync("auth/token", request, J, ct), Read<LoginResponseDto>, ct);

    public Task PushAsync(SyncBatchDto batch, CancellationToken ct = default) =>
        Send(ct => http.PostAsJsonAsync("sync", batch, J, ct), ct);

    public Task<SyncPullResponseDto> PullAsync(long? cursor, CancellationToken ct = default) =>
        Send(ct => http.GetAsync(cursor is { } c ? $"sync?cursor={c}" : "sync", ct), Read<SyncPullResponseDto>, ct);

    public Task UploadAudioAsync(Guid captureId, string filePath, CancellationToken ct = default) =>
        Send(async ct =>
        {
            await using var stream = File.OpenRead(filePath);
            using var form = new MultipartFormDataContent { { new StreamContent(stream), "audio", Path.GetFileName(filePath) } };
            return await http.PostAsync($"captures/{captureId}/audio", form, ct);
        }, ct);

    public Task ConfirmCaptureAsync(Guid captureId, ConfirmCaptureRequestDto request, CancellationToken ct = default) =>
        Send(ct => http.PostAsJsonAsync($"captures/{captureId}/confirm", request, J, ct), ct);

    public Task<ExplainImpactResponseDto> ExplainImpactAsync(string impactJson, CancellationToken ct = default) =>
        Send(ct => http.PostAsync("ai/explain-impact", new StringContent(impactJson, System.Text.Encoding.UTF8, "application/json"), ct),
             Read<ExplainImpactResponseDto>, ct);

    private static async Task<T> Read<T>(HttpResponseMessage res, CancellationToken ct) =>
        await res.Content.ReadFromJsonAsync<T>(J, ct) ?? throw new ApiException((int)res.StatusCode, "The server sent an empty answer.");

    private static Task<bool> Send(Func<CancellationToken, Task<HttpResponseMessage>> call, CancellationToken ct) =>
        Send(call, (_, _) => Task.FromResult(true), ct);

    private static async Task<T> Send<T>(Func<CancellationToken, Task<HttpResponseMessage>> call,
                                         Func<HttpResponseMessage, CancellationToken, Task<T>> read, CancellationToken ct)
    {
        HttpResponseMessage res;
        try { res = await call(ct); }
        catch (HttpRequestException ex) { throw new OfflineException("Can't reach the server.", ex); }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested) { throw new OfflineException("The server took too long.", ex); }

        using (res)
        {
            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync(ct);
                throw new ApiException((int)res.StatusCode, $"The server said {(int)res.StatusCode}: {Truncate(body)}");
            }
            return await read(res, ct);
        }
    }

    private static string Truncate(string s) => s.Length <= 300 ? s : s[..300] + "…";
}

/// <summary>Adds the bearer token, and signs the user out when the server rejects it.</summary>
public class AuthHandler(ITokenStore tokens, ISessionEvents session) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (await tokens.GetAsync() is { Length: > 0 } token)
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.ParseAdd("application/json");

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && request.RequestUri?.AbsolutePath.EndsWith("/auth/token", StringComparison.Ordinal) != true)
        {
            tokens.Clear();
            session.RaiseExpired();
        }
        return response;
    }
}
