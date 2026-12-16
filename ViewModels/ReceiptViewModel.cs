using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using учёт_склада.Infrastructure;
using учёт_склада.Services;

namespace учёт_склада.ViewModels;

/// экран приёмка поставки
public partial class ReceiptViewModel : ObservableObject
{
    private readonly WarehouseService _service;

    public ReceiptViewModel(WarehouseService service)
    {
        _service = service;
    }

    /// выпадающий список деталей с поиском
    public PartPicker Picker { get; } = new();

    [ObservableProperty]
    private string quantityText = "1";

    [ObservableProperty]
    private DateTime? operationDate = DateTime.Today;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    // --- форма добавления новой детали ---
    [ObservableProperty]
    private string newPartName = string.Empty;

    [ObservableProperty]
    private string newPartArticle = string.Empty;

    [ObservableProperty]
    private string newPartUnit = "шт";

    [ObservableProperty]
    private bool isBusy;

    /// загружает справочник деталей при открытии экрана
    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var parts = await _service.GetPartsAsync();
            Picker.SetParts(parts);
            StatusMessage = string.Empty;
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

    /// оприходование выбранной детали
    [RelayCommand]
    private async Task AcceptAsync()
    {
        if (Picker.SelectedPart is not { } part)
        {
            ErrorReporter.Show(new DomainException("Выберите деталь из выпадающего списка."));
            return;
        }

        if (!TryReadQuantity(out var quantity))
        {
            ErrorReporter.Show(new DomainException("Количество должно быть целым положительным числом."));
            return;
        }

        if (OperationDate is not { } date)
        {
            ErrorReporter.Show(new DomainException("Укажите дату приёмки."));
            return;
        }

        try
        {
            IsBusy = true;
            await _service.ReceiveAsync(part.Id, quantity, date);

            StatusMessage = $"Принято: {part.Name} — {quantity} {part.Unit} ({date:dd.MM.yyyy}).";
            QuantityText = "1";

            // остаток мог появиться впервые обновляем справочник выбор сохраняем
            var parts = await _service.GetPartsAsync();
            Picker.SetParts(parts, part.Id);
        }
        catch (Exception exception)
        {
            StatusMessage = string.Empty;
            ErrorReporter.Show(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// добавляет новую деталь в справочник прямо с формы приёмки
    [RelayCommand]
    private async Task AddPartAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPartName))
        {
            ErrorReporter.Show(new DomainException("Название новой детали не может быть пустым."));
            return;
        }

        try
        {
            IsBusy = true;

            var part = await _service.AddPartAsync(NewPartName, NewPartArticle, NewPartUnit);

            NewPartName = string.Empty;
            NewPartArticle = string.Empty;
            NewPartUnit = "шт";

            var parts = await _service.GetPartsAsync();
            // новая деталь сразу становится выбранной в списке
            Picker.SetParts(parts, part.Id);

            StatusMessage = $"Деталь «{part.Name}» добавлена в справочник. Остаток: 0 {part.Unit}.";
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

    private bool TryReadQuantity(out int quantity)
    {
        quantity = 0;
        var text = (QuantityText ?? string.Empty).Trim();
        return int.TryParse(text, out quantity) && quantity > 0;
    }
}
