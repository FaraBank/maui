namespace FaraBank.NETClient.Application.Modules.Authenticate;

public record AuthConfig(string ClientID, string PostLoginRedirectUriSuffix, string PostLogoutRedirectUriSuffix, string Scopes, string RealmUrl = BuildConfig.AuthRealmUrl);