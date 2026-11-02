using FaraBank.NETClient.Library.Api;
using FaraBank.NETClient.Library.Configs;
using System.Text;

namespace FaraBank.Api.Version1Public;

public partial class Client : IVersion1PublicClient
{
	public string AcceptLanguage { get; set; } = AcceptLanguageHeader.Default;

	partial void PrepareRequest(HttpClient client, HttpRequestMessage request, string url) =>
		AcceptLanguageHeader.Apply(request, AcceptLanguage);

	partial void PrepareRequest(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder) =>
		AcceptLanguageHeader.Apply(request, AcceptLanguage);
}