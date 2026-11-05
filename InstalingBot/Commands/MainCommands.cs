using ConsoleAppFramework;
using InstalingBot.CommandBooleans;

namespace InstalingBot.Commands;

[RegisterCommands] public sealed class MainCommands
{
    /// <summary>
    /// Runs the bot for Instaling
    /// </summary>
    /// <param name="login">-l, Instaling login</param>
    /// <param name="password">-p, Instaling password</param>
    /// <param name="userAgent">-u, User agent used by the browser</param>
    /// <param name="headless">-n|--no-window|--hide, Hide the browser window</param>
    /// <param name="animated">-a, Run with progress animations</param>
#pragma warning disable CA1822
    [Command("")] public async Task<int> RunBot([HideDefaultValue] string? login = null, [HideDefaultValue] string? password = null, [HideDefaultValue] string? userAgent = null, [HideDefaultValue] BooleanValue headless = BooleanValue.Default, [HideDefaultValue] BooleanValue animated = BooleanValue.Default)
#pragma warning restore CA1822
    {
        Config config = await Config.LoadConfigAsync();

        config.Login = login ?? config.Login;
        config.Password = password ?? config.Password;
        config.UserAgent = userAgent ?? config.UserAgent;
        config.Headless = headless.ToBool() ?? config.Headless;
        config.Animated = animated.ToBool() ?? config.Animated;

        if (string.IsNullOrWhiteSpace(config.Login) || string.IsNullOrWhiteSpace(config.Password))
        {
            await Console.Error.WriteLineAsync("Login and password must be provided");
            return 1;
        }

        return await (config.Animated ? InternalCommands.RunInteractive(config) : InternalCommands.RunNoInteractive(config));
    }
}
