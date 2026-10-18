using Microsoft.Data.Sqlite;

namespace InstalingBot;

public sealed class Database : IAsyncDisposable
{
    private bool _disposed;
    public SqliteConnection? Connection { get; set; }

    private Database() { }

    public static async Task<Database> OpenAsync(CancellationToken cancellationToken = default)
    {
        Database db = new()
        {
            Connection = new("Data Source=translations.db")
        };

        await db.Connection.OpenAsync(cancellationToken);

        await using SqliteCommand command = db.Connection.CreateCommand();

        command.CommandText = @"CREATE TABLE IF NOT EXISTS Translations
        (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Word TEXT,
            Example TEXT,
            Translated TEXT
        );";

        _ = await command.ExecuteNonQueryAsync(cancellationToken);

        return db;
    }
    public async Task AddAsync(Translation translation)
    {
        if (Connection is null)
            return;

        await using SqliteCommand command = Connection.CreateCommand();

        command.CommandText = "INSERT INTO Translations (Word, Example, Translated) VALUES (@word, @example, @translated);";

        _ = command.Parameters.AddWithValue("@word", translation.Word);
        _ = command.Parameters.AddWithValue("@example", translation.Example);
        _ = command.Parameters.AddWithValue("@translated", translation.Translated);

        _ = await command.ExecuteNonQueryAsync();
    }
    public async Task<Translation?> GetAsync(string word, string example)
    {
        if (Connection is null)
            return null;

        await using SqliteCommand command = Connection.CreateCommand();

        command.CommandText = "SELECT * FROM Translations WHERE Word = @word AND Example = @example LIMIT 1;";

        _ = command.Parameters.AddWithValue("@word", word);
        _ = command.Parameters.AddWithValue("@example", example);

        await using SqliteDataReader reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? new(reader.GetString(1), reader.GetString(2), reader.GetString(3)) : null;
    }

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
