using InstalingBot.Enums;
using Spectre.Console;
using System.Linq;

namespace InstalingBot.Commands;

public static class InternalCommands
{
    public static async Task<int> RunNoInteractive(Config config)
    {
        byte wordCount = 0;

        while (wordCount < 30)
        {
            await Console.Out.WriteLineAsync("Starting browser");

            if (await InstalingBotCamoufox.CreateAsync(config) is not InstalingBotCamoufox camoufox)
                return 1;

            await Console.Out.WriteLineAsync("Logging in");

            await camoufox.LoginAsync();

            await Console.Out.WriteLineAsync("Starting lesson");

            await foreach (LessonStatus status in camoufox.StartLessonAsync())
            {
                await Console.Out.WriteLineAsync(status switch
                {
                    LessonStatus.Start => "Lesson started",
                    LessonStatus.Continue => "Lesson resumed",
                    LessonStatus.Success => $"Succesfully answered {++wordCount}/30",
                    LessonStatus.Failure => "Word not found",
                    _ => "Error"
                });
            }

            await camoufox.DisposeAsync();
        }

        await Console.Out.WriteLineAsync("Finished");

        return 0;
    }
    public static async Task<int> RunInteractive(Config config)
    {
        double wordCount = 0;

        while (wordCount < 30)
        {
            if (await AnsiConsole.Status().StartAsync("Starting browser", async _ => await InstalingBotCamoufox.CreateAsync(config)) is not InstalingBotCamoufox camoufox)
                return 1;

            await AnsiConsole.Status().StartAsync("Logging in", async _ => await camoufox.LoginAsync());

            await AnsiConsole.Progress().Columns(new SpinnerColumn(), new RemainingTimeColumn(), new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn()).StartAsync(async ctx =>
            {
                ProgressTask lesson = ctx.AddTask("Lesson", maxValue: 30);

                lesson.Value = wordCount;

                await foreach (LessonStatus _ in camoufox.StartLessonAsync().Where(status => status is LessonStatus.Success))
                    lesson.Value = ++wordCount;
            });

            await camoufox.DisposeAsync();
        }

        await Console.Out.WriteLineAsync("Finished");

        return 0;
    }
}
