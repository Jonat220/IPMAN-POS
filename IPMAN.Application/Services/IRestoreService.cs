namespace IPMAN.Application.Services;

public interface IRestoreService
{
    Task RestoreDatabaseAsync(string backupFilePath);
}