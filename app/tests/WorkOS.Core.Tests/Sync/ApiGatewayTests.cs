using System.Net;
using NSubstitute;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Sync.Dal;
using WorkOS.Core.Sync.Dto;
using WorkOS.Core.Sync.Interfaces;

namespace WorkOS.Core.Tests.Sync;

public class ApiGatewayTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;
            if (request.Content is not null) LastBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return await respond(request);
        }
    }

    private static (ApiGateway Api, StubHandler Stub) Make(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond,
        ITokenStore? tokens = null, ISessionEvents? session = null)
    {
        var stub = new StubHandler(respond);
        tokens ??= Substitute.For<ITokenStore>();
        var auth = new AuthHandler(tokens, session ?? Substitute.For<ISessionEvents>()) { InnerHandler = stub };
        return (new ApiGateway(new HttpClient(auth) { BaseAddress = new Uri("https://api.test/api/") }), stub);
    }

    private static Task<HttpResponseMessage> Json(string json, HttpStatusCode code = HttpStatusCode.OK) =>
        Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") });

    [Fact]
    public async Task Push_sends_snake_case_json_with_the_bearer_token()
    {
        var tokens = Substitute.For<ITokenStore>();
        tokens.GetAsync().Returns("abc");
        var (api, stub) = Make(_ => Json("{}"), tokens);

        await api.PushAsync(new SyncBatchDto());

        stub.Last!.RequestUri!.ToString().Should().Be("https://api.test/api/sync");
        stub.Last.Headers.Authorization!.ToString().Should().Be("Bearer abc");
        stub.LastBody.Should().Contain("\"time_entries\":[]");
    }

    [Fact]
    public async Task Pull_passes_the_cursor()
    {
        var (api, stub) = Make(_ => Json("""{"cursor":12}"""));
        (await api.PullAsync(11)).Cursor.Should().Be(12);
        stub.Last!.RequestUri!.Query.Should().Be("?cursor=11");
    }

    [Fact]
    public async Task A_network_failure_is_offline()
    {
        var (api, _) = Make(_ => throw new HttpRequestException("no route"));
        await FluentActions.Awaiting(() => api.PullAsync(null)).Should().ThrowAsync<OfflineException>();
    }

    [Fact]
    public async Task A_server_error_is_an_api_error_not_offline()
    {
        var (api, _) = Make(_ => Json("""{"message":"boom"}""", HttpStatusCode.InternalServerError));
        (await FluentActions.Awaiting(() => api.PullAsync(null)).Should().ThrowAsync<ApiException>())
            .Which.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task A_rejected_token_signs_the_user_out()
    {
        var tokens = Substitute.For<ITokenStore>();
        tokens.GetAsync().Returns("old");
        var session = Substitute.For<ISessionEvents>();
        var (api, _) = Make(_ => Json("{}", HttpStatusCode.Unauthorized), tokens, session);

        await FluentActions.Awaiting(() => api.PullAsync(null)).Should().ThrowAsync<ApiException>();

        tokens.Received().Clear();
        session.Received().RaiseExpired();
    }

    [Fact]
    public async Task Wrong_password_does_not_count_as_an_expired_session()
    {
        var session = Substitute.For<ISessionEvents>();
        var (api, _) = Make(_ => Json("{}", HttpStatusCode.Unauthorized), session: session);
        await FluentActions.Awaiting(() => api.LoginAsync(new("a@b.c", "x", "phone"))).Should().ThrowAsync<ApiException>();
        session.DidNotReceive().RaiseExpired();
    }
}
