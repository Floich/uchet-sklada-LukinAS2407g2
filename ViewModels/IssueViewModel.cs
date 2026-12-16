using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using учёт_склада.Infrastructure;
using учёт_склада.Services;

namespace учёт_склада.ViewModels;

/// экран выдача детали
public partial class IssueViewModel : ObservableObject
{
    private readonly WarehouseService _service;
    private readonly Dictionary<int, int> _stockByPart = new();

    public IssueViewModel(WarehouseService service)
    {
        _service = service;

        Picker.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(PartPicker.SelectedPart))
            {
                UpdateStockInfo();
                IssueCommand.NotifyCanExecuteChanged();
            }
        };
    }

    public PartPicker Picker { get; } = new();

    /// получатели из прошлых выдач подсказки для поля ввода
    public ObservableCollection<string> Recipients { get; } = new();

    [ObservableProperty]
    private string quantityText = "1";

    [ObservableProperty]
    private string recipient = string.Empty;

    [ObservableProperty]
    private DateTime? operationDate = DateTime.Today;

    [ObservableProperty]
    private string currentStockText = "Деталь не выбрана";

    [ObservableProperty]
    private string warningMessage = string.Empty;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool isBusy;

    /// кнопка Выдать активна только если остатка хватает
    public bool CanIssue
    {
        get
        {
            if (Picker.SelectedPart is not { } part)
            {
                return false;
            }

            if (!TryReadQuantity(out var quantity))
            {
                return false;
            }

            return AvailableFor(part.Id) >= quantity;
        }
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;

            var parts = await _service.GetPartsAsync();
            Picker.SetParts(parts);

            var stock = await _service.GetStockAsync();
            _stockByPart.Clear();
            foreach (var row in stock)
            {
                _stockByPart[row.PartId] = row.Quantity;
            }

            var recipients = await _service.GetRecipientsAsync();
            Recipients.Clear();
            foreach (var name in recipients)
            {
                Recipients.Add(name);
            }

            StatusMessage = string.Empty;
            UpdateStockInfo();
            IssueCommand.NotifyCanExecuteChanged();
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

    [RelayCommand(CanExecute = nameof(CanIssue))]
    private async Task IssueAsync()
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

        if (string.IsNullOrWhiteSpace(Recipient))
        {
            ErrorReporter.Show(new DomainException("Укажите получателя деталей."));
            return;
        }

        if (OperationDate is not { } date)
        {
            ErrorReporter.Show(new DomainException("Укажите дату выдачи."));
            return;
        }

        try
        {
            IsBusy = true;
            await _service.IssueAsync(part.Id, quantity, Recipient, date);

            StatusMessage = $"Выдано: {part.Name} — {quantity} {part.Unit}, получатель: {Recipient.Trim()}.";
            QuantityText = "1";

            // обновляем остатки и подсказки получателей
            var stock = await _service.GetStockAsync();
            _stockByPart.Clear();
            foreach (var row in stock)
            {
                _stockByPart[row.PartId] = row.Quantity;
            }

            foreach (var name in await _service.GetRecipientsAsync())
            {
                if (!Recipients.Contains(name))
                {
                    Recipients.Add(name);
                }
            }

            UpdateStockInfo();
            IssueCommand.NotifyCanExecuteChanged();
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

    partial void OnQuantityTextChanged(string value)
    {
        UpdateStockInfo();
        IssueCommand.NotifyCanExecuteChanged();
    }

    private int AvailableFor(int partId) => _stockByPart.TryGetValue(partId, out var quantity) ? quantity : 0;

    private void UpdateStockInfo()
    {
        if (Picker.SelectedPart is not { } part)
        {
            CurrentStockText = "Деталь не выбрана";
            WarningMessage = string.Empty;
            return;
        }

        var available = AvailableFor(part.Id);
        CurrentStockText = $"В наличии: {available} {part.Unit}";

        WarningMessage = TryReadQuantity(out var quantity) && quantity > available
            ? $"Недостаточно на складе: в наличии {available} {part.Unit}, запрошено {quantity} {part.Unit}."
            : string.Empty;
    }

    private bool TryReadQuantity(out int quantity)
    {
        quantity = 0;
        var text = (QuantityText ?? string.Empty).Trim();
        return int.TryParse(text, out quantity) && quantity > 0;
    }
}
