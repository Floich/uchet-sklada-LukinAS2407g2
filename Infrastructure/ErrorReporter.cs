using System.Windows;

namespace учёт_склада.Infrastructure;

/// единая точка вывода ошибок
/// любая ошибка доходит до пользователя понятным текстом а не падением программы
public static class ErrorReporter
{
    public static void Show(Exception exception)
    {
        MessageBox.Show(
            Describe(exception),
            "Ошибка",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    public static void ShowInfo(string message, string title = "Готово")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string Describe(Exception exception) => exception switch
    {
        Services.DomainException domain =>
            domain.Message,

        Microsoft.EntityFrameworkCore.DbUpdateException =>
            "Не удалось сохранить изменения в базе данных. Проверьте, что файл warehouse.db не занят другой программой.\n\n" +
            exception.GetBaseException().Message,

        Microsoft.Data.Sqlite.SqliteException =>
            "Ошибка доступа к базе данных warehouse.db. Проверьте, что файл существует и доступен для записи.\n\n" +
            exception.Message,

        UnauthorizedAccessException =>
            "Нет прав на запись в файл warehouse.db. Скопируйте папку с программой туда, где есть права на запись " +
            "(например, в «Документы»), и запустите приложение снова.\n\n" + exception.Message,

        _ =>
            "Непредвиденная ошибка: " + exception.Message
    };
}
