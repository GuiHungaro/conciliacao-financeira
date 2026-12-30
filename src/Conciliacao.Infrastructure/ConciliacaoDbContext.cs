using Conciliacao.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Conciliacao.Infrastructure;

public sealed class ConciliacaoDbContext(DbContextOptions<ConciliacaoDbContext> opcoes) : DbContext(opcoes)
{
    public DbSet<LinhaDoExtrato> Extrato => Set<LinhaDoExtrato>();
    public DbSet<Lancamento> Lancamentos => Set<Lancamento>();
    public DbSet<ResultadoDaConciliacao> Conciliacoes => Set<ResultadoDaConciliacao>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        MapearMovimento(modelo.Entity<LinhaDoExtrato>().ToTable("extrato"));
        MapearMovimento(modelo.Entity<Lancamento>().ToTable("lancamentos"));

        modelo.Entity<ResultadoDaConciliacao>(c =>
        {
            c.ToTable("conciliacoes");
            c.Property(x => x.Id).ValueGeneratedNever();
            c.HasIndex(x => x.CriadaEm);
            c.HasMany(x => x.Itens).WithOne().HasForeignKey("ConciliacaoId").IsRequired();
            c.Navigation(x => x.Itens).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelo.Entity<ItemConciliado>(i =>
        {
            i.ToTable("itens_conciliados");
            i.Property(x => x.Id).ValueGeneratedNever();
            i.HasOne(x => x.Extrato).WithMany().HasForeignKey("ExtratoId").OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Lancamento).WithMany().HasForeignKey("LancamentoId").OnDelete(DeleteBehavior.Restrict);
            i.Property(x => x.Situacao).HasConversion<string>().HasMaxLength(20);
            i.Property(x => x.Motivo).HasConversion<string>().HasMaxLength(30);
            i.Property(x => x.Regra).HasMaxLength(80);
            i.Property(x => x.Justificativa).HasMaxLength(ItemConciliado.TamanhoMaximoDaJustificativa);
            // Se duas pessoas resolverem a mesma divergência juntas, só a primeira grava.
            i.Property(x => x.ResolvidaEm).IsConcurrencyToken();
            i.Ignore(x => x.Valor);
            i.Ignore(x => x.Resolvida);
        });
    }

    private static void MapearMovimento<T>(EntityTypeBuilder<T> movimento) where T : Movimento
    {
        movimento.Property(x => x.Id).ValueGeneratedNever();
        movimento.Property(x => x.IdExterno).HasMaxLength(60);
        movimento.HasIndex(x => x.IdExterno).IsUnique();
        movimento.Property(x => x.Documento).HasMaxLength(60);
        movimento.Property(x => x.Descricao).HasMaxLength(200);
        movimento.Property(x => x.Valor).HasPrecision(18, 2);
    }
}
