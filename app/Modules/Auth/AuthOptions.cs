namespace FaraBank.NETClient.Modules.Auth;

public record AuthOptions(string BaseUrl, string ClientId, string RedirectUri, string Scopes);