using Spectre.Console;

namespace InstalingBot.Commands;

public static class InternalCommands
{
    public static async Task<int> RunNoInteractive(Config config)
    {
        await Console.Out.WriteLineAsync("Starting browser");

        if (await InstalingBotCamoufox.CreateAsync(config) is not InstalingBotCamoufox camoufox)
            return 1;

        await Console.Out.WriteLineAsync("Logging in");

        await camoufox.LoginAsync();

        await Console.Out.WriteLineAsync("Starting lesson");

        await using IAsyncEnumerator<byte> enumerator = camoufox.StartLessonAsync().GetAsyncEnumerator();

        while (true)
        {
            if (!await enumerator.MoveNextAsync())
                break;
        }

        await camoufox.DisposeAsync();

        await Console.Out.WriteLineAsync("Finished");

        return 0;
    }
    public static async Task<int> RunInteractive(Config config)
    {
        if (await AnsiConsole.Status().StartAsync("Starting browser", async _ => await InstalingBotCamoufox.CreateAsync(config)) is not InstalingBotCamoufox camoufox)
            return 1;

        await AnsiConsole.Status().StartAsync("Logging in", async _ => await camoufox.LoginAsync());

        await AnsiConsole.Progress().Columns(new SpinnerColumn(), new RemainingTimeColumn(), new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn()).StartAsync(async ctx =>
        {
            ProgressTask lesson = ctx.AddTask("Lesson", maxValue: 30);

            await foreach (byte wordCount in camoufox.StartLessonAsync())
                lesson.Increment(1);
        });

        await camoufox.DisposeAsync();

        await Console.Out.WriteLineAsync("Finished");

        return 0;
    }
}
