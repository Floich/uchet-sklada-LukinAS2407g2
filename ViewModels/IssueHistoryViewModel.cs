using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using учёт_склада.Infrastructure;
using учёт_склада.Services;

namespace учёт_склада.ViewModels;

/// экран история выдачи
public partial class IssueHistoryViewModel : ObservableObject
{
    private readonly WarehouseService _service;

    public IssueHistoryViewModel(WarehouseService service)
    {
        _service = service;
    }

    public ObservableCollection<IssueRow> Items { get; } = new();

    [ObservableProperty]
    private bool isBusy;

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;

            var rows = await _service.GetIssuesAsync();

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
