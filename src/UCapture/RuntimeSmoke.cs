using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UCapture;

// This mode runs the published Windows executable, including real startup and resources.
// It never uses the person's normal capture history and never contacts the update feed.
internal static class RuntimeSmoke
{
    internal static int Run(Application app, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        var results = new Dictionary<string, string>();
        int exitCode = 1;

        void SaveResults()
        {
            File.WriteAllText(Path.Combine(outputDirectory, "runtime-results.json"),
                JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
        }

        app.DispatcherUnhandledException += (_, e) =>
        {
            results["UnhandledException"] = e.Exception.ToString();
            SaveResults();
            e.Handled = true;
            app.Shutdown(1);
        };

        try
        {
            var window = new MainWindow();
            window.Loaded += async (_, _) =>
            {
                try
                {
                    await window.Initialization;
                    results["Startup"] = "passed";
                    await window.ValidateRuntimeAsync(outputDirectory, results);
                    results["Overall"] = "passed";
                    exitCode = 0;
                    window.ValidateQuitAction(results);
                }
                catch (Exception ex)
                {
                    results["Overall"] = "failed";
                    results["Error"] = ex.ToString();
                }
                finally
                {
                    SaveResults();
                    app.Shutdown(exitCode);
                }
            };
            app.Run(window);
        }
        catch (Exception ex)
        {
            results["Overall"] = "failed";
            results["Error"] = ex.ToString();
            SaveResults();
        }
        finally
        {
            if (Directory.Exists(RuntimeOptions.TestDataRoot))
                Directory.Delete(RuntimeOptions.TestDataRoot, true);
        }
        return exitCode;
    }

    internal static void SaveWindow(Window window, string path)
    {
        window.UpdateLayout();
        int width = (int)Math.Ceiling(window.ActualWidth);
        int height = (int)Math.Ceiling(window.ActualHeight);
        if (width < 2 || height < 2)
            throw new InvalidOperationException("The window has not been laid out.");
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        bitmap.Freeze();
        BitmapTools.WriteImage(bitmap, path);
    }
}
