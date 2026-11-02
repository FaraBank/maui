using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Application.Core;
using FaraBank.NETClient.Library.Configs;
using FaraBank.NETClient.Library.Modules;
using FaraBank.NETClient.Library.Modules.Authenticate;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FaraBank.NETClient.Application.Modules.Authenticate;

public class AuthService(AuthConfig authConfig, ApiConfig apiConfig) : IAuthContract, IDisposable
{
	private readonly SemaphoreSlim refreshLock = new(1, 1);

	private bool disposed;

	public event EventHandler? SessionChanged;

	public StoredTokens? StoredToken { get; private set; }

	public LoggedInUser? UserDetails { get; private set; }

	async Task<AuthStates> IAuthContract.StateAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			ClearTokensCache();
			return AuthStates.UnauthenticatedInstance;
		}

		var detailsJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Details));
		if (string.IsNullOrWhiteSpace(detailsJson)) {
			ClearTokensCache();
			return AuthStates.UnauthenticatedInstance;
		}

		var options = new JsonSerializerOptions {
			UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
		};

		this.StoredToken = JsonSerializer.Deserialize<StoredTokens>(tokensJson, options) ?? throw new InvalidOperationException($"Unable to parse below json as {nameof(StoredToken)} class: \n{tokensJson}");
		this.UserDetails = JsonSerializer.Deserialize<LoggedInUser>(detailsJson, options) ?? throw new InvalidOperationException($"Unable to parse below json as {nameof(UserDetails)} class: \n{detailsJson}");

		if (AuthUtility.IsJwtExpired(this.StoredToken.RefreshTokenExpiration, TimeSpan.Zero)) {
			ClearTokensCache();
			return AuthStates.UnauthenticatedInstance;
		}

		return new AuthStates.Authenticated(StoredToken!, UserDetails!);
	}

	async Task IAuthContract.LogoutAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			this.DeleteTokens();
			this.NotifySessionChanged();
			return;
		}

		var authTokens = JsonSerializer.Deserialize<StoredTokens>(tokensJson);
		if (authTokens == null) {
			this.DeleteTokens();
			this.NotifySessionChanged();
			return;
		}

		var logoutUrl =
			$"{authConfig.RealmUrl}/protocol/openid-connect/logout" +
			$"?client_id={Uri.EscapeDataString(authConfig.ClientID)}" +
			$"&id_token_hint={Uri.EscapeDataString(authTokens.IssuedTokens.IdToken)}" +
			$"&post_logout_redirect_uri={Uri.EscapeDataString(BuildConfig.Schema + authConfig.PostLogoutRedirectUriSuffix)}";

		await Launcher.Default.OpenAsync(logoutUrl);

		// Logout completed
		this.DeleteTokens();
		this.NotifySessionChanged();
	}

	async Task IAuthContract.LoginAsync(CancellationToken cancellationToken) {
		try {
			await LoginInternalAsync(cancellationToken);
		} catch (TaskCanceledException e) {
			Console.WriteLine(e);
		}
	}

	async Task<T> IAuthContract.Call<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken) {
		if (this.StoredToken is null) {
			await this.RedirectToLoginAsync();
			throw new InvalidOperationException("User is not authenticated.");
		}

		if (!await this.TryRefreshAsync(rejectedAccessToken: null, cancellationToken)) {
			await this.RedirectToLoginAsync();
			throw new InvalidOperationException("Authentication token could not be refreshed.");
		}

		var accessToken = this.StoredToken?.IssuedTokens.AccessToken ?? throw new InvalidOperationException("User is not authenticated.");
		try {
			return await action(cancellationToken);
		} catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.Unauthorized) {
			if (!await this.TryRefreshAsync(rejectedAccessToken: accessToken, cancellationToken)) {
				await this.RedirectToLoginAsync();
				throw;
			}

			return await action(cancellationToken);
		}
	}

	public void Dispose() {
		this.Dispose(true);
		GC.SuppressFinalize(this);
	}

	protected virtual void Dispose(bool disposing) {
		if (this.disposed) {
			return;
		}

		if (disposing) {
			this.refreshLock.Dispose();
		}

		this.disposed = true;
	}

	private void ClearTokensCache() {
		this.StoredToken = null;
		this.UserDetails = null;
	}

	private async Task<bool> TryRefreshAsync(string? rejectedAccessToken, CancellationToken cancellationToken = default) {
		await this.refreshLock.WaitAsync(cancellationToken);
		try {
			var tokens = this.StoredToken;
			if (tokens is null) {
				return false;
			}

			var refreshRequired = rejectedAccessToken is null
				? AuthUtility.IsJwtExpired(tokens.AccessTokenExpiration, AuthUtility.AccessTokenRefreshSkew)
				: tokens.IssuedTokens.AccessToken == rejectedAccessToken;
			if (!refreshRequired) {
				return true;
			}

			if (string.IsNullOrWhiteSpace(tokens.IssuedTokens.RefreshToken) || AuthUtility.IsJwtExpired(tokens.RefreshTokenExpiration, TimeSpan.Zero)) {
				return false;
			}

			using var http = new HttpClient();
			var refreshed = AuthUtility.ApplyRefresh(
				await AuthTokenRefresh.RequestAsync(http, authConfig.RealmUrl, authConfig.ClientID, tokens.IssuedTokens.RefreshToken, cancellationToken),
				tokens.IssuedTokens);
			if (refreshed is null) {
				return false;
			}

			this.StoredToken = StoredTokens.From(refreshed);
			await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), JsonSerializer.Serialize(StoredToken));
			return true;
		} finally {
			this.refreshLock.Release();
		}
	}

	private Task RedirectToLoginAsync() {
		this.DeleteTokens();
		this.NotifySessionChanged();
		return Task.CompletedTask;
	}

	private void DeleteTokens() {
		ClearTokensCache();
		SecureStorage.Default.Remove(nameof(SecureStorageKeys.Tokens));
		SecureStorage.Default.Remove(nameof(SecureStorageKeys.Details));
	}

	private async Task LoginInternalAsync(CancellationToken cancellationToken) {
		// 1. Generate PKCE values
		var (codeVerifier, codeChallenge) = AuthUtility.GeneratePkceCodeChallenge();
		AuthUtility.EnsureRealmUrl(authConfig.RealmUrl);

		// 2. Build authorization URL
		var authorizationUrl =
			$"{authConfig.RealmUrl}/protocol/openid-connect/auth" +
			$"?client_id={Uri.EscapeDataString(authConfig.ClientID)}" +
			"&response_type=code" +
			$"&redirect_uri={Uri.EscapeDataString(BuildConfig.Schema + authConfig.PostLoginRedirectUriSuffix)}" +
			$"&scope={Uri.EscapeDataString(authConfig.Scopes)}" +
			$"&code_challenge={Uri.EscapeDataString(codeChallenge)}" +
			"&code_challenge_method=S256";

		// 3. Open browser and wait for redirect
		var result = await WebAuthenticator.Default.AuthenticateAsync(
			new Uri(authorizationUrl),
			new Uri(BuildConfig.Schema + authConfig.PostLoginRedirectUriSuffix),
			cancellationToken: cancellationToken
		);

		// 4. Get authorization code from redirect
		if (!result.Properties.TryGetValue("code", out var code)) {
			throw new InvalidOperationException("Authorization code was not returned.");
		}

		// 5. Exchange code + PKCE verifier for tokens
		using var http = new HttpClient();

		var tokenUrl = $"{authConfig.RealmUrl}/protocol/openid-connect/token";

		var tokenResponse = await http.PostAsync(
			tokenUrl,
			new FormUrlEncodedContent(new Dictionary<string, string> {
				["grant_type"] = "authorization_code",
				["client_id"] = authConfig.ClientID,
				["code"] = code,
				["redirect_uri"] = BuildConfig.Schema + authConfig.PostLoginRedirectUriSuffix,
				["code_verifier"] = codeVerifier,
			}),
			cancellationToken
		);

		tokenResponse.EnsureSuccessStatusCode();

		var tokenJson = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);

		var authTokens = System.Text.Json.JsonSerializer.Deserialize<IssuedTokens>(tokenJson) ?? throw new InvalidOperationException();
		this.StoredToken = StoredTokens.From(authTokens);

		tokenJson = System.Text.Json.JsonSerializer.Serialize(StoredToken);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), tokenJson);

		var client = new Client(apiConfig.BaseUrl, http) {
			AcceptLanguage = apiConfig.Language,
		};
		http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authTokens.AccessToken);
		var userDetails = await client.ProfileAsync(apiConfig.ClientID, cancellationToken);
		var userJson = System.Text.Json.JsonSerializer.Serialize(userDetails);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Details), userJson);
		this.NotifySessionChanged();
	}

	private void NotifySessionChanged() => SessionChanged?.Invoke(this, EventArgs.Empty);
}