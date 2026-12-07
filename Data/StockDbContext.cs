using Microsoft.EntityFrameworkCore;

namespace ControleEstoque.Data;

public sealed class StockDbContext(DbContextOptions<StockDbContext> options) : DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();

    public DbSet<Insumo> Insumos => Set<Insumo>();

    public DbSet<Movimentacao> Movimentacoes => Set<Movimentacao>();

    public DbSet<MovimentacaoItem> MovimentacaoItens => Set<MovimentacaoItem>();

    public DbSet<Entregador> Entregadores => Set<Entregador>();

    public DbSet<EscalaEntrega> Escalas => Set<EscalaEntrega>();

    public DbSet<AgendaItem> AgendaItens => Set<AgendaItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("categorias");
            entity.HasKey(categoria => categoria.Id);
            entity.Property(categoria => categoria.Id).HasColumnName("id");
            entity.Property(categoria => categoria.Nome)
                .HasColumnName("nome")
                .HasMaxLength(100)
                .IsRequired();
            entity.HasIndex(categoria => categoria.Nome)
                .HasDatabaseName("ix_categorias_nome")
                .IsUnique();
        });

        modelBuilder.Entity<Insumo>(entity =>
        {
            entity.ToTable("insumos");
            entity.HasKey(insumo => insumo.Id);
            entity.Property(insumo => insumo.Id).HasColumnName("id");
            entity.Property(insumo => insumo.Nome)
                .HasColumnName("nome")
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(insumo => insumo.CategoriaId).HasColumnName("categoria_id");
            entity.Property(insumo => insumo.ValorUnitario)
                .HasColumnName("valor_unitario")
                .HasPrecision(12, 2);
            entity.Property(insumo => insumo.Quantidade).HasColumnName("quantidade");
            entity.Property(insumo => insumo.CriadoEm)
                .HasColumnName("criado_em")
                .HasColumnType("timestamp without time zone");
            entity.HasOne(insumo => insumo.Categoria)
                .WithMany(categoria => categoria.Insumos)
                .HasForeignKey(insumo => insumo.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(insumo => insumo.Nome).HasDatabaseName("ix_insumos_nome");
        });

        modelBuilder.Entity<Movimentacao>(entity =>
        {
            entity.ToTable("movimentacoes");
            entity.HasKey(movimentacao => movimentacao.Id);
            entity.Property(movimentacao => movimentacao.Id).HasColumnName("id");
            entity.Property(movimentacao => movimentacao.OcorridoEm)
                .HasColumnName("ocorrido_em")
                .HasColumnType("timestamp without time zone");
            entity.Property(movimentacao => movimentacao.Entrada).HasColumnName("entrada");
            entity.Property(movimentacao => movimentacao.Motivo)
                .HasColumnName("motivo")
                .HasMaxLength(60)
                .IsRequired();
            entity.Property(movimentacao => movimentacao.Observacao)
                .HasColumnName("observacao")
                .HasMaxLength(250)
                .IsRequired();
            entity.HasIndex(movimentacao => movimentacao.OcorridoEm)
                .HasDatabaseName("ix_movimentacoes_ocorrido_em");
        });

        modelBuilder.Entity<MovimentacaoItem>(entity =>
        {
            entity.ToTable("movimentacao_itens");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id");
            entity.Property(item => item.MovimentacaoId).HasColumnName("movimentacao_id");
            entity.Property(item => item.InsumoId).HasColumnName("insumo_id");
            entity.Property(item => item.NomeInsumo)
                .HasColumnName("nome_insumo")
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(item => item.CategoriaId).HasColumnName("categoria_id");
            entity.Property(item => item.ValorUnitario)
                .HasColumnName("valor_unitario")
                .HasPrecision(12, 2);
            entity.Property(item => item.Quantidade).HasColumnName("quantidade");
            entity.HasOne(item => item.Movimentacao)
                .WithMany(movimentacao => movimentacao.Itens)
                .HasForeignKey(item => item.MovimentacaoId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => item.MovimentacaoId)
                .HasDatabaseName("ix_movimentacao_itens_movimentacao_id");
        });

        modelBuilder.Entity<Entregador>(entity =>
        {
            entity.ToTable("entregadores");
            entity.HasKey(entregador => entregador.Id);
            entity.Property(entregador => entregador.Id).HasColumnName("id");
            entity.Property(entregador => entregador.Nome)
                .HasColumnName("nome")
                .HasMaxLength(80)
                .IsRequired();
            entity.HasIndex(entregador => entregador.Nome)
                .HasDatabaseName("ix_entregadores_nome")
                .IsUnique();
        });

        modelBuilder.Entity<EscalaEntrega>(entity =>
        {
            entity.ToTable("escala_entregas");
            entity.HasKey(escala => escala.Id);
            entity.Property(escala => escala.Id).HasColumnName("id");
            entity.Property(escala => escala.Data)
                .HasColumnName("data")
                .HasColumnType("date");
            entity.Property(escala => escala.Entregador)
                .HasColumnName("entregador")
                .HasMaxLength(80)
                .IsRequired();
            entity.Property(escala => escala.Turno)
                .HasColumnName("turno")
                .HasMaxLength(10)
                .IsRequired();
            entity.HasIndex(escala => escala.Data)
                .HasDatabaseName("ix_escala_entregas_data");
        });

        modelBuilder.Entity<AgendaItem>(entity =>
        {
            entity.ToTable("agenda_itens");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id");
            entity.Property(item => item.Tarefa).HasColumnName("tarefa");
            entity.Property(item => item.Data)
                .HasColumnName("data")
                .HasColumnType("date");
            entity.Property(item => item.Titulo)
                .HasColumnName("titulo")
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(item => item.Horario)
                .HasColumnName("horario")
                .HasColumnType("time without time zone");
            entity.Property(item => item.Observacoes)
                .HasColumnName("observacoes")
                .HasMaxLength(300)
                .IsRequired();
            entity.Property(item => item.Participantes)
                .HasColumnName("participantes")
                .HasColumnType("text[]");
            entity.HasIndex(item => new { item.Tarefa, item.Data })
                .HasDatabaseName("ix_agenda_itens_tarefa_data");
        });
    }
}

