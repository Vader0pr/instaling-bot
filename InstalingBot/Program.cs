using ConsoleAppFramework;
using Spectre.Console;

namespace InstalingBot;
public static class Program
{
    public static async Task Main(string[] args)
    {
        ConsoleApp.ConsoleAppBuilder app = ConsoleApp.Create();

        app.Add("", RunBot);
        await app.RunAsync(args);
    }
    /// <summary>
    /// Runs the bot for Instaling
    /// </summary>
    /// <param name="login">-l, Instaling login</param>
    /// <param name="password">-p, Instaling password</param>
    /// <param name="userAgent">-u, User agent used by the browser</param>
    /// <param name="headless">-h|--hide, Hide the browser window</param>
    /// <returns></returns>
    private static async Task<int> RunBot([HideDefaultValue] string? login = null, [HideDefaultValue] string? password = null, [HideDefaultValue] string? userAgent = null, [HideDefaultValue] bool? headless = null)
    {
        Config config = await Config.LoadConfigAsync();

        config.Login = login ?? config.Login;
        config.Password = password ?? config.Password;
        config.UserAgent = userAgent ?? config.UserAgent;
        config.Headless = headless ?? config.Headless;

        if (string.IsNullOrWhiteSpace(config.Login) || string.IsNullOrWhiteSpace(config.Password))
        {
            await Console.Error.WriteLineAsync("Login and password must be provided");
            return 1;
        }

        if (await AnsiConsole.Status().StartAsync("Starting browser", async _ => await InstalingBotCamoufox.CreateAsync(config)) is not InstalingBotCamoufox camoufox)
            return 1;

        await AnsiConsole.Status().StartAsync("Logging in", async _ => await camoufox.LoginAsync());

        await AnsiConsole.Progress().Columns(new SpinnerColumn(), new RemainingTimeColumn(), new ProgressBarColumn(), new PercentageColumn()).StartAsync(async ctx =>
        {
            ProgressTask lesson = ctx.AddTask("Doing lesson", maxValue: 30);

            await foreach (byte wordCount in camoufox.StartLessonAsync())
                lesson.Increment(1);
        });

        await camoufox.DisposeAsync();

        await Console.Out.WriteLineAsync("Finished");

        return 0;
    }
}
