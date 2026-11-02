namespace FaraBank.NETClient.Library.Configs;

public record ApiConfig(string ClientID, string BaseUrl = "", string Language = AcceptLanguageHeader.Default);