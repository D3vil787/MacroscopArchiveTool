using System.Text.Json;
using System.Text.Json.Serialization;

namespace MacroscopArchiveTool.Core;

/// <summary>Settings read from mat.json next to the executable (all optional).</summary>
public sealed class ToolConfig
{
    /// <summary>Retention used for cameras not listed in CameraRetentionDays.</summary>
    public int DefaultRetentionDays { get; set; } = 90;

    /// <summary>Per-camera retention, keyed by camera name or GUID (case-insensitive).</summary>
    public Dictionary<string, int> CameraRetentionDays { get; set; } = new();

    /// <summary>Read per-camera retention from Macroscop configuration backups (mat.json entries still win).</summary>
    public bool RetentionFromMacroscop { get; set; } = true;

    /// <summary>A camera is "heavy" when it writes this many times more than the median camera.</summary>
    public double HeavyFactor { get; set; } = 2.5;

    /// <summary>Explicit MacroscopArchive folders. Empty = find X:\MacroscopArchive on every drive.</summary>
    public List<string> ArchiveRoots { get; set; } = new();

    /// <summary>Macroscop log folder used to resolve camera names. Null = default location.</summary>
    public string? LogsDir { get; set; }

    /// <summary>How many drives are scanned in parallel.</summary>
    public int ScanThreads { get; set; } = 4;

    /// <summary>Remember closed fragment folders between scans (much faster repeated scans of large iSCSI archives).</summary>
    public bool ScanCache { get; set; } = true;

    /// <summary>A continuously recording camera without new recordings for this many days is reported as silent.</summary>
    public double SilentDaysContinuous { get; set; } = 1;
    /// <summary>The same for motion recording (a quiet scene may really have no motion for a while).</summary>
    public double SilentDaysMotion { get; set; } = 7;

    /// <summary>
    /// Ask cameras for their real frame rate (Hikvision ISAPI) using the address and credentials from the
    /// Macroscop configuration. Read-only GET; cameras that do not answer are skipped.
    /// </summary>
    public bool ProbeCameraFps { get; set; } = true;
    /// <summary>
    /// How long a successfully probed frame rate is reused before asking the camera again.
    /// 0 (default) = ask on every scan, so a camera reconfigured in the Configurator is never shown stale.
    /// </summary>
    public int CameraFpsCacheHours { get; set; }
    /// <summary>Per-camera probe timeout, milliseconds.</summary>
    public int CameraProbeTimeoutMs { get; set; } = 3000;
    /// <summary>How many cameras are asked in parallel.</summary>
    public int CameraProbeThreads { get; set; } = 8;

    /// <summary>Look for a new version on GitHub when the window opens.</summary>
    public bool CheckUpdates { get; set; } = true;
    /// <summary>While the window stays open, look again every this many hours (0 = only at start).</summary>
    public int UpdateCheckHours { get; set; } = 6;

    public const string DefaultLogsDir = @"C:\ProgramData\Macroscop\Logs_Macroscop";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static ToolConfig Load(string path)
    {
        var cfg = JsonSerializer.Deserialize<ToolConfig>(File.ReadAllText(path), JsonOptions) ?? new ToolConfig();
        cfg.CameraRetentionDays = new Dictionary<string, int>(cfg.CameraRetentionDays, StringComparer.OrdinalIgnoreCase);
        return cfg;
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));

    /// <summary>Retention for a camera: explicit by GUID, then by name, then the default.</summary>
    public int RetentionFor(string cameraId, string cameraName) => ExplicitRetention(cameraId, cameraName) ?? DefaultRetentionDays;

    /// <summary>Retention listed for this camera in mat.json (by GUID with or without dashes, or by name), else null.</summary>
    public int? ExplicitRetention(string cameraId, string cameraName)
    {
        var map = new Dictionary<string, int>(CameraRetentionDays, StringComparer.OrdinalIgnoreCase);
        if (map.TryGetValue(cameraId, out var d)) return d;
        var dashed = CameraNames.ToDashedGuid(cameraId);
        if (dashed != null && map.TryGetValue(dashed, out d)) return d;
        if (!string.IsNullOrWhiteSpace(cameraName) && map.TryGetValue(cameraName.Trim(), out d)) return d;
        return null;
    }
}
