namespace FaraBank.NETClient.Modules.Auth;

public record AuthConfig(string BaseUrl, string ClientId, string PostLoginRedirectUri, string Scopes, string PostLogoutRedirectUri);