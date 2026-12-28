using Android.App;
using Android.OS;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using Android.Graphics;
using Android.Content;

namespace ReelPocket;

[Activity(Label = "ReelPocket", MainLauncher = true, Exported = true, ConfigurationChanges = Android.Content.PM.ConfigChanges.Orientation | Android.Content.PM.ConfigChanges.ScreenSize)]
public class MainActivity : Activity
{
    WebView? web;
    TextView? status;
    Button? downloadButton;
    string? latestVideoUrl;
    string? latestPageUrl;
    string? logPath;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        RegisterCrashLogging();
        try
        {
            base.OnCreate(savedInstanceState);
            logPath = System.IO.Path.Combine(FilesDir!.AbsolutePath, "reelpocket-crash.log");
            LogInfo("OnCreate started");
            ShowPreviousCrashIfAny();
            Window?.SetStatusBarColor(Color.Rgb(18, 20, 29));
            BuildUi();
            ConfigureWebView();
            LogInfo("Loading Facebook");
            web!.LoadUrl("https://www.facebook.com/");
        }
        catch (Exception ex)
        {
            LogException("OnCreate", ex);
            ShowStartupError(ex);
        }
    }

    void ShowPreviousCrashIfAny()
    {
        var crash = CrashLog.Read();
        if (string.IsNullOrWhiteSpace(crash) || crash == "Log je prázdný.") return;
        new AlertDialog.Builder(this)
            .SetTitle("Předchozí pád ReelPocket")
            .SetMessage("Aplikace při minulém spuštění zaznamenala chybu. Zkopíruj celý log a pošli mi ho.\\n\\n" + crash)
            .SetPositiveButton("Kopírovat celý log", (_, _) =>
            {
                var clipboard = (ClipboardManager?)GetSystemService(ClipboardService);
                if (clipboard is not null) clipboard.PrimaryClip = ClipData.NewPlainText("ReelPocket crash log", crash);
                Toast.MakeText(this, "Celý log zkopírován", ToastLength.Short)?.Show();
            })
            .SetNegativeButton("Zavřít", (_, _) => { })
            .Show();
    }

    void RegisterCrashLogging()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex) LogException("AppDomain.UnhandledException", ex);
            else LogInfo("AppDomain.UnhandledException: " + args.ExceptionObject);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogException("TaskScheduler.UnobservedTaskException", args.Exception);
            args.SetObserved();
        };
    }

    void LogInfo(string message)
    {
        try
        {
            logPath ??= System.IO.Path.Combine(FilesDir!.AbsolutePath, "reelpocket-crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] INFO {message}{System.Environment.NewLine}");
            Android.Util.Log.Info("ReelPocket", message);
        }
        catch { }
    }

    void LogException(string source, Exception ex)
    {
        var message = $"[{DateTime.Now:O}] ERROR {source}{System.Environment.NewLine}{ex}{System.Environment.NewLine}";
        try
        {
            logPath ??= System.IO.Path.Combine(FilesDir!.AbsolutePath, "reelpocket-crash.log");
            File.AppendAllText(logPath, message);
        }
        catch { }
        try { Android.Util.Log.Error("ReelPocket", message); } catch { }
    }

    void ShowStartupError(Exception ex)
    {
        try
        {
            var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
            root.SetPadding(24, 24, 24, 24);
            root.SetBackgroundColor(Color.Rgb(24, 24, 30));
            var heading = new TextView(this) { Text = "ReelPocket se nepodařilo spustit", TextSize = 20 };
            heading.SetTextColor(Color.White);
            var details = new TextView(this) { Text = ex.ToString(), TextSize = 12 };
            details.SetTextColor(Color.Rgb(235, 190, 190));
            var copy = new Button(this) { Text = "Kopírovat chybu" };
            copy.Click += (_, _) =>
            {
                var clipboard = (ClipboardManager?)GetSystemService(ClipboardService);
                if (clipboard is not null) clipboard.PrimaryClip = ClipData.NewPlainText("ReelPocket crash", ex + System.Environment.NewLine + "Log: " + logPath);
                Toast.MakeText(this, "Chyba zkopírována", ToastLength.Short)?.Show();
            };
            root.AddView(heading);
            root.AddView(details, new LinearLayout.LayoutParams(-1, 0, 1));
            root.AddView(copy);
            SetContentView(root);
        }
        catch
        {
            try { Toast.MakeText(this, "ReelPocket spadl při startu. Log: " + logPath, ToastLength.Long)?.Show(); } catch { }
        }
    }

    void BuildUi()
    {
        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
        root.SetBackgroundColor(Color.Rgb(18, 20, 29));
        var bar = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        bar.SetGravity(GravityFlags.CenterVertical);
        bar.SetPadding(12, 8, 12, 8);
        var back = new Button(this) { Text = "‹" };
        back.Click += (_, _) => { if (web?.CanGoBack() == true) web.GoBack(); };
        var home = new Button(this) { Text = "Facebook" };
        home.Click += (_, _) => web?.LoadUrl("https://www.facebook.com/");
        downloadButton = new Button(this) { Text = "Stáhnout video", Enabled = false };
        downloadButton.Click += (_, _) => DownloadLatest();
        bar.AddView(back, new LinearLayout.LayoutParams(52, 48));
        bar.AddView(home, new LinearLayout.LayoutParams(0, 48, 1));
        bar.AddView(downloadButton, new LinearLayout.LayoutParams(-2, 48));
        status = new TextView(this) { Text = "Přihlas se na Facebooku a otevři Reel.", TextSize = 13 };
        status.SetTextColor(Color.Rgb(220, 222, 232));
        status.SetPadding(14, 8, 14, 8);
        web = new WebView(this);
        root.AddView(bar);
        root.AddView(status);
        root.AddView(web, new LinearLayout.LayoutParams(-1, 0, 1));
        SetContentView(root);
    }

    void ConfigureWebView()
    {
        var settings = web!.Settings;
        settings.JavaScriptEnabled = true;
        settings.DomStorageEnabled = true;
        settings.MediaPlaybackRequiresUserGesture = true;
        CookieManager.Instance.SetAcceptCookie(true);
        CookieManager.Instance.SetAcceptThirdPartyCookies(web, true);
        web.SetWebViewClient(new ReelWebViewClient(this));
        web.SetWebChromeClient(new WebChromeClient());
        web.SetDownloadListener(new ReelDownloadListener(this));
    }

    void OnMediaRequest(string url, string? mime, string? page)
    {
        if (!System.Uri.TryCreate(url, System.UriKind.Absolute, out var uri) || uri?.Scheme != "https") return;
        bool mp4 = url.Contains(".mp4", StringComparison.OrdinalIgnoreCase) || mime?.Equals("video/mp4", StringComparison.OrdinalIgnoreCase) == true;
        if (!mp4) return;
        latestVideoUrl = url;
        latestPageUrl = page;
        RunOnUiThread(() =>
        {
            status!.Text = "Našel jsem přímý MP4 stream. Pokud je dostupný a nechráněný, můžeš ho uložit.";
            downloadButton!.Enabled = true;
        });
    }

    void DownloadLatest()
    {
        if (string.IsNullOrWhiteSpace(latestVideoUrl)) return;
        try
        {
            var request = new DownloadManager.Request(Android.Net.Uri.Parse(latestVideoUrl));
            request.SetTitle("Facebook Reel");
            request.SetDescription("Ukládám video do telefonu…");
            request.SetMimeType("video/mp4");
            request.SetNotificationVisibility(DownloadVisibility.VisibleNotifyCompleted);
            request.SetDestinationInExternalPublicDir(Android.OS.Environment.DirectoryDownloads, $"Facebook-Reel-{DateTime.Now:yyyyMMdd-HHmmss}.mp4");
            var cookies = CookieManager.Instance.GetCookie(latestPageUrl ?? "https://www.facebook.com/");
            if (!string.IsNullOrEmpty(cookies)) request.AddRequestHeader("Cookie", cookies);
            request.AddRequestHeader("User-Agent", web!.Settings.UserAgentString ?? "Mozilla/5.0");
            request.AddRequestHeader("Referer", latestPageUrl ?? "https://www.facebook.com/");
            var manager = (DownloadManager?)GetSystemService(DownloadService);
            manager?.Enqueue(request);
            status!.Text = "Stahování předáno Androidu. Průběh najdeš v oznámeních.";
        }
        catch (Exception ex)
        {
            LogException("DownloadLatest", ex);
            status!.Text = "Stažení se nepodařilo: " + ex.Message;
        }
    }

    public override void OnBackPressed()
    {
        if (web?.CanGoBack() == true) web.GoBack(); else base.OnBackPressed();
    }

    sealed class ReelWebViewClient(MainActivity owner) : WebViewClient
    {
        public override void OnPageStarted(WebView? view, string? url, Android.Graphics.Bitmap? favicon)
        {
            owner.latestPageUrl = url;
            base.OnPageStarted(view, url, favicon);
        }
        public override WebResourceResponse? ShouldInterceptRequest(WebView? view, IWebResourceRequest? request)
        {
            if (request?.Url is not null && request.Url.ToString().Contains(".mp4", StringComparison.OrdinalIgnoreCase))
                owner.OnMediaRequest(request.Url.ToString(), "video/mp4", owner.latestPageUrl);
            return base.ShouldInterceptRequest(view, request);
        }
    }

    sealed class ReelDownloadListener(MainActivity owner) : Java.Lang.Object, IDownloadListener
    {
        public void OnDownloadStart(string? url, string? userAgent, string? contentDisposition, string? mimetype, long contentLength)
        {
            if (!string.IsNullOrWhiteSpace(url)) owner.OnMediaRequest(url, mimetype, owner.latestPageUrl);
        }
    }
}