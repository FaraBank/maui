namespace FaraBank.NETClient.Configs;

public record ApiConfig(string ClientID, string BaseUrl = BuildConfig.ApiUrl);