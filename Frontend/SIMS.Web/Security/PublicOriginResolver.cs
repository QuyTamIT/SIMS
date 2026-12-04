using System.Net;
using SIMS.Application.Notifications;

namespace SIMS.Web.Security;

internal static class PublicOriginResolver
{
    internal static string Resolve(HttpRequest request, EmailOptions options, IHostEnvironment environment)
    {
        if (!string.IsNullOrWhiteSpace(options.PublicBaseUrl))
        {
            if (!Uri.TryCreate(options.PublicBaseUrl.Trim(), UriKind.Absolute, out var configured) ||
                configured.UserInfo.Length != 0 || configured.Query.Length != 0 || configured.Fragment.Length != 0 ||
                (configured.Scheme != Uri.UriSchemeHttps &&
                 !(environment.IsDevelopment() && configured.Scheme == Uri.UriSchemeHttp && configured.IsLoopback)))
                return "";
            return configured.GetLeftPart(UriPartial.Path).TrimEnd('/');
        }

        if (!environment.IsDevelopment() || !request.Host.HasValue)
            return "";

        var host = request.Host.Host.Trim('[', ']');
        var isLoopback = host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                         (IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip));

        if (!isLoopback)
            return "";

        return $"{request.Scheme}://{request.Host.ToUriComponent()}{request.PathBase.ToUriComponent()}".TrimEnd('/');
    }
}
