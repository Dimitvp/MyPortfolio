using System.Threading;
using System.Threading.Tasks;

namespace Portfolio.Web.Contact
{
    public interface IHumanVerifier
    {
        Task<HumanVerificationResult> VerifyAsync(string token, string visitorIp, CancellationToken cancellationToken);
    }
}
