using ControleEstoque.Data;
using Microsoft.EntityFrameworkCore;

namespace ControleEstoque.Services;

public sealed class StockMovementService(
    StockInventory inventory,
    IDbContextFactory<StockDbContext> dbFactory)
{
    private readonly List<StockMovement> _movements = [];

    public IReadOnlyList<StockMovement> Movements => _movements;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var movements = await db.Movimentacoes
            .AsNoTracking()
            .Include(movement => movement.Itens)
            .OrderByDescending(movement => movement.OcorridoEm)
            .ToListAsync(cancellationToken);

        _movements.Clear();
        _movements.AddRange(movements.Select(movement => new StockMovement(
            movement.Id,
            movement.OcorridoEm,
            movement.Entrada,
            movement.Motivo,
            movement.Observacao,
            movement.Itens
                .OrderBy(item => item.NomeInsumo)
                .Select(item => new StockMovementLine(
                    item.InsumoId,
                    item.NomeInsumo,
                    item.CategoriaId,
                    item.ValorUnitario,
                    item.Quantidade))
                .ToArray())));
    }

    public WeeklyCmv CalculatePreviousWeekCmv(
        DateTime referenceDate,
        decimal? purchases,
        decimal? revenue)
    {
        var daysSinceTuesday = ((int)referenceDate.DayOfWeek - (int)DayOfWeek.Tuesday + 7) % 7;
        var thisWeekStart = referenceDate.Date.AddDays(-daysSinceTuesday);
        var periodStart = thisWeekStart.AddDays(-7);
        var periodEndExclusive = thisWeekStart;

        var movementChangesAfterPeriodStart = _movements
            .Where(movement => movement.OccurredAt >= periodStart)
            .Sum(GetSignedValue);
        var movementChangesAfterPeriodEnd = _movements
            .Where(movement => movement.OccurredAt >= periodEndExclusive)
            .Sum(GetSignedValue);
        var startingInventory = inventory.TotalValue - movementChangesAfterPeriodStart;
        var endingInventory = inventory.TotalValue - movementChangesAfterPeriodEnd;
        decimal? costOfGoodsSold = purchases is decimal purchaseValue
            ? startingInventory + purchaseValue - endingInventory
            : null;
        decimal? percentage = costOfGoodsSold is decimal cost && revenue is > 0
            ? cost / revenue.Value * 100
            : null;

        return new WeeklyCmv(
            periodStart,
            periodEndExclusive.AddDays(-1),
            startingInventory,
            purchases,
            endingInventory,
            revenue,
            costOfGoodsSold,
            percentage);
    }

    public async Task<(bool Success, string Error)> TryCreateAsync(
        DateTime occurredAt,
        bool isEntry,
        string reason,
        string? observation,
        IReadOnlyCollection<StockMovementLineDraft> lines,
        CancellationToken cancellationToken = default)
    {
        if (lines.Count == 0)
        {
            return (false, "Adicione pelo menos um insumo à movimentação.");
        }

        if (lines.Any(line => line.ItemId == Guid.Empty || line.Quantity <= 0))
        {
            return (false, "Selecione um insumo e informe uma quantidade maior que zero para cada linha.");
        }

        var quantities = new Dictionary<Guid, long>();
        foreach (var line in lines)
        {
            quantities.TryGetValue(line.ItemId, out var currentQuantity);
            quantities[line.ItemId] = currentQuantity + line.Quantity;
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var itemIds = quantities.Keys.ToArray();
        var items = await db.Insumos
            .Where(item => itemIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var (success, error) = StockInventory.ApplyMovement(items, quantities, isEntry);
        if (!success)
        {
            return (false, error);
        }

        var movement = new Movimentacao
        {
            Id = Guid.NewGuid(),
            OcorridoEm = occurredAt,
            Entrada = isEntry,
            Motivo = reason,
            Observacao = observation?.Trim() ?? string.Empty
        };

        foreach (var (itemId, quantity) in quantities)
        {
            var item = items[itemId];
            movement.Itens.Add(new MovimentacaoItem
            {
                Id = Guid.NewGuid(),
                InsumoId = item.Id,
                NomeInsumo = item.Nome,
                CategoriaId = item.CategoriaId,
                ValorUnitario = item.ValorUnitario,
                Quantidade = (int)quantity
            });
        }

        db.Movimentacoes.Add(movement);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await LoadAsync(cancellationToken);
        await inventory.LoadAsync(cancellationToken);
        return (true, string.Empty);
    }

    private static decimal GetSignedValue(StockMovement movement) =>
        movement.IsEntry ? movement.TotalValue : -movement.TotalValue;
}

public sealed record WeeklyCmv(
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal StartingInventory,
    decimal? Purchases,
    decimal EndingInventory,
    decimal? Revenue,
    decimal? CostOfGoodsSold,
    decimal? Percentage);

public sealed record StockMovement(
    Guid Id,
    DateTime OccurredAt,
    bool IsEntry,
    string Reason,
    string Observation,
    IReadOnlyList<StockMovementLine> Lines)
{
    public long TotalQuantity => Lines.Sum(line => (long)line.Quantity);

    public decimal TotalValue => Lines.Sum(line => line.UnitValue * line.Quantity);
}

public sealed record StockMovementLine(
    Guid ItemId,
    string ItemName,
    Guid CategoryId,
    decimal UnitValue,
    int Quantity);

public sealed record StockMovementLineDraft(Guid ItemId, int Quantity);
