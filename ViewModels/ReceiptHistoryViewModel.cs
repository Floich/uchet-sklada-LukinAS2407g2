using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using учёт_склада.Infrastructure;
using учёт_склада.Services;

namespace учёт_склада.ViewModels;

/// экран история приёмки
public partial class ReceiptHistoryViewModel : ObservableObject
{
    private readonly WarehouseService _service;

    public ReceiptHistoryViewModel(WarehouseService service)
    {
        _service = service;
    }

    public ObservableCollection<ReceiptRow> Items { get; } = new();

    [ObservableProperty]
    private bool isBusy;

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;

            var rows = await _service.GetReceiptsAsync();

            Items.Clear();
            foreach (var row in rows)
            {
                Items.Add(row);
            }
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
}
