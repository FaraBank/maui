using CommunityToolkit.Maui;
using DrawnUi.Draw;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using FaraBank.NETClient.Database;
using FaraBank.NETClient.Modules.Authenticate;
using FaraBank.NETClient.Modules.BankAccount;
using FaraBank.NETClient.Modules.BankAccount.Form;
using FaraBank.NETClient.Modules.BankEnterprise;
using FaraBank.NETClient.Modules.Dashboard;
using FaraBank.NETClient.Modules.LocalizedResource;
using FaraBank.NETClient.Pages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Toolkit.Hosting;

namespace FaraBank.NETClient;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp() {
#pragma warning disable CA1416
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseDrawnUi()
			.ConfigureSyncfusionToolkit()
			.ConfigureMauiHandlers(handlers => {
#if WINDOWS
				Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper.AppendToMapping("KeyboardAccessibleCollectionView", (handler, view) =>
				{
					handler.PlatformView.SingleSelectionFollowsFocus = false;
				});

				Microsoft.Maui.Handlers.ContentViewHandler.Mapper.AppendToMapping(nameof(Pages.Controls.CategoryChart), (handler, view) =>
				{
					if (view is Pages.Controls.CategoryChart && handler.PlatformView is Microsoft.Maui.Platform.ContentPanel contentPanel)
					{
						contentPanel.IsTabStop = true;
					}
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
		builder.Services.AddSingleton<ILocalizedResourceContract, LocalizedResourceService>();
		builder.Services.AddDbContextFactory<AppDbContext>(options => {
			var path = Path.Combine(FileSystem.AppDataDirectory, "fb.db");
			options.UseSqlite($"Data Source={path};Default Timeout=5");
		});
		builder.Services.AddSingleton<IBankAccountContract, BankAccountService>();
		builder.Services.AddSingleton<IBankEnterpriseContract, BankEnterpriseService>();

		var platformConfig =
#if ANDROID
			"appsettings.android.json";
#elif IOS
			"appsettings.ios.json";
#else
			"appsettings.json";
#endif
		using var stream = FileSystem.OpenAppPackageFileAsync(platformConfig).GetAwaiter().GetResult();
		builder.Configuration.AddJsonStream(stream);
		builder.Services.AddSingleton(builder.Configuration.GetSection("Auth").Get<AuthConfig>() ?? throw new InvalidOperationException("Auth section returns empty configuration"));
		var apiConfig = builder.Configuration.GetSection("Api").Get<ApiConfig>() ?? throw new InvalidOperationException("Api section returns empty configuration");
		builder.Services.AddSingleton(apiConfig);
		builder.Services.AddHttpClient(nameof(Client)).AddHttpMessageHandler<AuthHandler>().AddTypedClient<Client>(http => new Client(apiConfig.BaseUrl, http));

		return builder.Build();
#pragma warning restore CA1416
	}
}