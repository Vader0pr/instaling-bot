using Microsoft.Playwright;
using System.Text.Json.Nodes;

namespace InstalingBot;

public sealed class InstalingBotCamoufox : IAsyncDisposable
{
    private static readonly string _camoufoxPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "camoufox", "camoufox", "Cache");
    private static readonly string _camoufoxConfigPath = Path.Combine(_camoufoxPath, "config.json");
    private bool _disposed;
    private const string _baseUrl = "https://instaling.pl";
    private static readonly string _loginUrl = $"{_baseUrl}/teacher.php?page=login";
    private readonly Config _config;
    private readonly Database _db;
    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;
    private readonly IBrowserContext _context;
    private readonly IPage _page;

    private InstalingBotCamoufox(IPlaywright playwright, IBrowser browser, IBrowserContext context, IPage page, Config config, Database database)
    {
        _playwright = playwright;
        _browser = browser;
        _context = context;
        _page = page;
        _config = config;
        _db = database;
    }
    public static async Task<string?> GetExecutablePathAsync()
    {
        if (!File.Exists(_camoufoxConfigPath))
        {
            await Console.Error.WriteLineAsync("Camoufox config not found.");
            return null;
        }

        await using FileStream fs = File.OpenRead(_camoufoxConfigPath);

        if (await JsonNode.ParseAsync(fs) is not JsonNode camoufoxConfig)
        {
            await Console.Error.WriteLineAsync("Failed to parse Camoufox config.");
            return null;
        }

        if (((string?)camoufoxConfig["active_version"]) is not string browserPath)
        {
            await Console.Error.WriteLineAsync("Active version not found in Camoufox config.");
            return null;
        }

        return Path.GetFullPath(Path.Combine(_camoufoxPath, browserPath, "camoufox.exe"));
    }
    public static async Task<InstalingBotCamoufox?> CreateAsync(Config config)
    {
        Task<string?> browserPathTask = GetExecutablePathAsync();
        Task<Database> dbTask = Database.OpenAsync();

        await Task.WhenAll(browserPathTask, dbTask);

        if (browserPathTask.Result is not string browserPath)
            return null;

        Database db = dbTask.Result;

        IPlaywright playwright = await Playwright.CreateAsync();

        IBrowser browser = await playwright.Firefox.LaunchAsync(new()
        {
            ExecutablePath = browserPath,
            Headless = config.Headless
        });

        IBrowserContext context = await browser.NewContextAsync(new()
        {
            UserAgent = config.UserAgent
        });

        IPage page = await context.NewPageAsync();

        return new InstalingBotCamoufox(playwright, browser, context, page, config, db);
    }

    public Task GoToHomeAsync() => _page.GotoAsync(_baseUrl);
    public Task GoToLoginAsync() => _page.GotoAsync(_loginUrl);
    public async Task LoginAsync()
    {
        await GoToLoginAsync();

        await _page.Locator("button[class='fc-button fc-cta-do-not-consent fc-secondary-button']").ClickAsync(); //Dismiss cookie consent

        await _page.Locator("input[id='log_email']").FillAsync(_config.Login); //Fill login input

        await _page.Locator("input[id='log_password']").FillAsync(_config.Password); //Fill password input

        await _page.Locator("button[type=submit]").ClickAsync(); //Click submit button
    }
    public async IAsyncEnumerable<byte> StartLessonAsync()
    {
        await GoToLoginAsync();

        await _page.Locator("a[class='btn btn-instaling btn-start-session']").ClickAsync(); //Click start session

        await _page.Locator("div#start_session_button button").ClickAsync(); //Confirm starting session

        byte wordCount = 0;

        while (true)
        {
            LoopResults info = await LessonLoop();

            if (info.HasFlag(LoopResults.Success))
                yield return ++wordCount;

            if (!info.HasFlag(LoopResults.Next))
                break;
        }
    }
    private async Task<LoopResults> LessonLoop()
    {
        try
        {
            await Task.Delay(100);
            string word = await _page.Locator("div[id='question_translation']").InnerTextAsync();
            string example = await _page.Locator("div[id='question_usage']").InnerTextAsync();

            Translation? translation = await _db.GetAsync(word, example);

            LoopResults result = LoopResults.None;

            if (translation is not null)
            {
                await _page.Locator("input[id='answer']").PressSequentiallyAsync(translation.Translated); //Type answer
                await _page.Locator("div#check button").ClickAsync(new() { Delay = 100, Timeout = 5000 }); //Submit answer

                result |= LoopResults.Success;
            }
            else
            {
                await _page.Locator("div#check button").ClickAsync(new() { Delay = 100 }); //Check answer

                await Task.Delay(100);

                string translated = await _page.Locator("div#word").InnerTextAsync();

                await _db.AddAsync(new(word, example, translated));
            }

            await _page.Locator("div#nextword button").ClickAsync(new() { Delay = 100 }); //Go to next question

            await Task.Delay(100);

            result |= await _page.Locator("div#check button").IsEnabledAsync() ? LoopResults.Next : LoopResults.None;

            return result;
        }
        catch (Exception)
        {
            return LoopResults.None;
        }
    }
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            await _db.DisposeAsync();
            await _page.DisposeAsync();
            await _context.DisposeAsync();
            await _browser.DisposeAsync();
            _playwright.Dispose();

            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }
}
[Flags] public enum LoopResults : byte
{
    None = 0,
    Next = 1,
    Success = 2,
}