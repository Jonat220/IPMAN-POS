using ClosedXML.Excel;
using IPMAN.Application.Models;
using IPMAN.Application.Services;
using IPMAN.Domain.Entities;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPMAN.POS.UI.Views.Reports;


public partial class ReportsWindow : Window
{
    private readonly IReportService _reportService;

    private List<Sale> _reportSales = new();

    private InventoryValuationSummaryModel?
    _inventoryValuation;

    private List<InventoryValuationItemModel>
        _inventoryItems = new();

    private ProfitReportModel _profitReport =
    new();

    private bool _isLoadingReport;


    public ReportsWindow(IReportService reportService)
    {
        InitializeComponent();

        _reportService = reportService;

        Loaded += ReportsWindow_Loaded;



    }


    private async void ReportsWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= ReportsWindow_Loaded;

        SetTodayRange();

        await LoadSelectedDateRange();
    }

    private async void LoadReportButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (_isLoadingReport)
            return;

        try
        {
            SetReportOperationState(true);

            if (IsInventoryReportSelected())
            {
                await LoadInventoryValuationAsync();
            }
            else
            {
                await LoadSelectedDateRange();
            }
        }
        finally
        {
            SetReportOperationState(false);
        }
    }

    private async Task LoadSelectedDateRange()
    {
        if (FromDatePicker.SelectedDate == null)
        {
            MessageBox.Show(
                "Please select the From Date.",
                "From Date Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            FromDatePicker.Focus();
            return;
        }

        if (ToDatePicker.SelectedDate == null)
        {
            MessageBox.Show(
                "Please select the To Date.",
                "To Date Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            ToDatePicker.Focus();
            return;
        }

        DateTime fromDate =
            FromDatePicker.SelectedDate.Value.Date;

        DateTime toDate =
            ToDatePicker.SelectedDate.Value.Date;

        if (fromDate > toDate)
        {
            MessageBox.Show(
                "The From Date cannot be later than the To Date.",
                "Invalid Date Range",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            FromDatePicker.Focus();
            return;
        }

        try
        {
            _reportSales =
                await _reportService.GetSalesByDateRangeAsync(
                    fromDate,
                    toDate);

            ReportPeriodTextBlock.Text =
                fromDate == toDate
                    ? $"Sales for {fromDate:dd MMMM yyyy}"
                    : $"Sales from {fromDate:dd MMM yyyy} " +
                      $"to {toDate:dd MMM yyyy}";

            ApplySearchFilter();

            await LoadProfitReportAsync(
                fromDate,
                toDate);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The report could not be loaded.\n\n{ex.Message}",
                "Report Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task LoadProfitReportAsync(
    DateTime fromDate,
    DateTime toDate)
    {
        _profitReport =
            await _reportService.GetProfitReportAsync(
                fromDate,
                toDate);

        RevenueTextBlock.Text =
            $"GH₵{_profitReport.Revenue:N2}";

        CostTextBlock.Text =
            $"GH₵{_profitReport.CostOfGoodsSold:N2}";

        ProfitTextBlock.Text =
            $"GH₵{_profitReport.GrossProfit:N2}";

        MarginTextBlock.Text =
            $"{_profitReport.ProfitMargin:N2}%";
    }

    private void SearchTextBox_TextChanged(
    object sender,
    TextChangedEventArgs e)
    {
        if (IsInventoryReportSelected())
        {
            ApplyInventorySearchFilter();
            return;
        }

        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        string searchText =
            SearchTextBox.Text.Trim();

        List<Sale> filteredSales;

        if (string.IsNullOrWhiteSpace(searchText))
        {
            filteredSales = _reportSales;
        }
        else
        {
            filteredSales = _reportSales
                .Where(sale =>
                    ContainsText(
                        sale.SaleNumber,
                        searchText) ||

                    ContainsText(
                        sale.PaymentMethod,
                        searchText) ||

                    ContainsText(
                        sale.SaleDate.ToString(
                            "dd MMM yyyy hh:mm tt"),
                        searchText) ||

                    ContainsText(
                        sale.TotalAmount.ToString("N2"),
                        searchText) ||

                    ContainsText(
                        sale.CashReceived.ToString("N2"),
                        searchText) ||

                    ContainsText(
                        sale.ChangeGiven.ToString("N2"),
                        searchText))
                .ToList();
        }

        ReportsDataGrid.ItemsSource =
            filteredSales;

        VisibleRecordsTextBlock.Text =
            filteredSales.Count.ToString("N0");

        // Summary remains based on the selected date range.
        UpdateSalesAndPaymentSummary(_reportSales);
    }

    private static bool ContainsText(
        string? value,
        string searchText)
    {
        return value?.Contains(
            searchText,
            StringComparison.OrdinalIgnoreCase) == true;
    }

    private void UpdateSalesAndPaymentSummary(
        List<Sale> sales)
    {
        int transactions = sales.Count;

        decimal totalSales =
            sales.Sum(sale => sale.TotalAmount);

        decimal averageSale =
            transactions == 0
                ? 0
                : totalSales / transactions;

        decimal cashSales = sales
            .Where(sale =>
                IsPaymentMethod(
                    sale.PaymentMethod,
                    "Cash"))
            .Sum(sale => sale.TotalAmount);

        decimal mobileMoneySales = sales
            .Where(sale =>
                IsPaymentMethod(
                    sale.PaymentMethod,
                    "Mobile Money"))
            .Sum(sale => sale.TotalAmount);

        decimal cardSales = sales
            .Where(sale =>
                IsPaymentMethod(
                    sale.PaymentMethod,
                    "Card"))
            .Sum(sale => sale.TotalAmount);

        TransactionsTextBlock.Text =
            transactions.ToString("N0");

        AverageSaleTextBlock.Text =
            $"GH₵{averageSale:N2}";

        CashSalesTextBlock.Text =
            $"GH₵{cashSales:N2}";

        MobileMoneySalesTextBlock.Text =
            $"GH₵{mobileMoneySales:N2}";

        CardSalesTextBlock.Text =
            $"GH₵{cardSales:N2}";
    }

    private static bool IsPaymentMethod(
        string? actualPaymentMethod,
        string expectedPaymentMethod)
    {
        return string.Equals(
            actualPaymentMethod?.Trim(),
            expectedPaymentMethod,
            StringComparison.OrdinalIgnoreCase);
    }

    private async void TodayButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (IsInventoryReportSelected())
            return;

        SetTodayRange();

        await LoadSelectedDateRange();
    }

    private async void YesterdayButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (IsInventoryReportSelected())
            return;

        DateTime yesterday =
            DateTime.Today.AddDays(-1);

        FromDatePicker.SelectedDate = yesterday;
        ToDatePicker.SelectedDate = yesterday;

        await LoadSelectedDateRange();
    }

    private async void ThisWeekButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (IsInventoryReportSelected())
            return;

        DateTime today = DateTime.Today;

        int daysSinceMonday =
            ((int)today.DayOfWeek + 6) % 7;

        DateTime monday =
            today.AddDays(-daysSinceMonday);

        FromDatePicker.SelectedDate = monday;
        ToDatePicker.SelectedDate = today;

        await LoadSelectedDateRange();
    }

    private async void ThisMonthButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (IsInventoryReportSelected())
            return;

        DateTime today = DateTime.Today;

        DateTime firstDayOfMonth =
            new(today.Year, today.Month, 1);

        FromDatePicker.SelectedDate = firstDayOfMonth;
        ToDatePicker.SelectedDate = today;

        await LoadSelectedDateRange();
    }

    private void SetTodayRange()
    {
        FromDatePicker.SelectedDate =
            DateTime.Today;

        ToDatePicker.SelectedDate =
            DateTime.Today;
    }

        private void SetReportOperationState(
    bool isRunning)
    {
        _isLoadingReport =
            isRunning;

        LoadReportButton.IsEnabled =
            !isRunning;

        ExportExcelButton.IsEnabled =
            !isRunning;

        ReportTypeComboBox.IsEnabled =
            !isRunning;

        FromDatePicker.IsEnabled =
            !isRunning &&
            !IsInventoryReportSelected();

        ToDatePicker.IsEnabled =
            !isRunning &&
            !IsInventoryReportSelected();

        SearchTextBox.IsEnabled =
            !isRunning;

        ReportsDataGrid.IsEnabled =
            !isRunning;

        InventoryValuationDataGrid.IsEnabled =
            !isRunning;

        Mouse.OverrideCursor =
            isRunning
                ? System.Windows.Input.Cursors.Wait
                : null;
    }
    
    private async void ExportExcelButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (_isLoadingReport)
            return;

        try
        {
            SetReportOperationState(true);

            await Task.Yield();

            if (IsInventoryReportSelected())
            {
                ExportInventoryValuationToExcel();
            }
            else
            {
                ExportSalesReportToExcel();
            }
        }
        finally
        {
            SetReportOperationState(false);
        }
    }
    private void WriteSalesReportSheet(
    IXLWorksheet worksheet)
    {
        worksheet.Cell("A1").Value =
            "SHOPMASTER POS - SALES REPORT";

        worksheet.Range("A1:F1").Merge();

        worksheet.Cell("A2").Value =
            ReportPeriodTextBlock.Text;

        worksheet.Range("A2:F2").Merge();

        worksheet.Cell("A4").Value = "Invoice";
        worksheet.Cell("B4").Value = "Date";
        worksheet.Cell("C4").Value = "Payment Method";
        worksheet.Cell("D4").Value = "Total";
        worksheet.Cell("E4").Value = "Amount Received";
        worksheet.Cell("F4").Value = "Change";

        int row = 5;

        foreach (var sale in _reportSales)
        {
            worksheet.Cell(row, 1).Value =
                sale.SaleNumber;

            worksheet.Cell(row, 2).Value =
                sale.SaleDate;

            worksheet.Cell(row, 3).Value =
                sale.PaymentMethod;

            worksheet.Cell(row, 4).Value =
                sale.TotalAmount;

            worksheet.Cell(row, 5).Value =
                sale.CashReceived;

            worksheet.Cell(row, 6).Value =
                sale.ChangeGiven;

            row++;
        }

        worksheet.Column(2).Style.DateFormat.Format =
            "dd MMM yyyy hh:mm AM/PM";

        worksheet.Columns(4, 6)
            .Style.NumberFormat.Format =
            "GH₵#,##0.00";

        var headerRange =
            worksheet.Range("A4:F4");

        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor =
            XLColor.LightBlue;

        worksheet.Range($"A4:F{row - 1}")
            .Style.Border.OutsideBorder =
            XLBorderStyleValues.Thin;

        worksheet.Range($"A4:F{row - 1}")
            .Style.Border.InsideBorder =
            XLBorderStyleValues.Thin;

        worksheet.Cell("A1").Style.Font.Bold = true;
        worksheet.Cell("A1").Style.Font.FontSize = 16;
        worksheet.Cell("A1").Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.Cell("A2").Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.SheetView.FreezeRows(4);
        worksheet.Columns().AdjustToContents();
    }
    private void WriteSummarySheet(
    IXLWorksheet worksheet)
    {
        decimal totalRevenue =
            _reportSales.Sum(sale => sale.TotalAmount);

        decimal averageSale =
            _reportSales.Count == 0
                ? 0
                : totalRevenue / _reportSales.Count;

        decimal cashSales = _reportSales
            .Where(sale =>
                string.Equals(
                    sale.PaymentMethod,
                    "Cash",
                    StringComparison.OrdinalIgnoreCase))
            .Sum(sale => sale.TotalAmount);

        decimal mobileMoneySales = _reportSales
            .Where(sale =>
                string.Equals(
                    sale.PaymentMethod,
                    "Mobile Money",
                    StringComparison.OrdinalIgnoreCase))
            .Sum(sale => sale.TotalAmount);

        decimal cardSales = _reportSales
            .Where(sale =>
                string.Equals(
                    sale.PaymentMethod,
                    "Card",
                    StringComparison.OrdinalIgnoreCase))
            .Sum(sale => sale.TotalAmount);

        worksheet.Cell("A1").Value =
            "SHOPMASTER POS - REPORT SUMMARY";

        worksheet.Range("A1:B1").Merge();

        worksheet.Cell("A3").Value = "Report Period";
        worksheet.Cell("B3").Value =
            ReportPeriodTextBlock.Text;

        worksheet.Cell("A4").Value = "Transactions";
        worksheet.Cell("B4").Value =
            _reportSales.Count;

        worksheet.Cell("A5").Value = "Revenue";
        worksheet.Cell("B5").Value =
            totalRevenue;

        worksheet.Cell("A6").Value = "Average Sale";
        worksheet.Cell("B6").Value =
            averageSale;

        worksheet.Cell("A7").Value = "Cash Sales";
        worksheet.Cell("B7").Value =
            cashSales;

        worksheet.Cell("A8").Value = "Mobile Money";
        worksheet.Cell("B8").Value =
            mobileMoneySales;

        worksheet.Cell("A9").Value = "Card Sales";
        worksheet.Cell("B9").Value =
            cardSales;

        worksheet.Cell("A10").Value =
            "Cost of Goods";

        worksheet.Cell("B10").Value =
    _profitReport.CostOfGoodsSold;

        worksheet.Cell("A11").Value =
            "Gross Profit";

        worksheet.Cell("B11").Value =
    _profitReport.GrossProfit;


        worksheet.Cell("A12").Value =
            "Profit Margin";

        worksheet.Cell("B12").Value =
    _profitReport.ProfitMargin / 100m;

        worksheet.Range("A3:A12")
            .Style.Font.Bold = true;

        worksheet.Range("B5:B11")
            .Style.NumberFormat.Format =
            "GH₵#,##0.00";

        worksheet.Cell("B12")
            .Style.NumberFormat.Format =
            "0.00%";

        worksheet.Cell("A1").Style.Font.Bold = true;
        worksheet.Cell("A1").Style.Font.FontSize = 16;
        worksheet.Cell("A1").Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.Range("A3:B12")
            .Style.Border.OutsideBorder =
            XLBorderStyleValues.Thin;

        worksheet.Range("A3:B12")
            .Style.Border.InsideBorder =
            XLBorderStyleValues.Thin;

        worksheet.Columns().AdjustToContents();
    }

    private async void ReportTypeComboBox_SelectionChanged(
     object sender,
     SelectionChangedEventArgs e)
    {
        if (!IsLoaded ||
            _isLoadingReport)
        {
            return;
        }

        try
        {
            SetReportOperationState(true);

            SearchTextBox.Clear();

            if (IsInventoryReportSelected())
            {
                ReportTitleTextBlock.Text =
                    "📦 Inventory Valuation Report";

                SearchTextBox.Placeholder =
                    "Search barcode, product, category or status...";

                ReportsDataGrid.Visibility =
                    Visibility.Collapsed;

                InventoryValuationDataGrid.Visibility =
                    Visibility.Visible;

                SalesSummaryGrid.Visibility =
                    Visibility.Collapsed;

                InventorySummaryGrid.Visibility =
                    Visibility.Visible;

                await LoadInventoryValuationAsync();
            }
            else
            {
                ReportTitleTextBlock.Text =
                    "📊 Sales and Profit Reports";

                SearchTextBox.Placeholder =
                    "Search invoice, payment or amount...";

                InventoryValuationDataGrid.Visibility =
                    Visibility.Collapsed;

                ReportsDataGrid.Visibility =
                    Visibility.Visible;

                InventorySummaryGrid.Visibility =
                    Visibility.Collapsed;

                SalesSummaryGrid.Visibility =
                    Visibility.Visible;

                ApplySearchFilter();
            }
        }
        finally
        {
            SetReportOperationState(false);
        }
    }
    private bool IsInventoryReportSelected()
    {
        if (ReportTypeComboBox.SelectedItem
            is not ComboBoxItem selectedItem)
        {
            return false;
        }

        return string.Equals(
            selectedItem.Content?.ToString(),
            "Inventory Valuation",
            StringComparison.OrdinalIgnoreCase);
    }

    private async Task LoadInventoryValuationAsync()
    {
        try
        {
            _inventoryValuation =
                await _reportService
                    .GetInventoryValuationAsync();

            _inventoryItems =
                _inventoryValuation.Items;

            ReportPeriodTextBlock.Text =
                $"Inventory valuation as at " +
                $"{DateTime.Now:dd MMMM yyyy hh:mm tt}";

            UpdateInventorySummary(
                _inventoryValuation);

            ApplyInventorySearchFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Inventory valuation could not be loaded.\n\n{ex.Message}",
                "Inventory Report Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
    private void ApplyInventorySearchFilter()
    {
        string searchText =
            SearchTextBox.Text.Trim();

        List<InventoryValuationItemModel> filteredItems;

        if (string.IsNullOrWhiteSpace(searchText))
        {
            filteredItems =
                _inventoryItems;
        }
        else
        {
            filteredItems = _inventoryItems
                .Where(item =>
                    ContainsText(
                        item.Barcode,
                        searchText) ||

                    ContainsText(
                        item.ProductName,
                        searchText) ||

                    ContainsText(
                        item.CategoryName,
                        searchText) ||

                    ContainsText(
                        item.StockStatus,
                        searchText))
                .ToList();
        }

        InventoryValuationDataGrid.ItemsSource =
            filteredItems;

        VisibleRecordsTextBlock.Text =
            filteredItems.Count.ToString("N0");
    }
    private void ExportSalesReportToExcel()
    {
        if (_reportSales.Count == 0)
        {
            MessageBox.Show(
                "There is no sales report data to export.",
                "No Data",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var saveDialog = new SaveFileDialog
        {
            Title = "Export Sales Report",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName =
                $"ShopMaster_Sales_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
            AddExtension = true,
            DefaultExt = ".xlsx"
        };

        if (saveDialog.ShowDialog() != true)
            return;

        try
        {

            using var workbook = new XLWorkbook();

            var salesSheet =
                workbook.Worksheets.Add("Sales Report");

            WriteSalesReportSheet(salesSheet);

            var summarySheet =
                workbook.Worksheets.Add("Summary");

            WriteSummarySheet(summarySheet);

            workbook.SaveAs(saveDialog.FileName);

            MessageBox.Show(
                "The sales report was exported successfully.",
                "Export Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The sales report could not be exported.\n\n{ex.Message}",
                "Export Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        
    }
    private void ExportInventoryValuationToExcel()
    {
        if (_inventoryValuation == null ||
            _inventoryItems.Count == 0)
        {
            MessageBox.Show(
                "There is no inventory valuation data to export.",
                "No Data",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        var saveDialog = new SaveFileDialog
        {
            Title = "Export Inventory Valuation",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName =
                $"ShopMaster_Inventory_Valuation_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
            AddExtension = true,
            DefaultExt = ".xlsx"
        };

        if (saveDialog.ShowDialog() != true)
            return;

        try
        {
            

            using var workbook = new XLWorkbook();

            var inventorySheet =
                workbook.Worksheets.Add("Inventory Valuation");

            WriteInventoryValuationSheet(
                inventorySheet);

            var summarySheet =
                workbook.Worksheets.Add("Inventory Summary");

            WriteInventorySummarySheet(
                summarySheet);

            workbook.SaveAs(
                saveDialog.FileName);

            MessageBox.Show(
                "The inventory valuation was exported successfully.",
                "Export Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"The inventory valuation could not be exported.\n\n{ex.Message}",
                "Export Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        
    }
    private void WriteInventoryValuationSheet(
    IXLWorksheet worksheet)
    {
        worksheet.Cell("A1").Value =
            "SHOPMASTER POS - INVENTORY VALUATION";

        worksheet.Range("A1:K1").Merge();

        worksheet.Cell("A2").Value =
            ReportPeriodTextBlock.Text;

        worksheet.Range("A2:K2").Merge();

        worksheet.Cell("A4").Value = "Barcode";
        worksheet.Cell("B4").Value = "Product";
        worksheet.Cell("C4").Value = "Category";
        worksheet.Cell("D4").Value = "Stock";
        worksheet.Cell("E4").Value = "Reorder Level";
        worksheet.Cell("F4").Value = "Unit Cost";
        worksheet.Cell("G4").Value = "Selling Price";
        worksheet.Cell("H4").Value = "Cost Value";
        worksheet.Cell("I4").Value = "Retail Value";
        worksheet.Cell("J4").Value = "Potential Profit";
        worksheet.Cell("K4").Value = "Status";

        int row = 5;

        foreach (var item in _inventoryItems)
        {
            worksheet.Cell(row, 1).Value =
                item.Barcode;

            worksheet.Cell(row, 2).Value =
                item.ProductName;

            worksheet.Cell(row, 3).Value =
                item.CategoryName;

            worksheet.Cell(row, 4).Value =
                item.QuantityInStock;

            worksheet.Cell(row, 5).Value =
                item.ReorderLevel;

            worksheet.Cell(row, 6).Value =
                item.UnitCost;

            worksheet.Cell(row, 7).Value =
                item.SellingPrice;

            worksheet.Cell(row, 8).Value =
                item.CostValue;

            worksheet.Cell(row, 9).Value =
                item.RetailValue;

            worksheet.Cell(row, 10).Value =
                item.PotentialProfit;

            worksheet.Cell(row, 11).Value =
                item.StockStatus;

            row++;
        }

        worksheet.Columns(6, 10)
            .Style.NumberFormat.Format =
            "GH₵#,##0.00";

        var headerRange =
            worksheet.Range("A4:K4");

        headerRange.Style.Font.Bold = true;

        headerRange.Style.Fill.BackgroundColor =
            XLColor.LightGreen;

        if (row > 5)
        {
            worksheet.Range($"A4:K{row - 1}")
                .Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            worksheet.Range($"A4:K{row - 1}")
                .Style.Border.InsideBorder =
                XLBorderStyleValues.Thin;
        }

        worksheet.Cell("A1").Style.Font.Bold = true;
        worksheet.Cell("A1").Style.Font.FontSize = 16;

        worksheet.Cell("A1")
            .Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.Cell("A2")
            .Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.SheetView.FreezeRows(4);
        worksheet.Columns().AdjustToContents();
    }
    private void WriteInventorySummarySheet(
    IXLWorksheet worksheet)
    {
        if (_inventoryValuation == null)
            return;

        worksheet.Cell("A1").Value =
            "SHOPMASTER POS - INVENTORY SUMMARY";

        worksheet.Range("A1:B1").Merge();

        worksheet.Cell("A3").Value =
            "Valuation Date";

        worksheet.Cell("B3").Value =
            DateTime.Now;

        worksheet.Cell("A4").Value =
            "Total Products";

        worksheet.Cell("B4").Value =
            _inventoryValuation.TotalProducts;

        worksheet.Cell("A5").Value =
            "Total Units";

        worksheet.Cell("B5").Value =
            _inventoryValuation.TotalUnits;

        worksheet.Cell("A6").Value =
            "Low Stock Products";

        worksheet.Cell("B6").Value =
            _inventoryValuation.LowStockProducts;

        worksheet.Cell("A7").Value =
            "Out of Stock Products";

        worksheet.Cell("B7").Value =
            _inventoryValuation.OutOfStockProducts;

        worksheet.Cell("A8").Value =
            "Total Cost Value";

        worksheet.Cell("B8").Value =
            _inventoryValuation.TotalCostValue;

        worksheet.Cell("A9").Value =
            "Total Retail Value";

        worksheet.Cell("B9").Value =
            _inventoryValuation.TotalRetailValue;

        worksheet.Cell("A10").Value =
            "Potential Profit";

        worksheet.Cell("B10").Value =
            _inventoryValuation.PotentialProfit;

        worksheet.Cell("B3")
            .Style.DateFormat.Format =
            "dd MMM yyyy hh:mm AM/PM";

        worksheet.Range("B8:B10")
            .Style.NumberFormat.Format =
            "GH₵#,##0.00";

        worksheet.Range("A3:A10")
            .Style.Font.Bold = true;

        worksheet.Range("A3:B10")
            .Style.Border.OutsideBorder =
            XLBorderStyleValues.Thin;

        worksheet.Range("A3:B10")
            .Style.Border.InsideBorder =
            XLBorderStyleValues.Thin;

        worksheet.Cell("A1").Style.Font.Bold = true;
        worksheet.Cell("A1").Style.Font.FontSize = 16;

        worksheet.Cell("A1")
            .Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.Columns().AdjustToContents();
    }
    private void UpdateInventorySummary(
    InventoryValuationSummaryModel summary)
    {
        InventoryTotalProductsTextBlock.Text =
            summary.TotalProducts.ToString("N0");

        InventoryTotalUnitsTextBlock.Text =
            summary.TotalUnits.ToString("N0");

        InventoryLowStockTextBlock.Text =
            summary.LowStockProducts.ToString("N0");

        InventoryOutOfStockTextBlock.Text =
            summary.OutOfStockProducts.ToString("N0");

        InventoryCostValueTextBlock.Text =
            $"GH₵{summary.TotalCostValue:N2}";

        InventoryRetailValueTextBlock.Text =
            $"GH₵{summary.TotalRetailValue:N2}";

        InventoryPotentialProfitTextBlock.Text =
            $"GH₵{summary.PotentialProfit:N2}";

        decimal averageCostPerProduct =
            summary.TotalProducts == 0
                ? 0
                : summary.TotalCostValue /
                  summary.TotalProducts;

        InventoryAverageCostTextBlock.Text =
            $"GH₵{averageCostPerProduct:N2}";
    }
}