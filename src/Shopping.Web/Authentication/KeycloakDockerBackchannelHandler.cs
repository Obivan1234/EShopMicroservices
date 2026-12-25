namespace Shopping.Web.Authentication;

public sealed class KeycloakDockerBackchannelHandler
    : DelegatingHandler
{
    public KeycloakDockerBackchannelHandler()
        : base(new HttpClientHandler())
    {
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.RequestUri is { } uri &&
            uri.Host.Equals(
                "localhost",
                StringComparison.OrdinalIgnoreCase) &&
            uri.Port == 8085)
        {
            request.RequestUri = new UriBuilder(uri)
            {
                Host = "keycloak",
                Port = 8080
            }.Uri;
        }

        return base.SendAsync(request, cancellationToken);
    }
}