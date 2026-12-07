using ControleEstoque.Data;
using Microsoft.EntityFrameworkCore;

namespace ControleEstoque.Services;

public sealed class StockInventory(IDbContextFactory<StockDbContext> dbFactory)
{
    private readonly List<StockItem> _items = [];
    private readonly List<StockCategory> _categories = [];

    public IReadOnlyList<StockItem> Items => _items;

    public IReadOnlyList<StockCategory> Categories => _categories;

    public decimal TotalValue => _items.Sum(item => item.Value * item.Quantity);

    public long TotalQuantity => _items.Sum(item => (long)item.Quantity);

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var categories = await db.Categorias
            .AsNoTracking()
            .OrderBy(category => category.Nome)
            .Select(category => new StockCategory(category.Id, category.Nome))
            .ToListAsync(cancellationToken);
        var items = await db.Insumos
            .AsNoTracking()
            .OrderBy(insumo => insumo.Nome)
            .Select(insumo => new StockItem(
                insumo.Id,
                insumo.Nome,
                insumo.CategoriaId,
                insumo.Categoria.Nome,
                insumo.ValorUnitario,
                insumo.Quantidade))
            .ToListAsync(cancellationToken);

        _categories.Clear();
        _categories.AddRange(categories);
        _items.Clear();
        _items.AddRange(items);
    }

    public async Task<bool> AddCategoryAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalizedName = name.Trim();
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var alreadyExists = await db.Categorias
            .AnyAsync(
                category => category.Nome.ToLower() == normalizedName.ToLower(),
                cancellationToken);
        if (alreadyExists)
        {
            return false;
        }

        db.Categorias.Add(new Categoria
        {
            Id = Guid.NewGuid(),
            Nome = normalizedName
        });
        await db.SaveChangesAsync(cancellationToken);
        await LoadAsync(cancellationToken);
        return true;
    }

    public async Task AddItemAsync(
        string name,
        Guid categoryId,
        decimal value,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var categoryExists = await db.Categorias
            .AnyAsync(category => category.Id == categoryId, cancellationToken);
        if (!categoryExists)
        {
            throw new InvalidOperationException("A categoria selecionada não está cadastrada.");
        }

        db.Insumos.Add(new Insumo
        {
            Id = Guid.NewGuid(),
            Nome = name.Trim(),
            CategoriaId = categoryId,
            ValorUnitario = value,
            Quantidade = 0,
            CriadoEm = DateTime.Now
        });
        await db.SaveChangesAsync(cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task<bool> RemoveItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var removed = await db.Insumos
            .Where(insumo => insumo.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        if (removed == 0)
        {
            return false;
        }

        await LoadAsync(cancellationToken);
        return true;
    }

    internal static (bool Success, string Error) ApplyMovement(
        IReadOnlyDictionary<Guid, Insumo> items,
        IReadOnlyDictionary<Guid, long> quantities,
        bool isEntry)
    {
        foreach (var (itemId, amount) in quantities)
        {
            if (!items.TryGetValue(itemId, out var item))
            {
                return (false, "Um dos insumos selecionados não está mais cadastrado.");
            }

            if (amount <= 0)
            {
                return (false, "A quantidade movimentada deve ser maior que zero.");
            }

            var updatedQuantity = isEntry ? item.Quantidade + amount : item.Quantidade - amount;
            if (updatedQuantity < 0)
            {
                return (false, $"Estoque insuficiente para o insumo \"{item.Nome}\".");
            }

            if (updatedQuantity > int.MaxValue)
            {
                return (false, $"A quantidade do insumo \"{item.Nome}\" excede o limite permitido.");
            }

            item.Quantidade = (int)updatedQuantity;
        }

        return (true, string.Empty);
    }
}

public sealed record StockCategory(Guid Id, string Name);

public sealed record StockItem(Guid Id, string Name, Guid CategoryId, string CategoryName, decimal Value, int Quantity);
