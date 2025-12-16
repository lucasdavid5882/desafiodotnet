using CreditoService.Domain;
using Microsoft.EntityFrameworkCore;

namespace CreditoService.Infrastructure;

public class CreditoDbContext : DbContext
{
    public CreditoDbContext(DbContextOptions<CreditoDbContext> options) : base(options)
    {
    }

    public DbSet<Credito> Creditos => Set<Credito>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Credito>();

        entity.ToTable("credito");

        entity.HasKey(c => c.Id);

        entity.Property(c => c.Id)
            .HasColumnName("id");

        entity.Property(c => c.NumeroCredito)
            .HasColumnName("numero_credito")
            .HasMaxLength(50)
            .IsRequired();

        entity.Property(c => c.NumeroNfse)
            .HasColumnName("numero_nfse")
            .HasMaxLength(50)
            .IsRequired();

        entity.Property(c => c.DataConstituicao)
            .HasColumnName("data_constituicao")
            .IsRequired();

        entity.Property(c => c.ValorIssqn)
            .HasColumnName("valor_issqn")
            .HasColumnType("decimal(15,2)")
            .IsRequired();

        entity.Property(c => c.TipoCredito)
            .HasColumnName("tipo_credito")
            .HasMaxLength(50)
            .IsRequired();

        entity.Property(c => c.SimplesNacional)
            .HasColumnName("simples_nacional")
            .IsRequired();

        entity.Property(c => c.Aliquota)
            .HasColumnName("aliquota")
            .HasColumnType("decimal(5,2)")
            .IsRequired();

        entity.Property(c => c.ValorFaturado)
            .HasColumnName("valor_faturado")
            .HasColumnType("decimal(15,2)")
            .IsRequired();

        entity.Property(c => c.ValorDeducao)
            .HasColumnName("valor_deducao")
            .HasColumnType("decimal(15,2)")
            .IsRequired();

        entity.Property(c => c.BaseCalculo)
            .HasColumnName("base_calculo")
            .HasColumnType("decimal(15,2)")
            .IsRequired();
    }
}


