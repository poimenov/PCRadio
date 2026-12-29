using System.Text.Json;

namespace PCRadio;

public enum Quality
{
    Low,
    Medium,
    High
}

public class AppSettings
{
    public const string APPLICATION_NAME = "PCRadio";
    public const string JSON_FILE_NAME = "appsettings.json";
    public const string DEFAULT_IMG_PATH = "/images/radio.svg";
    public const int DEFAULT_WINDOW_WIDTH = 800;
    public const int DEFAULT_WINDOW_HEIGHT = 600;
    public const int MIN_WINDOW_WIDTH = 700;
    public const int MIN_WINDOW_HEIGHT = 530;

    public string? DefaultLanguage { get; set; } = "en-US";
    public string? ArchiveUrl { get; set; } = "https://stream.pcradio.app/list/list_{0}/list_{0}.zip";
    public string? ArchivePassword { get; set; } = "78951233215987";
    public string StationTopicsApiBaseUrl { get; set; } = "https://pcradio.app/api/site/v2/";
    public string TrackSearchUrl { get; set; } = "https://www.youtube.com/results?search_query={0}";
    public string TrackDownloadBaseUrl { get; set; } = "https://m.z3.fm";
    public int TitleDelayMilliseconds { get; set; } = 5000;
    public int PageSize { get; set; } = 50;
    public int WindowWidth { get; set; } = DEFAULT_WINDOW_WIDTH;
    public int WindowHeight { get; set; } = DEFAULT_WINDOW_HEIGHT;
    public int HistoryRecordsCount { get; set; } = 100;
    public Quality Quality { get; set; } = Quality.Medium;
    public string DownloadPath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "PCRadio");
    private string _appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), APPLICATION_NAME);
    public string AppDataPath
    {
        get => _appDataPath;
        set => _appDataPath = value;
    }

    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, JSON_FILE_NAME);
        string? directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using FileStream createStream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(createStream, this, SerializerOptions, cancellationToken);
    }
}
