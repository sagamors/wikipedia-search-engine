using Npgsql;

namespace WikiCrawler;

public class PostgresPageStore : IPageStore
{
    private readonly NpgsqlDataSource _db;

    public PostgresPageStore(string connectionString)
    {
        _db = NpgsqlDataSource.Create(connectionString);
    }

    public async Task CreateTable()
    {
        await using var cmd = _db.CreateCommand(@"
            CREATE TABLE IF NOT EXISTS pages (
                id BIGSERIAL PRIMARY KEY,
                url TEXT UNIQUE NOT NULL,
                title TEXT,
                html TEXT NOT NULL,
                status INTEGER,
                created_at TIMESTAMP
            )");
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<Page?> Get(string url)
    {
        await using var cmd = _db.CreateCommand("SELECT url, title, html, status FROM pages WHERE url = $1");
        cmd.Parameters.AddWithValue(url);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new Page(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3));
    }

    public async Task Save(Page page)
    {
        // on conflict - на случай если url уже есть, дубликатов не будет
        await using var cmd = _db.CreateCommand(@"
            INSERT INTO pages (url, title, html, status, created_at)
            VALUES ($1, $2, $3, $4, now())
            ON CONFLICT (url) DO NOTHING");
        cmd.Parameters.AddWithValue(page.Url);
        cmd.Parameters.AddWithValue(page.Title);
        cmd.Parameters.AddWithValue(page.Html);
        cmd.Parameters.AddWithValue(page.Status);
        await cmd.ExecuteNonQueryAsync();
    }
}
