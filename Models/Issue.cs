namespace учёт_склада.Models;

/// история выдачи (таблица Issues). Только INSERT
public class Issue
{
    public int Id { get; set; }

    public int PartId { get; set; }

    public Part? Part { get; set; }

    /// выданное количество
    public int Quantity { get; set; }

    /// получатель
    public string Recipient { get; set; } = string.Empty;

    /// дата выдачи
    public DateTime IssueDate { get; set; }
}
