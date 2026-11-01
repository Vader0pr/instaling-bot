using Microsoft.Data.Sqlite;
using System.Data;

namespace InstalingBot;

public sealed class Database : IAsyncDisposable
{
    private bool _disposed;
    public SqliteConnection Connection { get; set; }
    public List<Translation> Translations { get; set; }

    private Database(SqliteConnection connection, List<Translation> translations)
    {
        Connection = connection;
        Translations = translations;
    }

    public static async Task<Database> OpenAsync(CancellationToken cancellationToken = default)
    {
        const string dbFileName = "translations.db";

        string dbDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "instaling-bot");

        _ = Directory.CreateDirectory(dbDir);

        string dbPath = Path.Combine(dbDir, dbFileName);

        SqliteConnection connection = new($"Data Source={dbPath}");

        await connection.OpenAsync(cancellationToken);

        await using SqliteCommand createCommand = connection.CreateCommand();

        createCommand.CommandText = @"CREATE TABLE IF NOT EXISTS Translations
        (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Word TEXT,
            Example TEXT,
            Translated TEXT
        );";

        _ = await createCommand.ExecuteNonQueryAsync(cancellationToken);

        await using SqliteCommand selectCommand = connection.CreateCommand();

        selectCommand.CommandText = "SELECT * FROM Translations";

        await using SqliteDataReader reader = await selectCommand.ExecuteReaderAsync(cancellationToken);

        List<Translation> translations = [];

        while (await reader.ReadAsync(cancellationToken))
            translations.Add(new(reader.GetString(1), reader.GetString(2), reader.GetString(3)));

        return new(connection, translations);
    }
    public async Task AddAsync(Translation translation)
    {
        Translations.Add(translation);

        if (Connection.State is not ConnectionState.Open)
            return;

        await using SqliteCommand command = Connection.CreateCommand();

        command.CommandText = "INSERT INTO Translations (Word, Example, Translated) VALUES (@word, @example, @translated);";

        _ = command.Parameters.AddWithValue("@word", translation.Word);
        _ = command.Parameters.AddWithValue("@example", translation.Example);
        _ = command.Parameters.AddWithValue("@translated", translation.Translated);

        _ = await command.ExecuteNonQueryAsync();
    }
    public async Task<Translation?> GetAsync(string word, string example) => Translations.FirstOrDefault(t => t.Word == word && t.Example == example);

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            if (Connection is not null)
                await Connection.DisposeAsync();

            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }
}
