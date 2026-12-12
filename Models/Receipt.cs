namespace учёт_склада.Models;


/// история приёмки таблица Receipts только INSERT

public class Receipt
{
    public int Id { get; set; }

    public int PartId { get; set; }

    public Part? Part { get; set; }

    /// принятое количество
    public int Quantity { get; set; }

    /// дата приёмки
    public DateTime ReceiptDate { get; set; }
}
