using System.ComponentModel.DataAnnotations.Schema;

namespace учёт_склада.Models;


/// справочник деталей таблица Parts

public class Part
{
    public int Id { get; set; }

    /// название детали обязат
    public string Name { get; set; } = string.Empty;

    /// артикул мб пустым
    public string? Article { get; set; }

    /// единица измерения по умолч шт
    public string Unit { get; set; } = "шт";

    public Stock? Stock { get; set; }

    public List<Receipt> Receipts { get; set; } = new();

    public List<Issue> Issues { get; set; } = new();

    /// отображение в выпадающих списках не пишется в базу
    [NotMapped]
    public string Display => string.IsNullOrWhiteSpace(Article) ? Name : $"{Name} — {Article}";
}
