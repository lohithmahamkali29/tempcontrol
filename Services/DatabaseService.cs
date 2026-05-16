using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;

namespace TempControl.Services;

/// <summary>
/// SQLite service for persisting temperature data and exporting CSV reports.
/// </summary>
public sealed class DatabaseService : IDisposable
{
    private readonly string _dbPath;
    private SqliteConnection? _connection;

    public DatabaseService(string dbPath = "ovendata.db")
    {
        _dbPath = dbPath;
    }

    public void Initialize()
    {
        _connection = new SqliteConnection($"Data Source={_dbPath}");
        _connection.Open();

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS TemperatureLog (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT    NOT NULL,
                Zone1Temp REAL    NOT NULL,
                Zone2Temp REAL    NOT NULL,
                Zone1JobPv REAL   NOT NULL DEFAULT 0,
                Zone2JobPv REAL   NOT NULL DEFAULT 0,
                Zone1Sv   REAL    NOT NULL DEFAULT 0,
                Zone2Sv   REAL    NOT NULL DEFAULT 0
            );
            CREATE INDEX IF NOT EXISTS IX_TemperatureLog_Timestamp ON TemperatureLog(Timestamp);
            """;
        cmd.ExecuteNonQuery();

        EnsureColumnExists("TemperatureLog", "Zone1JobPv", "REAL NOT NULL DEFAULT 0");
        EnsureColumnExists("TemperatureLog", "Zone2JobPv", "REAL NOT NULL DEFAULT 0");
        EnsureColumnExists("TemperatureLog", "Zone1Sv", "REAL NOT NULL DEFAULT 0");
        EnsureColumnExists("TemperatureLog", "Zone2Sv", "REAL NOT NULL DEFAULT 0");
    }

    public void InsertRecord(DateTime timestamp, double zone1Temp, double zone2Temp)
        => InsertRecord(timestamp, zone1Temp, zone2Temp, 0, 0, 0, 0);

    public void InsertRecord(DateTime timestamp, double zone1Temp, double zone2Temp, double zone1JobPv, double zone2JobPv)
        => InsertRecord(timestamp, zone1Temp, zone2Temp, zone1JobPv, zone2JobPv, 0, 0);

    public void InsertRecord(DateTime timestamp, double zone1Temp, double zone2Temp, double zone1JobPv, double zone2JobPv, double zone1Sv, double zone2Sv)
    {
        if (_connection is null) return;

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "INSERT INTO TemperatureLog (Timestamp, Zone1Temp, Zone2Temp, Zone1JobPv, Zone2JobPv, Zone1Sv, Zone2Sv) VALUES ($ts, $z1, $z2, $z1Job, $z2Job, $z1Sv, $z2Sv)";
        cmd.Parameters.AddWithValue("$ts", timestamp.ToString("o"));
        cmd.Parameters.AddWithValue("$z1", zone1Temp);
        cmd.Parameters.AddWithValue("$z2", zone2Temp);
        cmd.Parameters.AddWithValue("$z1Job", zone1JobPv);
        cmd.Parameters.AddWithValue("$z2Job", zone2JobPv);
        cmd.Parameters.AddWithValue("$z1Sv", zone1Sv);
        cmd.Parameters.AddWithValue("$z2Sv", zone2Sv);
        cmd.ExecuteNonQuery();
    }

    public List<(DateTime Timestamp, double Zone1Pv, double Zone1Sv, double Zone2Pv, double Zone2Sv)> QueryRangeWithSv(DateTime from, DateTime to)
    {
        var results = new List<(DateTime, double, double, double, double)>();
        if (_connection is null) return results;

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT Timestamp, Zone1Temp, Zone1Sv, Zone2Temp, Zone2Sv
            FROM TemperatureLog
            WHERE Timestamp >= $from AND Timestamp <= $to
            ORDER BY Timestamp
            """;
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var ts = DateTime.Parse(reader.GetString(0), null, DateTimeStyles.RoundtripKind);
            var z1Pv = reader.GetDouble(1);
            var z1JobPv = reader.GetDouble(2);
            var z2Pv = reader.GetDouble(3);
            var z2JobPv = reader.GetDouble(4);
            results.Add((ts, z1Pv, z1JobPv, z2Pv, z2JobPv));
        }

        return results;
    }

    public List<(DateTime Timestamp, double Zone1, double Zone2)> QueryRange(DateTime from, DateTime to)
    {
        var results = new List<(DateTime, double, double)>();
        if (_connection is null) return results;

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT Timestamp, Zone1Temp, Zone2Temp
            FROM TemperatureLog
            WHERE Timestamp >= $from AND Timestamp <= $to
            ORDER BY Timestamp
            """;
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var ts = DateTime.Parse(reader.GetString(0), null, DateTimeStyles.RoundtripKind);
            var z1 = reader.GetDouble(1);
            var z2 = reader.GetDouble(2);
            results.Add((ts, z1, z2));
        }
        return results;
    }

    public string ExportToCsv(string filePath, DateTime from, DateTime to)
        => ExportToCsv(filePath, from, to, null);

    public string ExportToCsv(string filePath, DateTime from, DateTime to, string? selectedZone)
    {
        var data = QueryRange(from, to);
        if (data.Count == 0)
            return "No data found for the selected date range.";

        var exportZone1 = !string.Equals(selectedZone, "Zone 2", StringComparison.OrdinalIgnoreCase);
        var zoneLabel = exportZone1 ? "Zone1 Temp (°C)" : "Zone2 Temp (°C)";

        var sb = new StringBuilder();
        sb.AppendLine($"DateTime,{zoneLabel}");
        foreach (var (ts, z1, z2) in data)
        {
            var zoneValue = exportZone1 ? z1 : z2;
            sb.AppendLine($"{ts:yyyy-MM-dd HH:mm:ss},{zoneValue:F1}");
        }

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(filePath, sb.ToString());
        return $"Exported {data.Count} {(selectedZone ?? "selected zone")} records to {filePath}";
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }

    private void EnsureColumnExists(string tableName, string columnName, string columnDefinition)
    {
        if (_connection is null) return;

        using var pragma = _connection.CreateCommand();
        pragma.CommandText = $"PRAGMA table_info({tableName})";

        using var reader = pragma.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
                return;
        }

        using var alter = _connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnDefinition}";
        alter.ExecuteNonQuery();
    }
}
