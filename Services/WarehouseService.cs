using Microsoft.EntityFrameworkCore;
using учёт_склада.Data;
using учёт_склада.Models;

namespace учёт_склада.Services;


/// вся работа с базой тут
/// экраны (ViewModel) не знают про EF Core просто дергают методы этого сервиса
/// правила из ТЗ которые здесь реализованы
///  * приёмка увеличивает остаток выдача уменьшает
///  * нельзя выдать больше чем есть на складе
///  * остаток и запись в историю меняются в одной транзакции (атомарно)
///  * история только пополняется INSERT никаких UPDATE и DELETE

public sealed class WarehouseService
{
    private readonly string _databasePath;

    public WarehouseService(string? databasePath = null)
    {
        _databasePath = string.IsNullOrWhiteSpace(databasePath)
            ? WarehouseContext.DefaultDatabasePath
            : databasePath;
    }

    public string DatabasePath => _databasePath;

    /// создаёт файл базы и таблицы если их ещё нет
    public void EnsureCreated() => Db.EnsureCreated(_databasePath);

    private WarehouseContext CreateContext() => new(_databasePath);



    /// остатки по всем деталям выборка из Stock с Include на Parts
    /// деталь у которой строки остатка ещё нет тоже попадает в список но с нулём
    public async Task<List<StockRow>> GetStockAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var stocks = await db.Stocks
            .AsNoTracking()
            .Include(s => s.Part)
            .Where(s => s.Part != null)
            .ToListAsync(cancellationToken);

        var rows = stocks
            .Select(s => new StockRow
            {
                PartId = s.PartId,
                Name = s.Part!.Name,
                Article = s.Part.Article,
                Unit = s.Part.Unit,
                Quantity = s.Quantity,
                LastUpdated = s.LastUpdated
            })
            .ToList();

        // страховка если у детали почему то нет строки в Stock показываем её с нулём
        var partsWithoutStock = await db.Parts
            .AsNoTracking()
            .Where(p => !db.Stocks.Any(s => s.PartId == p.Id))
            .ToListAsync(cancellationToken);

        rows.AddRange(partsWithoutStock.Select(p => new StockRow
        {
            PartId = p.Id,
            Name = p.Name,
            Article = p.Article,
            Unit = p.Unit,
            Quantity = 0,
            LastUpdated = null
        }));

        return rows.OrderBy(r => r.Name).ToList();
    }

    /// справочник деталей для выпадающих списков
    public async Task<List<Part>> GetPartsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        return await db.Parts
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    /// получатели из истории выдачи подсказка на форме
    public async Task<List<string>> GetRecipientsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        return await db.Issues
            .AsNoTracking()
            .Select(i => i.Recipient)
            .Where(r => r != string.Empty)
            .Distinct()
            .OrderBy(r => r)
            .ToListAsync(cancellationToken);
    }

    /// история приёмки все записи новые сверху
    public async Task<List<ReceiptRow>> GetReceiptsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var receipts = await db.Receipts
            .AsNoTracking()
            .Include(r => r.Part)
            .OrderByDescending(r => r.ReceiptDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

        return receipts
            .Select(r => new ReceiptRow
            {
                Id = r.Id,
                ReceiptDate = r.ReceiptDate,
                PartName = r.Part?.Name ?? "(удалена)",
                Unit = r.Part?.Unit ?? "шт",
                Quantity = r.Quantity
            })
            .ToList();
    }

    /// история выдачи все записи новые сверху
    public async Task<List<IssueRow>> GetIssuesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var issues = await db.Issues
            .AsNoTracking()
            .Include(i => i.Part)
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.Id)
            .ToListAsync(cancellationToken);

        return issues
            .Select(i => new IssueRow
            {
                Id = i.Id,
                IssueDate = i.IssueDate,
                PartName = i.Part?.Name ?? "(удалена)",
                Unit = i.Part?.Unit ?? "шт",
                Quantity = i.Quantity,
                Recipient = i.Recipient
            })
            .ToList();
    }


    ///изменение данных

    /// новая деталь остаток 0 строка в Stock создаётся сразу
    public async Task<Part> AddPartAsync(string name, string? article, string unit,
                                         CancellationToken cancellationToken = default)
    {
        name = (name ?? string.Empty).Trim();
        article = string.IsNullOrWhiteSpace(article) ? null : article.Trim();
        unit = string.IsNullOrWhiteSpace(unit) ? "шт" : unit.Trim();

        if (name.Length == 0)
        {
            throw new DomainException("Название детали не может быть пустым.");
        }

        await using var db = CreateContext();

        var duplicate = await db.Parts
            .AsNoTracking()
            .AnyAsync(p => p.Name == name && p.Article == article, cancellationToken);

        if (duplicate)
        {
            throw new DomainException($"Деталь «{name}» с таким артикулом уже есть в справочнике.");
        }

        var part = new Part { Name = name, Article = article, Unit = unit };
        db.Parts.Add(part);
        db.Stocks.Add(new Stock { Part = part, Quantity = 0, LastUpdated = DateTime.Now });
        await db.SaveChangesAsync(cancellationToken);

        return part;
    }

    /// приёмка в одной транзакции запись в Receipts + увеличение остатка в Stock
    public async Task<Receipt> ReceiveAsync(int partId, int quantity, DateTime receiptDate,
                                            CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            throw new DomainException("Количество должно быть целым положительным числом.");
        }

        await using var db = CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == partId, cancellationToken)
                       ?? throw new DomainException("Выбранная деталь не найдена в справочнике.");

            var stock = await db.Stocks.FirstOrDefaultAsync(s => s.PartId == partId, cancellationToken);
            if (stock is null)
            {
                // деталь новая остатка ещё нет начинаем с нуля
                stock = new Stock { PartId = partId, Quantity = 0 };
                db.Stocks.Add(stock);
            }

            stock.Quantity += quantity;
            stock.LastUpdated = DateTime.Now;

            var receipt = new Receipt
            {
                PartId = part.Id,
                Quantity = quantity,
                ReceiptDate = receiptDate.Date
            };
            db.Receipts.Add(receipt);

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return receipt;
        }
        catch
        {
            // любая ошибка откат данные остаются в исходном состоянии
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// выдача в одной транзакции проверка остатка запись в Issues и минус остаток
    /// если деталей не хватает кидаем DomainException и транзакция откатывается
    public async Task<Issue> IssueAsync(int partId, int quantity, string recipient, DateTime issueDate,
                                        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            throw new DomainException("Количество должно быть целым положительным числом.");
        }

        recipient = (recipient ?? string.Empty).Trim();
        if (recipient.Length == 0)
        {
            throw new DomainException("Укажите получателя деталей.");
        }

        await using var db = CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var part = await db.Parts.FirstOrDefaultAsync(p => p.Id == partId, cancellationToken)
                       ?? throw new DomainException("Выбранная деталь не найдена в справочнике.");

            var stock = await db.Stocks.FirstOrDefaultAsync(s => s.PartId == partId, cancellationToken);

            var available = stock?.Quantity ?? 0;
            if (available < quantity)
            {
                throw new DomainException(
                    $"Недостаточно деталей «{part.Name}» на складе: в наличии {available} {part.Unit}, " +
                    $"требуется {quantity} {part.Unit}.");
            }

            stock!.Quantity -= quantity;
            stock.LastUpdated = DateTime.Now;

            var issue = new Issue
            {
                PartId = part.Id,
                Quantity = quantity,
                Recipient = recipient,
                IssueDate = issueDate.Date
            };
            db.Issues.Add(issue);

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return issue;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
