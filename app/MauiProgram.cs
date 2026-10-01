using CommunityToolkit.Maui;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Modules.Auth;
using FaraBank.NETClient.Pages;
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

#if DEBUG
#pragma warning disable CA1416
		builder.Logging.AddDebug();
		builder.Services.AddLogging(configure => configure.AddDebug());
#endif

		builder.Services.AddSingleton<AuthViewModel>();
		builder.Services.AddSingleton<IAuthContract, AuthService>();
		builder.Services.AddTransient<AuthPage>();

		using var stream = FileSystem.OpenAppPackageFileAsync("appsettings.json")
			.GetAwaiter()
			.GetResult();

		builder.Configuration.AddJsonStream(stream);
		builder.Services.AddSingleton(builder.Configuration.GetSection("Auth").Get<AuthConfig>()!);
		builder.Services.AddSingleton(builder.Configuration.GetSection("Api").Get<ApiConfig>()!);

		return builder.Build();
#pragma warning restore CA1416
	}
}