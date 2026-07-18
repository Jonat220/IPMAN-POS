namespace IPMAN.Application.Services;

public interface IBackupService
{
    Task BackupDatabaseAsync(string backupFilePath);
}