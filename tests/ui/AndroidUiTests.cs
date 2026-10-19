using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Enums;
using OpenQA.Selenium.Appium.Service;
using OpenQA.Selenium.Support.UI;

namespace FaraBank.NETClient.UITests;

[NonParallelizable]
[Category("UI")]
public sealed class AndroidUiTests
{
	private const string ValidIban = "IR82 0540 1026 8002 0817 9090 02";

	private const string AppPackage = "no1.farabank.net";

	private static AppiumLocalService? service;

	private static string? deviceSerial;

	private AndroidDriver? driver;

	[OneTimeSetUp]
	public void StartAppium() {
		var sdk = FindSdk();
		var jdk = FindJdk();
		var apk = FindApk();
		deviceSerial = sdk is null ? null : FindEmulator(sdk);
		if (sdk is null || jdk is null || apk is null || deviceSerial is null) {
			Assert.Ignore("UI tests need a running Android emulator, the Android SDK, a JDK, and a signed android-x64 debug apk.");
		}

		Environment.SetEnvironmentVariable("ANDROID_HOME", sdk);
		Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", sdk);
		Environment.SetEnvironmentVariable("JAVA_HOME", jdk);
		service = new AppiumServiceBuilder().WithIPAddress("127.0.0.1").UsingPort(4723).Build();
		if (!service.IsRunning) {
			service.Start();
		}
	}

	[OneTimeTearDown]
	public void StopAppium() {
		if (service is { IsRunning: true }) {
			service.Dispose();
		}
	}

	[TearDown]
	public void Quit() {
		driver?.Quit();
		driver?.Dispose();
		driver = null;
	}

	[Test]
	public void SignedOutSessionShowsLogin() {
		Launch("signed-out");

		WaitForId("LoginButton");
		Assert.That(Count("AddBankAccount"), Is.Zero);
	}

	[Test]
	public void SignedInSessionShowsTheDashboard() {
		Launch("signed-in");

		WaitForId("AddBankAccount");
		Assert.That(Count("LoginButton"), Is.Zero);
	}

	[Test]
	public void IbanBlurShowsAndClearsTheFieldError() {
		Launch("signed-in");
		OpenForm();

		BlurIban();
		WaitForText("IBAN needed");

		TypeIban("not-an-iban");
		BlurIban();
		WaitForText("XX1234-5678-9012-3456-7890-1234");
		Assert.That(CountText("IBAN needed"), Is.Zero);

		ReplaceIban(ValidIban);
		BlurIban();
		Assert.That(CountText("IBAN needed"), Is.Zero);
		Assert.That(CountText("XX1234-5678-9012-3456-7890-1234"), Is.Zero);
	}

	[Test]
	public void BalanceTypingFormatsAndKeepsTheCaret() {
		Launch("signed-in");
		OpenForm();
		OpenOptionalDetails();
		var balance = WaitForId("Balance");
		balance.Click();
		balance.SendKeys("1234");

		WaitUntilBalance("1,234", "5");
		balance.Click();
		Key(21);
		Key(21);
		Key(12);

		WaitUntilBalance("12,534", "4");
	}

	[Test]
	public void SubmitStaysOnTheFormWhenTheIbanIsRejected() {
		Launch("signed-in");
		OpenForm();
		WaitForId("BankLayout").Click();
		var search = WaitForId("BankSearch");
		search.Click();
		search.SendKeys("mel");
		WaitForText("Mellat");
		driver!.FindElement(By.XPath("//*[@text='Mellat']")).Click();

		Assert.That(WaitForId("Bank").Text, Does.Contain("Mellat"));
		OpenOptionalDetails();
		var balance = WaitForId("Balance");
		balance.Click();
		balance.SendKeys("1234");
		WaitUntilBalance("1,234", "5");

		TypeIban("not-an-iban");
		BlurIban();
		WaitForText("XX1234-5678-9012-3456-7890-1234");
		HideKeyboard();
		Reveal("Submit");
		WaitForId("Submit").Click();

		WaitForId("Submit");
		Reveal("Bank");
		Assert.That(WaitForId("Bank").Text, Does.Contain("Mellat"));
		Reveal("Iban");
		Assert.That(CountText("XX1234-5678-9012-3456-7890-1234") + CountText("Enter a supported IBAN."), Is.GreaterThan(0));
	}

