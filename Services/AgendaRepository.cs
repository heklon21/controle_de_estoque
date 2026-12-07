using ControleEstoque.Data;
using Microsoft.EntityFrameworkCore;

namespace ControleEstoque.Services;

public sealed class AgendaRepository(IDbContextFactory<StockDbContext> dbFactory)
{
    public async Task<AgendaSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var shifts = await db.Escalas.AsNoTracking().ToListAsync(cancellationToken);
        var items = await db.AgendaItens.AsNoTracking().ToListAsync(cancellationToken);
        var couriers = await db.Entregadores
            .AsNoTracking()
            .Select(entregador => entregador.Nome)
            .ToListAsync(cancellationToken);

        return new AgendaSnapshot(
            shifts
                .Select(shift => new DeliveryShift
                {
                    Id = shift.Id,
                    Date = shift.Data,
                    Courier = shift.Entregador,
                    Turno = shift.Turno
                })
                .ToArray(),
            items.Where(item => !item.Tarefa).Select(ToAgendaMeeting).ToArray(),
            items.Where(item => item.Tarefa).Select(ToAgendaMeeting).ToArray(),
            couriers
                .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                .ToArray());
    }

    public async Task AddShiftAsync(DeliveryShift shift, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Escalas.Add(new EscalaEntrega
        {
            Id = shift.Id,
            Data = shift.Date.Date,
            Entregador = shift.Courier.Trim(),
            Turno = shift.Turno
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveShiftAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Escalas
            .Where(shift => shift.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task AddAgendaItemsAsync(
        IReadOnlyCollection<AgendaMeeting> items,
        bool isTask,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
        {
            return;
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        foreach (var item in items)
        {
            db.AgendaItens.Add(new AgendaItem
            {
                Id = item.Id,
                Tarefa = isTask,
                Data = item.Date.Date,
                Titulo = item.Title.Trim(),
                Horario = item.Time,
                Observacoes = item.Notes.Trim(),
                Participantes = item.Participants.ToList()
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAgendaItemAsync(
        Guid id,
        string title,
        TimeOnly? time,
        string notes,
        IReadOnlyList<string> participants,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var item = await db.AgendaItens.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);
        if (item is null)
        {
            return;
        }

        item.Titulo = title.Trim();
        item.Horario = time;
        item.Observacoes = notes.Trim();
        item.Participantes = participants.ToList();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAgendaItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.AgendaItens
            .Where(item => item.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task RegisterCourierAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalizedName = name.Trim();
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var alreadyExists = await db.Entregadores
            .AnyAsync(
                entregador => entregador.Nome.ToLower() == normalizedName.ToLower(),
                cancellationToken);
        if (alreadyExists)
        {
            return;
        }

        db.Entregadores.Add(new Entregador
        {
            Id = Guid.NewGuid(),
            Nome = normalizedName
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveCourierAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Entregadores
            .Where(entregador => entregador.Nome == name)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task ImportLegacyAsync(
        AgendaSnapshot legacy,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        foreach (var shift in legacy.Shifts)
        {
            db.Escalas.Add(new EscalaEntrega
            {
                Id = shift.Id,
                Data = shift.Date.Date,
                Entregador = shift.Courier.Trim(),
                Turno = string.IsNullOrWhiteSpace(shift.Turno) ? "Dia" : shift.Turno
            });
        }

        foreach (var meeting in legacy.Meetings)
        {
            db.AgendaItens.Add(ToEntity(meeting, isTask: false));
        }

        foreach (var task in legacy.Tasks)
        {
            db.AgendaItens.Add(ToEntity(task, isTask: true));
        }

        foreach (var courier in legacy.Couriers
                     .Where(name => !string.IsNullOrWhiteSpace(name))
                     .Select(name => name.Trim())
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            db.Entregadores.Add(new Entregador
            {
                Id = Guid.NewGuid(),
                Nome = courier
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static AgendaItem ToEntity(AgendaMeeting item, bool isTask) =>
        new()
        {
            Id = item.Id == Guid.Empty ? Guid.NewGuid() : item.Id,
            Tarefa = isTask,
            Data = item.Date.Date,
            Titulo = item.Title.Trim(),
            Horario = item.Time,
            Observacoes = item.Notes.Trim(),
            Participantes = item.Participants.ToList()
        };

    private static AgendaMeeting ToAgendaMeeting(AgendaItem item) =>
        new()
        {
            Id = item.Id,
            Date = item.Data,
            Title = item.Titulo,
            Time = item.Horario,
            Notes = item.Observacoes,
            Participants = item.Participantes.ToList()
        };
}

public sealed record AgendaSnapshot(
    IReadOnlyList<DeliveryShift> Shifts,
    IReadOnlyList<AgendaMeeting> Meetings,
    IReadOnlyList<AgendaMeeting> Tasks,
    IReadOnlyList<string> Couriers);

public sealed class DeliveryShift
{
    public Guid Id { get; set; }

    public DateTime Date { get; set; }

    public string Courier { get; set; } = string.Empty;

    public string Turno { get; set; } = "Dia";
}

public sealed class AgendaMeeting
{
    public Guid Id { get; set; }

    public DateTime Date { get; set; }

    public string Title { get; set; } = string.Empty;

    public TimeOnly? Time { get; set; }

    public string Notes { get; set; } = string.Empty;

    public List<string> Participants { get; set; } = [];
}
