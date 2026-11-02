using CommunityToolkit.Maui;
using DrawnUi.Draw;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Application.Core;
using FaraBank.NETClient.Application.Modules.Authenticate;
using FaraBank.NETClient.Application.Modules.Dashboard;
using FaraBank.NETClient.Application.Modules.LocalizedResource;
using FaraBank.NETClient.Application.Pages;
using FaraBank.NETClient.Application.Resources.Strings;
using FaraBank.NETClient.Library.Api;
using FaraBank.NETClient.Library.Configs;
using FaraBank.NETClient.Library.Core;
using FaraBank.NETClient.Library.Database;
using FaraBank.NETClient.Library.Modules.Authenticate;
using FaraBank.NETClient.Library.Modules.BankAccount;
using FaraBank.NETClient.Library.Modules.BankAccount.Form;
using FaraBank.NETClient.Library.Modules.BankEnterprise;
using FaraBank.NETClient.Library.Modules.Currency;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Toolkit.Hosting;

namespace FaraBank.NETClient.Application;

public static class FaraBankProgram
{
	public static MauiApp CreateMauiApp() {
		AppCulture.Apply();
#pragma warning disable CA1416
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseDrawnUi(new DrawnUiStartupSettings())
			.ConfigureSyncfusionToolkit()
			.ConfigureMauiHandlers(handlers => {
#if WINDOWS
				Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper.AppendToMapping("KeyboardAccessibleCollectionView", (handler, view) =>
				{
					handler.PlatformView.SingleSelectionFollowsFocus = false;
				});
#endif
			})
			.ConfigureFonts(fonts => {
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("SegoeUI-Semibold.ttf", "SegoeSemibold");
				fonts.AddFont("FluentSystemIcons-Regular.ttf", FluentUI.FontFamily);
			});
#pragma warning restore CA1416

		builder.Logging.AddProvider(new DeviceLoggerProvider());
#if DEBUG
#pragma warning disable CA1416
		builder.Logging.AddDebug();
		builder.Services.AddLogging(configure => configure.AddDebug());
#endif

		builder.Services.AddSingleton<DashboardViewModel>();
		builder.Services.AddSingleton<AppShellViewModel>();
		builder.Services.AddSingleton<AuthenticateViewModel>();
		builder.Services.AddSingleton<BankAccountFormViewModel>();

		builder.Services.AddTransient<DashboardPage>();
		builder.Services.AddTransient<AuthenticatePage>();
		builder.Services.AddTransient<ProcessingPage>();
		builder.Services.AddTransient<BankAccountFormPage>();
		builder.Services.AddTransient<BankEnterprisePickerPage>();

		builder.Services.AddTransient<AuthHandler>();

		builder.Services.AddSingleton<IAuthContract, AuthService>();
		builder.Services.AddSingleton<IAppNavigator, ShellNavigator>();
		builder.Services.AddSingleton<ILocalizedResourceContract, LocalizedResourceService>();
		builder.Services.AddDbContextFactory<AppDbContext>(options => {
			var path = Path.Combine(FileSystem.AppDataDirectory, "fb.db");
			options.UseSqlite($"Data Source={path};Default Timeout=5");
		});
		builder.Services.AddSingleton<IBankAccountContract, BankAccountService>();
#if UITEST
		builder.Services.AddSingleton<IBankEnterpriseContract, Modules.BankEnterprise.UiTestBankEnterpriseService>();
#else
		builder.Services.AddSingleton<IBankEnterpriseContract, BankEnterpriseService>();
#endif
		builder.Services.AddSingleton<ICurrencyContract, CurrencyService>();

		using var stream = FileSystem.OpenAppPackageFileAsync($"settings/{BuildConfig.Platform}/appsettings.{BuildConfig.Platform}.{BuildConfig.Environment}.json").GetAwaiter().GetResult();
		builder.Configuration.AddJsonStream(stream);
		builder.Services.AddSingleton(builder.Configuration.GetSection("Auth").Get<AuthConfig>() ?? throw new InvalidOperationException("Auth section returns empty configuration"));
		var apiConfig = builder.Configuration.GetSection("Api").Get<ApiConfig>() ?? throw new InvalidOperationException("Api section returns empty configuration");
		if (string.IsNullOrWhiteSpace(apiConfig.BaseUrl)) {
			apiConfig = apiConfig with { BaseUrl = BuildConfig.ApiUrl };
		}

		builder.Services.AddSingleton(apiConfig);
		builder.Services.AddHttpClient(nameof(Client)).AddHttpMessageHandler<AuthHandler>().AddTypedClient<Client>(http => new Client(apiConfig.BaseUrl, http) {
			AcceptLanguage = apiConfig.Language,
		});
		builder.Services.AddTransient<IVersion1PublicClient>(sp => sp.GetRequiredService<Client>());

		var app = builder.Build();
		using var context = app.Services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext();
		DatabaseSchema.MigrateAsync(context).GetAwaiter().GetResult();
		return app;
#pragma warning restore CA1416
	}
}