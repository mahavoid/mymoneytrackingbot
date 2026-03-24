using System.Net;

namespace MyMoneyTrackingBot.Bot.Tests.ApiClient;

public sealed partial class HttpApiClientTests
{
    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public HttpResponseMessage NextResponse { get; set; } = new(HttpStatusCode.OK);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            this.LastRequest = request;
            return Task.FromResult(this.NextResponse);
        }
    }
}