	private void Launch(string mode) {
		var apk = FindApk() ?? throw new InvalidOperationException("Signed apk was not found.");
		var options = new AppiumOptions {
			AutomationName = AutomationName.AndroidUIAutomator2,
			PlatformName = "Android",
			DeviceName = "Android Emulator",
		};
		options.App = apk;
		options.AddAdditionalAppiumOption("udid", deviceSerial);
		options.AddAdditionalAppiumOption("systemPort", 18100);
		options.AddAdditionalAppiumOption("optionalIntentArguments", $"--es uiTest {mode}");
		options.AddAdditionalAppiumOption("autoGrantPermissions", true);
		options.AddAdditionalAppiumOption("enforceAppInstall", true);
		options.AddAdditionalAppiumOption("appWaitActivity", "*");
		options.AddAdditionalAppiumOption("appWaitDuration", 60000);
		options.AddAdditionalAppiumOption("uiautomator2ServerInstallTimeout", 120000);
		options.AddAdditionalAppiumOption("adbExecTimeout", 120000);
		driver = new AndroidDriver(service!.ServiceUrl, options, TimeSpan.FromMinutes(3));
		driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
	}

	private void OpenForm() => WaitForId("AddBankAccount").Click();

	private static void Key(int code) {
		var sdk = FindSdk() ?? throw new InvalidOperationException("Android SDK was not found.");
		var adb = Path.Combine(sdk, "platform-tools", "adb.exe");
		using var process = Process.Start(new ProcessStartInfo(adb, $"-s {deviceSerial} shell input keyevent {code}") {
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		});
		process?.WaitForExit();
	}

	private void Reveal(string automationId) {
		if (Count(automationId) > 0) {
			return;
		}

		var query = "new UiScrollable(new UiSelector().scrollable(true)).setMaxSearchSwipes(6).scrollIntoView(new UiSelector().resourceId(\""
			+ AppPackage + ":id/" + automationId + "\"))";
		try {
			driver!.FindElement(MobileBy.AndroidUIAutomator(query));
		} catch (WebDriverException) {
		}
	}

	private void TypeIban(string value) {
		HideKeyboard();
		var iban = WaitForId("Iban");
		iban.Click();
		iban.SendKeys(value);
	}

	private void ReplaceIban(string value) {
		HideKeyboard();
		var iban = WaitForId("Iban");
		iban.Click();
		iban.Clear();
		iban.SendKeys(value);
	}

	private void BlurIban() {
		OpenOptionalDetails();
		WaitForId("Iban").Click();
		HideKeyboard();
		Reveal("Name");
		WaitForId("Name").Click();
	}

	private void OpenOptionalDetails() {
		HideKeyboard();
		if (Count("Name") > 0) {
			return;
		}

		Reveal("Name");
		if (Count("Name") > 0) {
			return;
		}

		var header = WaitForId("OptionalDetails");
		header.Click();
		if (Appears("Name")) {
			return;
		}

		Tap(header);
		NewWait().Until(_ => Count("Name") > 0);
	}

	private bool Appears(string automationId) {
		try {
			var wait = new WebDriverWait(driver!, TimeSpan.FromSeconds(3)) {
				PollingInterval = TimeSpan.FromMilliseconds(200),
			};
			wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
			wait.Until(_ => Count(automationId) > 0);
			return true;
		} catch (WebDriverTimeoutException) {
			return false;
		}
	}

	private void Tap(IWebElement element) {
		var location = element.Location;
		var size = element.Size;
		Tap(location.X + (size.Width / 2), location.Y + (size.Height / 2));
	}

