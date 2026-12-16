using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using учёт_склада.Models;

namespace учёт_склада.ViewModels;

/// переиспользуемая часть экранов Приёмка и Выдача список деталей с поиском
/// поиск по названию и артикулу без учёта регистра в том числе для кириллицы

public partial class PartPicker : ObservableObject
{
    private readonly List<Part> _all = new();
    private bool _suppressSearch;

    public PartPicker()
    {
        PartsView = CollectionViewSource.GetDefaultView(Parts);
        PartsView.Filter = Matches;
    }

    /// полный справочник деталей
    public ObservableCollection<Part> Parts { get; } = new();

    /// отфильтрованное представление его и показывает ComboBox
    public ICollectionView PartsView { get; }

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private Part? selectedPart;

    /// загружает справочник и по возможности восстанавливает выбор
    public void SetParts(IEnumerable<Part> parts, int? selectPartId = null)
    {
        var targetId = selectPartId ?? SelectedPart?.Id;

        _all.Clear();
        _all.AddRange(parts);

        // сбрасываем поиск чтобы выбранная деталь точно была видна в списке
        _suppressSearch = true;
        SearchText = string.Empty;
        _suppressSearch = false;

        Parts.Clear();
        foreach (var part in _all)
        {
            Parts.Add(part);
        }

        PartsView.Refresh();

        SelectedPart = targetId is int id ? GetById(id) : PartsView.Cast<Part>().FirstOrDefault();
    }

    public Part? GetById(int partId) => _all.FirstOrDefault(p => p.Id == partId);

    partial void OnSearchTextChanged(string value)
    {
        if (_suppressSearch)
        {
            return;
        }

        PartsView.Refresh();
    }

    partial void OnSelectedPartChanged(Part? value)
    {
        // после выбора очищаем поиск чтобы список снова показывал все детали
        if (value is null || string.IsNullOrEmpty(SearchText))
        {
            return;
        }

        _suppressSearch = true;
        SearchText = string.Empty;
        _suppressSearch = false;
        PartsView.Refresh();
    }

    private bool Matches(object item)
    {
        if (item is not Part part)
        {
            return false;
        }

        var query = SearchText.Trim();
        if (query.Length == 0)
        {
            return true;
        }

        return part.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
               || (part.Article ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