public sealed class Categoria
{
    public Guid Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public List<Insumo> Insumos { get; set; } = [];
}

public sealed class Insumo
{
    public Guid Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public Guid CategoriaId { get; set; }

    public Categoria Categoria { get; set; } = null!;

    public decimal ValorUnitario { get; set; }

    public int Quantidade { get; set; }

    public DateTime CriadoEm { get; set; }
}

public sealed class Movimentacao
{
    public Guid Id { get; set; }

    public DateTime OcorridoEm { get; set; }

    public bool Entrada { get; set; }

    public string Motivo { get; set; } = string.Empty;

    public string Observacao { get; set; } = string.Empty;

    public List<MovimentacaoItem> Itens { get; set; } = [];
}

public sealed class MovimentacaoItem
{
    public Guid Id { get; set; }

    public Guid MovimentacaoId { get; set; }

    public Movimentacao Movimentacao { get; set; } = null!;

    public Guid InsumoId { get; set; }

    public string NomeInsumo { get; set; } = string.Empty;

    public Guid CategoriaId { get; set; }

    public decimal ValorUnitario { get; set; }

    public int Quantidade { get; set; }
}

public sealed class Entregador
{
    public Guid Id { get; set; }

    public string Nome { get; set; } = string.Empty;
}

public sealed class EscalaEntrega
{
    public Guid Id { get; set; }

    public DateTime Data { get; set; }

    public string Entregador { get; set; } = string.Empty;

    public string Turno { get; set; } = "Dia";
}

public sealed class AgendaItem
{
    public Guid Id { get; set; }

    public bool Tarefa { get; set; }

    public DateTime Data { get; set; }

    public string Titulo { get; set; } = string.Empty;

    public TimeOnly? Horario { get; set; }

    public string Observacoes { get; set; } = string.Empty;

    public List<string> Participantes { get; set; } = [];
}
