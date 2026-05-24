using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace GameCompanion.Core;

public class Database : IDisposable
{
    private readonly SqliteConnection _conn;
    private static readonly string DbPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GameCompanion", "game_companion.db");

    public Database()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        _conn = new SqliteConnection($"Data Source={DbPath}");
        _conn.Open();
        InitTables();
    }

    private void InitTables()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS story_log (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                timestamp TEXT NOT NULL,
                game TEXT DEFAULT '',
                raw_text TEXT NOT NULL,
                summary TEXT DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS config (
                key TEXT PRIMARY KEY,
                value TEXT
            );
        ";
        cmd.ExecuteNonQuery();
    }

    public void SaveStory(string rawText, string? summary = null)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "INSERT INTO story_log (timestamp, raw_text, summary) VALUES (@ts, @raw, @sum)";
        cmd.Parameters.AddWithValue("@ts", DateTime.Now.ToString("O"));
        cmd.Parameters.AddWithValue("@raw", rawText);
        cmd.Parameters.AddWithValue("@sum", (object?)summary ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _conn.Dispose();
}
