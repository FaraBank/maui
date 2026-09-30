namespace FaraBank.NETClient.Modules.Auth;

public record AuthOptions(string Authority, string ClientId, string RedirectUri, string Scopes);