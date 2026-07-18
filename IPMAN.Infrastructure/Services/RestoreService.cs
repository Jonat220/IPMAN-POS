using IPMAN.Application.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace IPMAN.Infrastructure.Services;

public class RestoreService : IRestoreService
{
    private readonly string _connectionString;

    public RestoreService(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found.");
    }

    public async Task RestoreDatabaseAsync(string backupFilePath)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath))
        {
            throw new ArgumentException(
                "Select a valid backup file.");
        }

        if (!File.Exists(backupFilePath))
        {
            throw new FileNotFoundException(
                "The selected backup file does not exist.",
                backupFilePath);
        }

        var fileInfo = new FileInfo(backupFilePath);

        if (fileInfo.Length == 0)
        {
            throw new InvalidDataException(
                "The selected backup file is empty.");
        }

        if (!string.Equals(
                fileInfo.Extension,
                ".bak",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Only SQL Server .bak backup files can be restored.");
        }

        var builder =
            new SqlConnectionStringBuilder(_connectionString);

        string databaseName =
            builder.InitialCatalog;

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException(
                "The database name is missing from the connection string.");
        }

        builder.InitialCatalog = "master";

        string safeBackupPath =
            backupFilePath.Replace("'", "''");

        string safeDatabaseName =
            databaseName.Replace("]", "]]");

        string escapedDatabaseLiteral =
            databaseName.Replace("'", "''");

        string verifySql = $"""
            RESTORE VERIFYONLY
            FROM DISK = N'{safeBackupPath}'
            WITH CHECKSUM;
            """;

        string restoreSql = $"""
            ALTER DATABASE [{safeDatabaseName}]
            SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

            RESTORE DATABASE [{safeDatabaseName}]
            FROM DISK = N'{safeBackupPath}'
            WITH
                REPLACE,
                CHECKSUM,
                STATS = 10;

            ALTER DATABASE [{safeDatabaseName}]
            SET MULTI_USER;
            """;

        SqlConnection.ClearAllPools();

        await using var connection =
            new SqlConnection(builder.ConnectionString);

        await connection.OpenAsync();

        try
        {
            await using (var verifyCommand =
                new SqlCommand(verifySql, connection))
            {
                verifyCommand.CommandTimeout = 0;
                await verifyCommand.ExecuteNonQueryAsync();
            }

            await using var restoreCommand =
                new SqlCommand(restoreSql, connection)
                {
                    CommandTimeout = 0
                };

            await restoreCommand.ExecuteNonQueryAsync();
        }
        catch
        {
            try
            {
                string recoverySql = $"""
                    IF DB_ID(N'{escapedDatabaseLiteral}') IS NOT NULL
                    BEGIN
                        ALTER DATABASE [{safeDatabaseName}]
                        SET MULTI_USER WITH ROLLBACK IMMEDIATE;
                    END
                    """;

                await using var recoveryCommand =
                    new SqlCommand(recoverySql, connection)
                    {
                        CommandTimeout = 0
                    };

                await recoveryCommand.ExecuteNonQueryAsync();
            }
            catch
            {
                // Preserve the original restore error.
            }

            throw;
        }
        finally
        {
            SqlConnection.ClearAllPools();
        }
    }
}