	private void Tap(int x, int y) {
		driver!.ExecuteScript("mobile: clickGesture", new Dictionary<string, object> {
			["x"] = x,
			["y"] = y,
		});
	}

	private void WaitUntilBalance(string text, string cursor) {
		var seen = string.Empty;
		try {
			NewWait().Until(d => {
				var balance = d.FindElements(Mark("Balance"));
				var caret = d.FindElements(Mark("BalanceCursor"));
				seen = "balance=" + string.Join(",", balance.Select(element => element.Text))
					+ " caret=" + caret.Count + ":" + string.Join(",", caret.Select(element => element.Text));
				return balance.Count == 1
					&& caret.Count == 1
					&& balance[0].Text.Contains(text, StringComparison.Ordinal)
					&& caret[0].Text == cursor;
			});
		} catch (WebDriverTimeoutException) {
			Assert.Fail(seen);
		}
	}

	private IWebElement WaitForId(string automationId) {
		Reveal(automationId);
		return NewWait().Until(d => d.FindElement(Mark(automationId)));
	}

	private void WaitForText(string text) {
		NewWait().Until(d => d.FindElements(By.XPath($"//*[@text='{text}']")).Count > 0);
	}

	private int Count(string automationId) => driver!.FindElements(Mark(automationId)).Count;

	private static By Mark(string automationId) => By.Id($"{AppPackage}:id/{automationId}");

	private int CountText(string text) => driver!.FindElements(By.XPath($"//*[@text='{text}']")).Count;

	private WebDriverWait NewWait() {
		var wait = new WebDriverWait(driver!, TimeSpan.FromSeconds(30)) {
			PollingInterval = TimeSpan.FromMilliseconds(400),
		};
		wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
		return wait;
	}

	private void HideKeyboard() {
		try {
			driver?.HideKeyboard();
		} catch (WebDriverException) {
		}
	}

	private static string? FindJdk() {
		var candidates = new[] {
			Environment.GetEnvironmentVariable("MAUI_JDK_PATH"),
			@"C:\Program Files\Android\openjdk\jdk-21.0.8",
			@"C:\Program Files\Android\Android Studio\jbr",
			Environment.GetEnvironmentVariable("JAVA_HOME"),
		};
		return candidates.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate) && File.Exists(Path.Combine(candidate, "bin", "java.exe")));
	}

	private static string? FindSdk() {
		var candidates = new[] {
			Environment.GetEnvironmentVariable("ANDROID_HOME"),
			Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"),
			@"C:\Programs\Android\SDK",
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android", "Sdk"),
		};
		return candidates.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate) && File.Exists(Path.Combine(candidate, "platform-tools", "adb.exe")));
	}

	private static string? FindEmulator(string sdk) {
		var adb = Path.Combine(sdk, "platform-tools", "adb.exe");
		using var process = Process.Start(new ProcessStartInfo(adb, "devices") {
			RedirectStandardOutput = true,
			UseShellExecute = false,
		});
		if (process is null) {
			return null;
		}

		var output = process.StandardOutput.ReadToEnd();
		process.WaitForExit();
		var serials = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Select(line => line.Split('\t', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			.Where(parts => parts.Length == 2 && parts[1] == "device" && parts[0].StartsWith("emulator-", StringComparison.Ordinal))
			.Select(parts => parts[0])
			.ToList();
		return serials.FirstOrDefault(serial => serial == "emulator-5554") ?? serials.FirstOrDefault();
	}

	private static string? FindApk() {
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "app", "app.csproj"))) {
			dir = dir.Parent;
		}

		if (dir is null) {
			return null;
		}

		var root = Path.Combine(dir.FullName, "app", "bin", "Debug", "net10.0-android");
		if (!Directory.Exists(root)) {
			return null;
		}

		return Directory.EnumerateFiles(root, "*-Signed.apk", SearchOption.AllDirectories)
			.OrderByDescending(File.GetLastWriteTimeUtc)
			.FirstOrDefault();
	}
}
