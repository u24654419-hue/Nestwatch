using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Npgsql;

namespace The Household Au Pair.Models;

public static class CloudDb
{
    private static readonly object DbLock = new();
    private static bool _tableInitialized;

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(GetConnectionString());

    private static string? GetConnectionString()
    {
        var raw = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        raw = raw.Trim();

        if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(raw);
            var userInfo = uri.UserInfo.Split(':', 2);
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = uri.AbsolutePath.TrimStart('/'),
                Username = Uri.UnescapeDataString(userInfo[0]),
                Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
                SslMode = SslMode.Require
            };
            return builder.ConnectionString;
        }

        return raw;
    }

    private static void EnsureTable(NpgsqlConnection conn)
    {
        if (_tableInitialized) return;

        using var cmd = new NpgsqlCommand(@"
            CREATE TABLE IF NOT EXISTS The Household Au Pair_state (
                store_key TEXT PRIMARY KEY,
                payload TEXT NOT NULL,
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );", conn);
        cmd.ExecuteNonQuery();
        _tableInitialized = true;
    }

    public static string? LoadJson(string key)
    {
        var connStr = GetConnectionString();
        if (string.IsNullOrWhiteSpace(connStr)) return null;

        lock (DbLock)
        {
            try
            {
                using var conn = new NpgsqlConnection(connStr);
                conn.Open();
                EnsureTable(conn);

                using var cmd = new NpgsqlCommand(
                    "SELECT payload FROM The Household Au Pair_state WHERE store_key = @key;", conn);
                cmd.Parameters.AddWithValue("key", key);
                var result = cmd.ExecuteScalar();
                return result as string;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CloudDb LoadJson:{key}] {ex.Message}");
                return null;
            }
        }
    }

    public static void SaveJson(string key, string json)
    {
        var connStr = GetConnectionString();
        if (string.IsNullOrWhiteSpace(connStr)) return;

        lock (DbLock)
        {
            try
            {
                using var conn = new NpgsqlConnection(connStr);
                conn.Open();
                EnsureTable(conn);

                using var cmd = new NpgsqlCommand(@"
                    INSERT INTO The Household Au Pair_state (store_key, payload, updated_at)
                    VALUES (@key, @payload, NOW())
                    ON CONFLICT (store_key)
                    DO UPDATE SET payload = EXCLUDED.payload, updated_at = NOW();", conn);
                cmd.Parameters.AddWithValue("key", key);
                cmd.Parameters.AddWithValue("payload", json);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CloudDb SaveJson:{key}] {ex.Message}");
            }
        }
    }
}

public sealed class CloudXmlKeyRepository : IXmlRepository
{
    private const string StoreKey = "dataprotection_keys";

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        var json = CloudDb.LoadJson(StoreKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<XElement>();
        }

        try
        {
            var rawElements = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            return rawElements
                .Select(XElement.Parse)
                .ToList()
                .AsReadOnly();
        }
        catch
        {
            return Array.Empty<XElement>();
        }
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        var existing = GetAllElements()
            .Select(e => e.ToString(SaveOptions.DisableFormatting))
            .ToList();
        existing.Add(element.ToString(SaveOptions.DisableFormatting));
        CloudDb.SaveJson(StoreKey, JsonSerializer.Serialize(existing));
    }
}