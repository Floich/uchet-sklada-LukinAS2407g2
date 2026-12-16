using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using учёт_склада.Infrastructure;
using учёт_склада.Services;

namespace учёт_склада.ViewModels;

/// экран склад таблица остатков поиск кнопка обновить
public partial class StockViewModel : ObservableObject
{
    private readonly WarehouseService _service;
    private readonly List<StockRow> _all = new();

    public StockViewModel(WarehouseService service)
    {
        _service = service;
    }

    /// то что видно в таблице уже отфильтровано
    public ObservableCollection<StockRow> Stock { get; } = new();

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool isBusy;

    /// загружает остатки из базы вызывается при открытии экрана и по кнопке Обновить
    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;

            var rows = await _service.GetStockAsync();

            _all.Clear();
            _all.AddRange(rows);
            ApplyFilter();
        }
        catch (Exception exception)
        {
            ErrorReporter.Show(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        var query = SearchText.Trim();

        Stock.Clear();
        foreach (var row in _all)
        {
            if (query.Length == 0
                || row.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || (row.Article ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                Stock.Add(row);
            }
        }
    }
}
