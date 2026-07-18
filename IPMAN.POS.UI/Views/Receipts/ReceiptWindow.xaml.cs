using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace IPMAN.POS.UI.Views.Receipts;

public partial class ReceiptWindow : Window
{
    private readonly ISaleService _saleService;
    private readonly UserSession _userSession;
    private readonly Sale _sale;
    private readonly ICompanyService _companyService;

    public ReceiptWindow(
        ISaleService saleService,
        UserSession userSession,
        ICompanyService companyService,
        Sale sale)
    {
        InitializeComponent();

        _saleService = saleService;
        _userSession = userSession;
        _companyService = companyService;
        _sale = sale;

        LoadReceipt();
    }

    private async void LoadReceipt()
    {
        try
        {
            var items =
                await _saleService.GetSaleItemsAsync(_sale.Id);

            var company =
                await _companyService.GetCompanyAsync();

            if (company != null)
            {
                BusinessNameTextBlock.Text =
                    string.IsNullOrWhiteSpace(company.BusinessName)
                        ? "ShopMaster POS"
                        : company.BusinessName;

                AddressTextBlock.Text =
                    company.Address ?? string.Empty;

                PhoneTextBlock.Text =
                    string.IsNullOrWhiteSpace(company.PhoneNumber)
                        ? string.Empty
                        : $"Tel: {company.PhoneNumber}";

                ReceiptFooterTextBlock.Text =
                    string.IsNullOrWhiteSpace(company.ReceiptFooter)
                        ? "Thank you for shopping!"
                        : company.ReceiptFooter;

                LoadCompanyLogo(company.LogoPath);
            }

            InvoiceTextBlock.Text =
                _sale.SaleNumber;

            DateTextBlock.Text =
                _sale.SaleDate.ToString(
                    "dd MMM yyyy hh:mm tt");

            CashierTextBlock.Text =
                _userSession.CurrentUser?.FullName
                ?? "Unknown";

            PaymentMethodTextBlock.Text =
     string.IsNullOrWhiteSpace(_sale.PaymentMethod)
         ? "Cash"
         : _sale.PaymentMethod;

            ReceiptItemsControl.Items.Clear();

            foreach (var item in items)
            {
                ReceiptItemsControl.Items.Add(
                    CreateReceiptItemRow(item));
            }

            decimal totalAmount =
                items.Sum(item => item.LineTotal);

            TotalTextBlock.Text =
                $"GH₵{totalAmount:N2}";

            CashTextBlock.Text =
                $"GH₵{_sale.CashReceived:N2}";

            ChangeTextBlock.Text =
                $"GH₵{_sale.ChangeGiven:N2}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Receipt could not be loaded.\n\n{ex.Message}",
                "Receipt Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void LoadCompanyLogo(string? logoPath)
    {
        ReceiptLogoImage.Source = null;

        if (string.IsNullOrWhiteSpace(logoPath))
            return;

        string logoFullPath = Path.IsPathRooted(logoPath)
            ? logoPath
            : Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                logoPath);

        if (!File.Exists(logoFullPath))
            return;

        var bitmap = new BitmapImage();

        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(
            logoFullPath,
            UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();

        ReceiptLogoImage.Source = bitmap;
    }

    private static Grid CreateReceiptItemRow(
        SaleItem item)
    {
        var grid = new Grid
        {
            Margin = new Thickness(0, 3, 0, 3)
        };

        grid.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(
                    1,
                    GridUnitType.Star)
            });

        grid.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(42)
            });

        grid.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(78)
            });

        grid.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(85)
            });

        var productTextBlock = new TextBlock
        {
            Text = item.Product?.Name
                ?? "Unknown Product",
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };

        var quantityTextBlock = new TextBlock
        {
            Text = item.Quantity.ToString(),
            HorizontalAlignment =
                HorizontalAlignment.Center,
            VerticalAlignment =
                VerticalAlignment.Center
        };

        var priceTextBlock = new TextBlock
        {
            Text = $"GH₵{item.UnitPrice:N2}",
            HorizontalAlignment =
                HorizontalAlignment.Right,
            VerticalAlignment =
                VerticalAlignment.Center
        };

        var totalTextBlock = new TextBlock
        {
            Text = $"GH₵{item.LineTotal:N2}",
            HorizontalAlignment =
                HorizontalAlignment.Right,
            VerticalAlignment =
                VerticalAlignment.Center
        };

        Grid.SetColumn(productTextBlock, 0);
        Grid.SetColumn(quantityTextBlock, 1);
        Grid.SetColumn(priceTextBlock, 2);
        Grid.SetColumn(totalTextBlock, 3);

        grid.Children.Add(productTextBlock);
        grid.Children.Add(quantityTextBlock);
        grid.Children.Add(priceTextBlock);
        grid.Children.Add(totalTextBlock);

        return grid;
    }

    private void PrintReceiptButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            UpdateLayout();

            var printDialog = new PrintDialog();

            if (printDialog.ShowDialog() != true)
                return;

            printDialog.PrintVisual(
                ReceiptBorder,
                $"ShopMaster Receipt - {_sale.SaleNumber}");

            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Receipt could not be printed.\n\n{ex.Message}",
                "Print Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void CloseReceiptButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        Close();
    }
}