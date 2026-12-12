using System.IO;
using Microsoft.EntityFrameworkCore;

namespace учёт_склада.Data;


/// инициализация файла бд
/// вызывается один раз при старте приложения 
/// если файла warehouse.db нет он создаётся вместе со всеми четырьмя таблицами и готов к работе.

public static class Db
{
    /// проверяет наличие файла бд и при необходимости создаёт схему

    public static void EnsureCreated(string? databasePath = null)
    {
        var path = string.IsNullOrWhiteSpace(databasePath)
            ? WarehouseContext.DefaultDatabasePath
            : databasePath;

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var context = new WarehouseContext(path);
        context.Database.EnsureCreated();
    }
}
