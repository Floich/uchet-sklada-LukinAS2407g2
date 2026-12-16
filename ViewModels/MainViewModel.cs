using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using учёт_склада.Infrastructure;
using учёт_склада.Services;

namespace учёт_склада.ViewModels;

/// главное окно боковое меню и текущий экран справа
/// экраны создаются один раз и при каждом открытии заново загружают данные из базы

public partial class MainViewModel : ObservableObject
{
    public const string SectionStock = "Stock";
    public const string SectionReceipt = "Receipt";
    public const string SectionIssue = "Issue";
    public const string SectionReceiptHistory = "ReceiptHistory";
    public const string SectionIssueHistory = "IssueHistory";

    private readonly WarehouseService _service;

    private StockViewModel? _stockViewModel;
    private ReceiptViewModel? _receiptViewModel;
    private IssueViewModel? _issueViewModel;
    private ReceiptHistoryViewModel? _receiptHistoryViewModel;
    private IssueHistoryViewModel? _issueHistoryViewModel;

    public MainViewModel(WarehouseService service)
    {
        _service = service;
    }

    /// ViewModel экрана который сейчас показан в области контента
    [ObservableProperty]
    private object? currentViewModel;

    /// ключ активного пункта меню для подсветки кнопки
    [ObservableProperty]
    private string currentSection = SectionStock;

    /// первый экран после запуска склад
    public Task InitializeAsync() => NavigateAsync(SectionStock);

    [RelayCommand]
    public async Task NavigateAsync(string? section)
    {
        var target = string.IsNullOrWhiteSpace(section) ? SectionStock : section;

        try
        {
            switch (target)
            {
                case SectionReceipt:
                    _receiptViewModel ??= new ReceiptViewModel(_service);
                    CurrentViewModel = _receiptViewModel;
                    await _receiptViewModel.LoadAsync();
                    break;

                case SectionIssue:
                    _issueViewModel ??= new IssueViewModel(_service);
                    CurrentViewModel = _issueViewModel;
                    await _issueViewModel.LoadAsync();
                    break;

                case SectionReceiptHistory:
                    _receiptHistoryViewModel ??= new ReceiptHistoryViewModel(_service);
                    CurrentViewModel = _receiptHistoryViewModel;
                    await _receiptHistoryViewModel.LoadAsync();
                    break;

                case SectionIssueHistory:
                    _issueHistoryViewModel ??= new IssueHistoryViewModel(_service);
                    CurrentViewModel = _issueHistoryViewModel;
                    await _issueHistoryViewModel.LoadAsync();
                    break;

                default:
                    target = SectionStock;
                    _stockViewModel ??= new StockViewModel(_service);
                    CurrentViewModel = _stockViewModel;
                    await _stockViewModel.LoadAsync();
                    break;
            }

            CurrentSection = target;
        }
        catch (Exception exception)
        {
            ErrorReporter.Show(exception);
        }
    }
}
