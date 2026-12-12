namespace BarudakBogor.Game;

/// <summary>
/// Optional launch flags for the capture tour and the benchmark: the desktop reads them from the
/// command line (<c>Program</c>), Android from the extras of the launch intent (<c>MainActivity</c>).
/// </summary>
public static class LaunchOptions
{
    public static string? CaptureDirectory { get; set; }

    public static string[] CaptureOnly { get; set; } = [];

    /// <summary>Quality the tour is shot at; Tinggi when not given (the docs' pictures).</summary>
    public static Quality? CaptureQuality { get; set; }

    public static string? BenchFile { get; set; }

    public static bool Scripted => CaptureDirectory is not null || BenchFile is not null;
}
