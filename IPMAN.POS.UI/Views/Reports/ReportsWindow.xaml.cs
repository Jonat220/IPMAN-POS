using IPMAN.Application.Services;
using System.Windows;
using System.Linq;

namespace IPMAN.POS.UI.Views.Reports;

public partial class ReportsWindow : Window
{
    private readonly IReportService _reportService;

    public ReportsWindow(IReportService reportService)
    {
        InitializeComponent();

        _reportService = reportService;
    }

    private async void LoadReportButton_Click(object sender, RoutedEventArgs e)
    {
        var sales = await _reportService.GetDailySalesAsync(DateTime.Today);

        ReportsDataGrid.ItemsSource = sales;

        decimal totalSales = sales.Sum(s => s.TotalAmount);
        int transactions = sales.Count;
        decimal averageSale = transactions == 0 ? 0 : totalSales / transactions;

        TransactionsTextBlock.Text = $"Transactions: {transactions}";
        TotalSalesTextBlock.Text = $"Total Sales: GH₵{totalSales:N2}";
        AverageSaleTextBlock.Text = $"Average Sale: GH₵{averageSale:N2}";
    }

}