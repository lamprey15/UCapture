using System;
using System.IO;

namespace UCapture;

internal static class RuntimeOptions
{
    internal static bool IsSmokeTest { get; set; }
    internal static string TestDataRoot { get; } =
        Path.Combine(Path.GetTempPath(), "UCapture-runtime-" + Guid.NewGuid().ToString("N"));
}
