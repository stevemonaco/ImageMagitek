using System;
using Xunit;

namespace ImageMagitek.UnitTests;

/// <summary>
/// A fact that relies on Windows file system semantics: enforced file locks, read-only files that block replacement,
/// or case-insensitive paths. Skipped on other platforms.
/// </summary>
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = WindowsOnly.Reason;
    }
}

/// <summary>
/// A theory that relies on Windows file system semantics. Skipped on other platforms.
/// </summary>
public sealed class WindowsTheoryAttribute : TheoryAttribute
{
    public WindowsTheoryAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = WindowsOnly.Reason;
    }
}

internal static class WindowsOnly
{
    public const string Reason = "Relies on Windows file locks, read-only files or case-insensitive paths";
}
