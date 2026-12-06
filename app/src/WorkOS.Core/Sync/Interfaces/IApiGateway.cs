using WorkOS.Core.Auth.Dto;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Sync.Dto;

namespace WorkOS.Core.Sync.Interfaces;

/// <summary>The remote API, implemented with HttpClient in Data.</summary>
public interface IApiGateway
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default);
    Task PushAsync(SyncBatchDto batch, CancellationToken ct = default);
    Task<SyncPullResponseDto> PullAsync(long? cursor, CancellationToken ct = default);
    Task UploadAudioAsync(Guid captureId, string filePath, CancellationToken ct = default);
    Task ConfirmCaptureAsync(Guid captureId, ConfirmCaptureRequestDto request, CancellationToken ct = default);
    Task<ExplainImpactResponseDto> ExplainImpactAsync(string impactJson, CancellationToken ct = default);
}
