using System.Text.Json;

namespace InstalingBot;

public sealed class Config
{
    private const string _configFileName = "config.json";
    private static readonly string _configFileDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "instaling-bot");
    private static readonly string _configFilePath;
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string UserAgent { get; set; } = "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:157.0) Gecko/20100101 Firefox/157.0";
    public bool Headless { get; set; }
    public bool Interactive { get; set; } = true;

#pragma warning disable S3963
    static Config()
#pragma warning restore S3963
    {
        _configFilePath = Path.Combine(_configFileDirectory, _configFileName);
    }

    public static async Task<Config> LoadConfigAsync()
    {
        _ = Directory.CreateDirectory(_configFileDirectory);

        if (!File.Exists(_configFilePath))
            return new();

        await using FileStream fs = File.OpenRead(_configFilePath);

        return await JsonSerializer.DeserializeAsync(fs, AppSerializerContext.Default.Config) ?? new();
    }
}
