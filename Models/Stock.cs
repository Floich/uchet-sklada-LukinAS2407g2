namespace учёт_склада.Models;


/// тек остатки таблица Stock одна запись на деталь.
/// таблица производная приложение поддерживает её при каждой операции
public class Stock
{
    /// первичный ключ и внешний ключ на Parts
    public int PartId { get; set; }

    public Part? Part { get; set; }

    /// текущее количество по умолч 0
    public int Quantity { get; set; }

    /// дата и время последнего изменения остатка
    public DateTime LastUpdated { get; set; }
}
