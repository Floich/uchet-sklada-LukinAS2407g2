namespace учёт_склада.Services;

/// ошибка бизнес правила текст можно показывать пользователю как есть
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
