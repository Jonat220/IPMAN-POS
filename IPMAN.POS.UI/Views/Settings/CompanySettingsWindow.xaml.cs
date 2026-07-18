using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Net.Mail;

namespace IPMAN.POS.UI.Views.Settings;

public partial class CompanySettingsWindow : Window
{
    private readonly ICompanyService _companyService;
    private readonly IBackupService _backupService;
    private readonly IRestoreService _restoreService;

    private string? _selectedLogoPath;
    private bool _isDatabaseOperationRunning;

    public CompanySettingsWindow(
        ICompanyService companyService,
        IBackupService backupService,
        IRestoreService restoreService)
    {
        InitializeComponent();

        _companyService = companyService;
        _backupService = backupService;
        _restoreService = restoreService;

        Loaded += CompanySettingsWindow_Loaded;
    }

    private async void CompanySettingsWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= CompanySettingsWindow_Loaded;
        await LoadCompanyAsync();
    }

    private async Task LoadCompanyAsync()
    {
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;

            var company =
                await _companyService.GetCompanyAsync();

            if (company == null)
                return;

            BusinessNameTextBox.Text =
                company.BusinessName;

            PhoneNumberTextBox.Text =
                company.PhoneNumber;

            EmailTextBox.Text =
                company.Email;

            AddressTextBox.Text =
                company.Address;

            TinNumberTextBox.Text =
                company.TinNumber;

            VatNumberTextBox.Text =
                company.VatNumber;

            ReceiptFooterTextBox.Text =
                company.ReceiptFooter;

            _selectedLogoPath =
                company.LogoPath;

            LoadLogoPreview(company.LogoPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Company information could not be loaded.\n\n{ex.Message}",
                "Company Settings Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void LoadLogoPreview(string? logoPath)
    {
        LogoImage.Source = null;

        if (string.IsNullOrWhiteSpace(logoPath))
            return;

        string fullPath = Path.IsPathRooted(logoPath)
            ? logoPath
            : Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                logoPath);

        if (!File.Exists(fullPath))
            return;

        var bitmap = new BitmapImage();

        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource =
            new Uri(fullPath, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();

        LogoImage.Source = bitmap;
    }

    private async void SaveButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (!ValidateCompanyInput())
            return;

        try
        {
            SaveCompanyButton.IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;

            var company = new Company
            {
                BusinessName =
                    BusinessNameTextBox.Text.Trim(),

                PhoneNumber =
                    PhoneNumberTextBox.Text.Trim(),

                Email =
                    EmailTextBox.Text.Trim(),

                Address =
                    AddressTextBox.Text.Trim(),

                TinNumber =
                    TinNumberTextBox.Text.Trim(),

                VatNumber =
                    VatNumberTextBox.Text.Trim(),

                ReceiptFooter =
                    ReceiptFooterTextBox.Text.Trim(),

                LogoPath = _selectedLogoPath
            };

            await _companyService
                .SaveCompanyAsync(company);

            MessageBox.Show(
                "Company information saved successfully.",
                "Company Settings",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Company information could not be saved.\n\n{ex.Message}",
                "Save Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SaveCompanyButton.IsEnabled = true;
            Mouse.OverrideCursor = null;
        }
    }

    private void BrowseLogoButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Company Logo",
            Filter =
                "Image Files|*.png;*.jpg;*.jpeg;*.bmp",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            string logoFolder = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Assets",
                "Logos");

            Directory.CreateDirectory(logoFolder);

            string extension =
                Path.GetExtension(dialog.FileName);

            string fileName =
                $"{Guid.NewGuid():N}{extension}";

            string destinationPath =
                Path.Combine(logoFolder, fileName);

            File.Copy(
                dialog.FileName,
                destinationPath,
                overwrite: true);

            _selectedLogoPath =
                Path.Combine(
                    "Assets",
                    "Logos",
                    fileName);

            LoadLogoPreview(destinationPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The logo could not be loaded.\n\n{ex.Message}",
                "Logo Upload Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async void BackupDatabaseButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isDatabaseOperationRunning)
            return;

        var dialog = new SaveFileDialog
        {
            Title = "Save Database Backup",
            Filter =
                "SQL Server Backup (*.bak)|*.bak",
            FileName =
                $"ShopMasterPOS_{DateTime.Now:yyyyMMdd_HHmmss}.bak",
            AddExtension = true,
            DefaultExt = ".bak"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            SetDatabaseOperationState(
                isRunning: true,
                status: "Creating database backup...",
                details:
                    "Please wait while ShopMaster protects your data.");

            DateTime startedAt = DateTime.Now;

            await _backupService
                .BackupDatabaseAsync(dialog.FileName);

            DateTime completedAt = DateTime.Now;

            var fileInfo =
                new FileInfo(dialog.FileName);

            string formattedSize =
                FormatFileSize(fileInfo.Length);

            OperationStatusTextBlock.Text =
                "Backup completed successfully";

            OperationDetailsTextBlock.Text =
                $"File: {fileInfo.Name}  |  " +
                $"Size: {formattedSize}  |  " +
                $"Completed: {completedAt:dd MMM yyyy hh:mm:ss tt}";

            MessageBox.Show(
                $"Database backup completed successfully.\n\n" +
                $"File: {fileInfo.Name}\n" +
                $"Size: {formattedSize}\n" +
                $"Location: {fileInfo.DirectoryName}\n" +
                $"Duration: {(completedAt - startedAt).TotalSeconds:N1} seconds",
                "Backup Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            OperationStatusTextBlock.Text =
                "Backup failed";

            OperationDetailsTextBlock.Text =
                "The database backup could not be completed.";

            MessageBox.Show(
                $"The database backup failed.\n\n{ex.Message}",
                "Backup Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetDatabaseOperationState(
                isRunning: false);
        }
    }

    private async void RestoreDatabaseButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isDatabaseOperationRunning)
            return;

        var dialog = new OpenFileDialog
        {
            Title = "Select Database Backup",
            Filter =
                "SQL Server Backup (*.bak)|*.bak",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        var fileInfo =
            new FileInfo(dialog.FileName);

        string formattedSize =
            FormatFileSize(fileInfo.Length);

        var confirmation = MessageBox.Show(
            $"You are about to restore this backup:\n\n" +
            $"File: {fileInfo.Name}\n" +
            $"Size: {formattedSize}\n" +
            $"Modified: {fileInfo.LastWriteTime:dd MMM yyyy hh:mm:ss tt}\n\n" +
            "The current database will be replaced.\n" +
            "Data created after this backup may be lost.\n\n" +
            "Continue with the restore?",
            "Confirm Database Restore",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation != MessageBoxResult.Yes)
            return;

        var finalConfirmation = MessageBox.Show(
            "This action cannot be undone from inside ShopMaster.\n\n" +
            "Are you absolutely sure you want to restore the database?",
            "Final Restore Confirmation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Stop);

        if (finalConfirmation != MessageBoxResult.Yes)
            return;

        try
        {
            SetDatabaseOperationState(
                isRunning: true,
                status: "Restoring database...",
                details:
                    "Do not close ShopMaster or turn off the computer.");

            await _restoreService
                .RestoreDatabaseAsync(dialog.FileName);

            OperationStatusTextBlock.Text =
                "Database restored successfully";

            OperationDetailsTextBlock.Text =
                $"Restored from {fileInfo.Name} at " +
                $"{DateTime.Now:dd MMM yyyy hh:mm:ss tt}";

            MessageBox.Show(
                "The database was restored successfully.\n\n" +
                "ShopMaster POS must now close so all restored data " +
                "can be loaded correctly.",
                "Restore Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            OperationStatusTextBlock.Text =
                "Restore failed";

            OperationDetailsTextBlock.Text =
                "The current database may not have been replaced.";

            MessageBox.Show(
                $"The database restore failed.\n\n{ex.Message}",
                "Restore Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SetDatabaseOperationState(
                isRunning: false);
        }
    }

    private void SetDatabaseOperationState(
        bool isRunning,
        string? status = null,
        string? details = null)
    {
        _isDatabaseOperationRunning = isRunning;

        BackupDatabaseButton.IsEnabled =
            !isRunning;

        RestoreDatabaseButton.IsEnabled =
            !isRunning;

        SaveCompanyButton.IsEnabled =
            !isRunning;

        OperationProgressBar.Visibility =
            isRunning
                ? Visibility.Visible
                : Visibility.Collapsed;

        Mouse.OverrideCursor =
            isRunning
                ? Cursors.Wait
                : null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            OperationStatusTextBlock.Text =
                status;
        }

        if (!string.IsNullOrWhiteSpace(details))
        {
            OperationDetailsTextBlock.Text =
                details;
        }
    }

    private static string FormatFileSize(long bytes)
    {
        string[] units =
        {
            "B",
            "KB",
            "MB",
            "GB",
            "TB"
        };

        double size = bytes;
        int unitIndex = 0;

        while (size >= 1024 &&
               unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return $"{size:N2} {units[unitIndex]}";
    }
    private bool ValidateCompanyInput()
    {
        string businessName =
            BusinessNameTextBox.Text.Trim();

        string phoneNumber =
            PhoneNumberTextBox.Text.Trim();

        string email =
            EmailTextBox.Text.Trim();

        string address =
            AddressTextBox.Text.Trim();

        string tinNumber =
            TinNumberTextBox.Text.Trim();

        string vatNumber =
            VatNumberTextBox.Text.Trim();

        string receiptFooter =
            ReceiptFooterTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(businessName))
        {
            ShowValidationMessage(
                "Enter the business name.",
                "Business Name Required",
                BusinessNameTextBox);

            return false;
        }

        if (businessName.Length < 2 ||
            businessName.Length > 150)
        {
            ShowValidationMessage(
                "Business name must contain between 2 and 150 characters.",
                "Invalid Business Name",
                BusinessNameTextBox);

            return false;
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            ShowValidationMessage(
                "Enter the business phone number.",
                "Phone Number Required",
                PhoneNumberTextBox);

            return false;
        }

        if (!IsValidPhoneNumber(phoneNumber))
        {
            ShowValidationMessage(
                "Enter a valid phone number using 7 to 15 digits.",
                "Invalid Phone Number",
                PhoneNumberTextBox);

            return false;
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            !IsValidEmail(email))
        {
            ShowValidationMessage(
                "Enter a valid email address.",
                "Invalid Email Address",
                EmailTextBox);

            return false;
        }

        if (email.Length > 150)
        {
            ShowValidationMessage(
                "Email address cannot exceed 150 characters.",
                "Invalid Email Address",
                EmailTextBox);

            return false;
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            ShowValidationMessage(
                "Enter the business address.",
                "Address Required",
                AddressTextBox);

            return false;
        }

        if (address.Length > 300)
        {
            ShowValidationMessage(
                "Business address cannot exceed 300 characters.",
                "Invalid Address",
                AddressTextBox);

            return false;
        }

        if (tinNumber.Length > 50)
        {
            ShowValidationMessage(
                "TIN number cannot exceed 50 characters.",
                "Invalid TIN Number",
                TinNumberTextBox);

            return false;
        }

        if (vatNumber.Length > 50)
        {
            ShowValidationMessage(
                "VAT number cannot exceed 50 characters.",
                "Invalid VAT Number",
                VatNumberTextBox);

            return false;
        }

        if (receiptFooter.Length > 300)
        {
            ShowValidationMessage(
                "Receipt footer cannot exceed 300 characters.",
                "Invalid Receipt Footer",
                ReceiptFooterTextBox);

            return false;
        }

        return true;
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);

            return string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidPhoneNumber(
        string phoneNumber)
    {
        string normalized = new(
            phoneNumber
                .Where(character =>
                    !char.IsWhiteSpace(character) &&
                    character != '-' &&
                    character != '(' &&
                    character != ')')
                .ToArray());

        if (normalized.StartsWith("+"))
        {
            normalized = normalized[1..];
        }

        return normalized.Length is >= 7 and <= 15 &&
               normalized.All(char.IsDigit);
    }

    private static void ShowValidationMessage(
        string message,
        string title,
        System.Windows.Controls.TextBox textBox)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        textBox.Focus();
        textBox.SelectAll();
    }
}