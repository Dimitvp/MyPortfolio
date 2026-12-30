using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Portfolio.Web.Tests.Contact
{
    internal sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpResponseMessage> _respond;

        public StubHttpMessageHandler(Func<HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        public string LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return _respond();
        }
    }
}
