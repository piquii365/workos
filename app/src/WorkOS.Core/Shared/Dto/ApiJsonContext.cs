using System.Text.Json.Serialization;
using WorkOS.Core.Auth.Dto;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Sync.Dto;

namespace WorkOS.Core.Shared.Dto;

[JsonSerializable(typeof(LoginRequestDto))]
[JsonSerializable(typeof(LoginResponseDto))]
[JsonSerializable(typeof(SyncBatchDto))]
[JsonSerializable(typeof(SyncPullResponseDto))]
[JsonSerializable(typeof(CaptureSuggestionsDto))]
[JsonSerializable(typeof(ConfirmCaptureRequestDto))]
[JsonSerializable(typeof(ExplainImpactResponseDto))]
internal sealed partial class ApiJsonContext : JsonSerializerContext;
