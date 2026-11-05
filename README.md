# InstalingBot

## Requirements

### Windows
- Python
- Camoufox
- .NET 10 Runtime

### Linux
- Python
- Camoufox
- .NET 10 Runtime
- GTK3
- alsa-lib

## Installation

### Windows

```powershell
winget install --id Python.Python.3.14
winget install --id Microsoft.DotNet.Runtime.10
```

Camoufox installation:

using uv:
```powershell
uv tool install camoufox
camoufox fetch
```
using pip:
```powershell
pip install camoufox
camoufox fetch
```

### Linux

#### Arch linux

```bash
sudo pacman -Syu python dotnet-runtime-10.0 alsa-lib gtk3
```

Camoufox installation:

using uv:
```bash
uv tool install camoufox
camoufox fetch
```
using pip:
```bash
pip install camoufox
camoufox fetch
```

## Configuration

Instaling bot can be configured in the config file or with commandline options

```json
//~/.config/instaling-bot/config.json
{
    "Login": "your login",
    "Password": "Your password",
    "UserAgent": "Custom browser user agent", //Optional
    "Headless": false, //Run browser without a window
    "Animated": true //Show animated progress in terminal
}
```

```
Usage: [options...] [-h|--help] [--version]

Runs the bot for Instaling

Options:
  -l, --login <string?>                                 Instaling login
  -p, --password <string?>                              Instaling password
  -u, --user-agent <string?>                            User agent used by the browser
  -n, --no-window, --hide, --headless <BooleanValue>    Hide the browser window
  -a, --animated <BooleanValue>                         Run with progress animations
```

## What does it do

- Uses playwright to control browser provided by camoufox to complete sessions
- Saves translations to SQLite database at: `~/.cache/instaling-bot/translations.db`