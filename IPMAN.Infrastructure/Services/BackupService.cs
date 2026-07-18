using IPMAN.Application.Services;
using IPMAN.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace IPMAN.Infrastructure.Services;

public class BackupService : IBackupService
{
    private readonly ApplicationDbContext _context;

    public BackupService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task BackupDatabaseAsync(string backupFilePath)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath))
        {
            throw new ArgumentException(
                "Select a valid destination for the backup file.");
        }

        string? directory = Path.GetDirectoryName(backupFilePath);

        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "The selected backup folder is invalid.");
        }

        Directory.CreateDirectory(directory);

        string databaseName =
            _context.Database.GetDbConnection().Database;

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException(
                "The database name could not be determined.");
        }

        string safeDatabaseName =
            databaseName.Replace("]", "]]");

        string safeBackupPath =
            backupFilePath.Replace("'", "''");

        string sql = $"""
            BACKUP DATABASE [{safeDatabaseName}]
            TO DISK = N'{safeBackupPath}'
            WITH
                FORMAT,
                INIT,
                CHECKSUM,
                STATS = 10,
                NAME = N'{safeDatabaseName} Full Backup';
            """;

        await _context.Database.ExecuteSqlRawAsync(sql);

        if (!File.Exists(backupFilePath))
        {
            throw new IOException(
                "SQL Server completed the command, but the backup file could not be found.");
        }

        var fileInfo = new FileInfo(backupFilePath);

        if (fileInfo.Length == 0)
        {
            throw new IOException(
                "The backup file was created but is empty.");
        }
    }
}