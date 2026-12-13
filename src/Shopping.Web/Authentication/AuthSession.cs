namespace Shopping.Web.Authentication;

public sealed record AuthSession(
    string UserName,
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt);
