using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing;
using ZXing.Common;

namespace IPMAN.POS.UI.Views.BarcodeLabels;

public partial class BarcodeLabelWindow : Window
{
    private readonly Product _product;
    private readonly ICompanyService _companyService;

    public BarcodeLabelWindow(
        Product product,
        ICompanyService companyService)
    {
        InitializeComponent();

        _product = product;
        _companyService = companyService;

        LoadLabel();
    }

    private async void LoadLabel()
    {
        ProductNameTextBlock.Text = _product.Name;
        BarcodeNumberTextBlock.Text = _product.Barcode;
        SellingPriceTextBlock.Text = $"GH₵{_product.SellingPrice:N2}";

        var company = await _companyService.GetCompanyAsync();

        CompanyNameTextBlock.Text =
            string.IsNullOrWhiteSpace(company?.BusinessName)
                ? "ShopMaster POS"
                : company.BusinessName;

        BarcodeImage.Source = GenerateBarcodeImage(_product.Barcode);
    }

    private static BitmapSource GenerateBarcodeImage(string barcode)
    {
        var writer = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.CODE_128,
            Options = new EncodingOptions
            {
                Width = 720,
                Height = 240,
                Margin = 12,
                PureBarcode = true
            }
        };

        var pixelData = writer.Write(barcode);

        var bitmap = BitmapSource.Create(
            pixelData.Width,
            pixelData.Height,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            pixelData.Pixels,
            pixelData.Width * 4);

        bitmap.Freeze();
        return bitmap;
    }

    private void PrintButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_product.Barcode))
        {
            MessageBox.Show(
                "This product does not have a barcode.",
                "Barcode Missing",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        if (!int.TryParse(CopiesTextBox.Text, out int copies) ||
            copies <= 0 ||
            copies > 100)
        {
            MessageBox.Show(
                "Enter a number of copies between 1 and 100.",
                "Invalid Copies",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            CopiesTextBox.Focus();
            CopiesTextBox.SelectAll();
            return;
        }

        try
        {
            var dialog = new PrintDialog();

            if (dialog.ShowDialog() != true)
                return;

            PrintButton.IsEnabled = false;

            UpdateLayout();

            for (int index = 0; index < copies; index++)
            {
                dialog.PrintVisual(
                    LabelBorder,
                    $"ShopMaster Barcode Label - {_product.Name}");
            }

            MessageBox.Show(
                $"{copies} barcode label(s) sent to the printer.",
                "Print Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The barcode label could not be printed.\n\n{ex.Message}",
                "Print Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            PrintButton.IsEnabled = true;
        }
    }
    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
    private void LabelSizeComboBox_SelectionChanged(
    object sender,
    SelectionChangedEventArgs e)
    {
        if (LabelBorder == null ||
            BarcodeImage == null ||
            ProductNameTextBlock == null ||
            SellingPriceTextBlock == null ||
            LabelSizeComboBox.SelectedItem is not ComboBoxItem selectedItem)
        {
            return;
        }

        string size =
            selectedItem.Tag?.ToString() ?? "58x40";

        switch (size)
        {
            case "50x30":
                LabelBorder.Width = 360;
                LabelBorder.Padding = new Thickness(13);

                BarcodeImage.Width = 290;
                BarcodeImage.Height = 78;

                CompanyNameTextBlock.FontSize = 15;
                ProductNameTextBlock.FontSize = 14;
                BarcodeNumberTextBlock.FontSize = 12;
                SellingPriceTextBlock.FontSize = 18;
                break;

            case "80x50":
                LabelBorder.Width = 460;
                LabelBorder.Padding = new Thickness(20);

                BarcodeImage.Width = 395;
                BarcodeImage.Height = 130;

                CompanyNameTextBlock.FontSize = 20;
                ProductNameTextBlock.FontSize = 19;
                BarcodeNumberTextBlock.FontSize = 16;
                SellingPriceTextBlock.FontSize = 25;
                break;

            default:
                LabelBorder.Width = 410;
                LabelBorder.Padding = new Thickness(17);

                BarcodeImage.Width = 350;
                BarcodeImage.Height = 105;

                CompanyNameTextBlock.FontSize = 18;
                ProductNameTextBlock.FontSize = 17;
                BarcodeNumberTextBlock.FontSize = 15;
                SellingPriceTextBlock.FontSize = 22;
                break;
        }

        UpdateLayout();
    }
}