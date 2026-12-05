using InstalingBot.Enums;
using Microsoft.Playwright;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace InstalingBot;

public sealed partial class InstalingBotCamoufox : IAsyncDisposable
{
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

    [GeneratedRegex("(\r\n|\n|\r)luka(\r\n|\n|\r)")] private static partial Regex LukaRegex();
    public static async Task<string?> GetExecutablePathAsync()
    {
#pragma warning disable S4036
        Process? camoufoxPathProcess = Process.Start(new ProcessStartInfo("camoufox", "path") { RedirectStandardOutput = true, CreateNoWindow = true });
#pragma warning restore S4036

        if (camoufoxPathProcess is null)
        {
            await Console.Error.WriteLineAsync("Camoufox command not found.");
            return null;
        }

        string camoufoxPath = (await camoufoxPathProcess.StandardOutput.ReadToEndAsync()).TrimEnd();

        string camoufoxConfigPath = Path.Combine(camoufoxPath, "config.json");

        if (!File.Exists(camoufoxConfigPath))
        {
            await Console.Error.WriteLineAsync("Camoufox config not found.");
            return null;
        }

        await using FileStream fs = File.OpenRead(camoufoxConfigPath);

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

        return Path.GetFullPath(Path.Combine(camoufoxPath, browserPath, OperatingSystem.IsWindows() ? "camoufox.exe" : "camoufox"));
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

#pragma warning disable RCS1075 // Avoid empty catch clause that catches System.Exception
        try
        {
            await _page.Locator("button[class='fc-button fc-cta-do-not-consent fc-secondary-button']").ClickAsync(new() { Timeout = 3000 }); //Dismiss cookie consent
        }
        catch (Exception)
        {
            //Cookie consent not found, ignore
        }
#pragma warning restore RCS1075 // Avoid empty catch clause that catches System.Exception

        await _page.Locator("input[id='log_email']").FillAsync(_config.Login); //Fill login input

        await _page.Locator("input[id='log_password']").FillAsync(_config.Password); //Fill password input

        await _page.Locator("button[type=submit]").ClickAsync(); //Click submit button
    }
    public async IAsyncEnumerable<LessonStatus> StartLessonAsync()
    {
        await GoToLoginAsync();

        await _page.Locator("a[class='btn btn-instaling btn-start-session']").ClickAsync(); //Click start session

        LessonStatus startStatus = LessonStatus.None;

        //Confirm starting/continuing session

#pragma warning disable RCS1075
        try
        {
            await _page.Locator("div#start_session_button button").ClickAsync(new() { Timeout = 3000 });
            startStatus = LessonStatus.Start;
        }
        catch (Exception)
        {
            try
            {
                await _page.Locator("div#continue_session_button .btn-start-session").ClickAsync(new() { Timeout = 3000 });
                startStatus = LessonStatus.Continue;
            }
            catch (Exception)
            {
                //Cannot start or continue session
            }
        }

        yield return startStatus;

#pragma warning restore RCS1075 // Avoid empty catch clause that catches System.Exception

        while (true)
        {
            LoopResults info = await LessonLoop();

            yield return info.HasFlag(LoopResults.Success) ? LessonStatus.Success : LessonStatus.Failure;

            if (!info.HasFlag(LoopResults.Next))
                break;
        }
    }
    private async Task<LoopResults> LessonLoop()
    {
        LoopResults result = LoopResults.Next;

        try
        {
            await Task.Delay(300);

            try
            {
                await _page.Locator("button#know_new").ClickAsync(new() { Timeout = 2000 });
            }
            catch (Exception)
            {
                result = LoopResults.None;
            }

            string word = await _page.Locator("div[id='question_translation']").InnerTextAsync();
            string example = await _page.Locator("div[id='question_usage']").InnerTextAsync();

            example = LukaRegex().Replace(example, "");

            Translation? translation = await _db.GetAsync(word, example);

            if (translation is not null)
            {
                await _page.Locator("input[id='answer']").PressSequentiallyAsync(translation.Translated); //Type answer
                await _page.Locator("div#check button").ClickAsync(new() { Timeout = 3000 }); //Submit answer

                result |= LoopResults.Success;
            }
            else
            {
                await _page.Locator("div#check button").ClickAsync(); //Check answer

                await Task.Delay(100);

                string translated = await _page.Locator("div#word").InnerTextAsync();

                await _db.AddAsync(new(word, example, translated));
            }

            await _page.Locator("div#nextword button").ClickAsync(); //Go to next question

            await Task.Delay(100);

            if (await _page.Locator("div#check button").IsEnabledAsync())
                result |= LoopResults.Next;

            return result;
        }
        catch (Exception)
        {
            return result;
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
