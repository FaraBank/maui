namespace FaraBank.NETClient.Modules.Auth;

public record AuthConfig(string ClientID, string PostLoginRedirectUri, string Scopes, string PostLogoutRedirectUri, string RealmUrl = BuildConfig.AuthRealmUrl);