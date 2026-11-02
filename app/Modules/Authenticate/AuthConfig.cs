namespace FaraBank.NETClient.Application.Modules.Authenticate;

public record AuthConfig(string ClientID, string PostLoginRedirectUriSuffix, string Scopes, string PostLogoutRedirectUriSuffix, string RealmUrl = BuildConfig.AuthRealmUrl);