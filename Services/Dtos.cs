namespace учёт_склада.Services;

/// строка экрана склад остаток + данные детали
public sealed class StockRow
{
    public int PartId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Article { get; init; }

    public string Unit { get; init; } = "шт";

    public int Quantity { get; init; }

    /// когда остаток менялся последний раз null если по детали ещё не было операций
    public DateTime? LastUpdated { get; init; }
}

/// строка экрана история приёмки
public sealed class ReceiptRow
{
    public int Id { get; init; }

    public DateTime ReceiptDate { get; init; }

    public string PartName { get; init; } = string.Empty;

    public string Unit { get; init; } = "шт";

    public int Quantity { get; init; }
}

/// строка экрана история выдачи
public sealed class IssueRow
{
    public int Id { get; init; }

    public DateTime IssueDate { get; init; }

    public string PartName { get; init; } = string.Empty;

    public string Unit { get; init; } = "шт";

    public int Quantity { get; init; }

    public string Recipient { get; init; } = string.Empty;
}
