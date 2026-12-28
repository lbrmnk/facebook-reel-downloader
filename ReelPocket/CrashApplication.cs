using Android.App;
using Android.Runtime;
using Java.Lang;

namespace ReelPocket;

[Application]
public sealed class CrashApplication : Application
{
    public CrashApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership) { }

    public override void OnCreate()
    {
        base.OnCreate();
        AndroidEnvironment.UnhandledExceptionRaiser += (_, args) =>
            CrashLog.Write("AndroidEnvironment.UnhandledExceptionRaiser", args.Exception.ToString());

        Java.Lang.Thread.DefaultUncaughtExceptionHandler =
            new NativeCrashHandler(Java.Lang.Thread.DefaultUncaughtExceptionHandler);
        CrashLog.Write("Application.OnCreate", "Application initialized");
    }
}

sealed class NativeCrashHandler : Java.Lang.Object, Java.Lang.Thread.IUncaughtExceptionHandler
{
    readonly Java.Lang.Thread.IUncaughtExceptionHandler? previous;
    public NativeCrashHandler(Java.Lang.Thread.IUncaughtExceptionHandler? previous) => this.previous = previous;

    public void UncaughtException(Java.Lang.Thread? thread, Throwable? throwable)
    {
        CrashLog.Write("Java.Lang.Thread.UncaughtException", throwable?.ToString() ?? "Unknown Java exception");
        previous?.UncaughtException(thread, throwable);
    }
}

internal static class CrashLog
{
    static readonly object Gate = new();

    public static string FilePath =>
        System.IO.Path.Combine(Application.Context.FilesDir!.AbsolutePath, "reelpocket-native-crash.log");

    public static void Write(string source, string details)
    {
        try
        {
            lock (Gate)
            {
                var entry = $"[{DateTimeOffset.Now:O}] {source}{Environment.NewLine}{details}{Environment.NewLine}{Environment.NewLine}";
                System.IO.File.AppendAllText(FilePath, entry);
                Android.Util.Log.Error("ReelPocketCrash", entry);
            }
        }
        catch { }
    }

    public static string Read()
    {
        try { return System.IO.File.Exists(FilePath) ? System.IO.File.ReadAllText(FilePath) : "Log je prázdný."; }
        catch (System.Exception ex) { return ex.ToString(); }
    }
}