using CreditoService.Domain;
using CreditoService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CreditoService.Tests;

[TestClass]
public class CreditoRepositoryTests
{
    private CreditoDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<CreditoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new CreditoDbContext(options);
    }

    [TestMethod]
    public async Task AddAndGetByNumeroCredito_Works()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var credito = new Credito
        {
            NumeroCredito = "123456",
            NumeroNfse = "7891011",
            DataConstituicao = new DateTime(2024, 2, 25),
            ValorIssqn = 1500.75m,
            TipoCredito = "ISSQN",
            SimplesNacional = true,
            Aliquota = 5.0m,
            ValorFaturado = 30000.00m,
            ValorDeducao = 5000.00m,
            BaseCalculo = 25000.00m
        };

        await repo.AddAsync(credito);

        var fetched = await repo.GetByNumeroCreditoAsync("123456");

        Assert.IsNotNull(fetched);
        Assert.AreEqual("123456", fetched!.NumeroCredito);
    }

    [TestMethod]
    public async Task GetByNumeroCredito_ReturnsNull_WhenNotFound()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var fetched = await repo.GetByNumeroCreditoAsync("999999");

        Assert.IsNull(fetched);
    }

    [TestMethod]
    public async Task GetByNumeroNfse_ReturnsList_WhenFound()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var credito1 = new Credito
        {
            NumeroCredito = "123456",
            NumeroNfse = "7891011",
            DataConstituicao = new DateTime(2024, 2, 25),
            ValorIssqn = 1500.75m,
            TipoCredito = "ISSQN",
            SimplesNacional = true,
            Aliquota = 5.0m,
            ValorFaturado = 30000.00m,
            ValorDeducao = 5000.00m,
            BaseCalculo = 25000.00m
        };

        var credito2 = new Credito
        {
            NumeroCredito = "789012",
            NumeroNfse = "7891011",
            DataConstituicao = new DateTime(2024, 2, 26),
            ValorIssqn = 1200.50m,
            TipoCredito = "ISSQN",
            SimplesNacional = false,
            Aliquota = 4.5m,
            ValorFaturado = 25000.00m,
            ValorDeducao = 4000.00m,
            BaseCalculo = 21000.00m
        };

        await repo.AddAsync(credito1);
        await repo.AddAsync(credito2);

        var fetched = await repo.GetByNumeroNfseAsync("7891011");

        Assert.IsNotNull(fetched);
        Assert.AreEqual(2, fetched.Count);
        Assert.IsTrue(fetched.Any(c => c.NumeroCredito == "123456"));
        Assert.IsTrue(fetched.Any(c => c.NumeroCredito == "789012"));
    }

    [TestMethod]
    public async Task GetByNumeroNfse_ReturnsEmptyList_WhenNotFound()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var fetched = await repo.GetByNumeroNfseAsync("9999999");

        Assert.IsNotNull(fetched);
        Assert.AreEqual(0, fetched.Count);
    }

    [TestMethod]
    public async Task Add_SavesAllPropertiesCorrectly()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var dataConstituicao = new DateTime(2024, 1, 15);
        var credito = new Credito
        {
            NumeroCredito = "654321",
            NumeroNfse = "1122334",
            DataConstituicao = dataConstituicao,
            ValorIssqn = 800.50m,
            TipoCredito = "Outros",
            SimplesNacional = true,
            Aliquota = 3.5m,
            ValorFaturado = 20000.00m,
            ValorDeducao = 3000.00m,
            BaseCalculo = 17000.00m
        };

        await repo.AddAsync(credito);

        var fetched = await repo.GetByNumeroCreditoAsync("654321");

        Assert.IsNotNull(fetched);
        Assert.AreEqual("654321", fetched!.NumeroCredito);
        Assert.AreEqual("1122334", fetched.NumeroNfse);
        Assert.AreEqual(dataConstituicao, fetched.DataConstituicao);
        Assert.AreEqual(800.50m, fetched.ValorIssqn);
        Assert.AreEqual("Outros", fetched.TipoCredito);
        Assert.IsTrue(fetched.SimplesNacional);
        Assert.AreEqual(3.5m, fetched.Aliquota);
        Assert.AreEqual(20000.00m, fetched.ValorFaturado);
        Assert.AreEqual(3000.00m, fetched.ValorDeducao);
        Assert.AreEqual(17000.00m, fetched.BaseCalculo);
    }

    [TestMethod]
    public async Task GetByNumeroNfse_ReturnsOnlyMatchingNfse()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var credito1 = new Credito
        {
            NumeroCredito = "111111",
            NumeroNfse = "NFSE001",
            DataConstituicao = new DateTime(2024, 1, 1),
            ValorIssqn = 1000m,
            TipoCredito = "ISSQN",
            SimplesNacional = true,
            Aliquota = 5.0m,
            ValorFaturado = 20000m,
            ValorDeducao = 0m,
            BaseCalculo = 20000m
        };

        var credito2 = new Credito
        {
            NumeroCredito = "222222",
            NumeroNfse = "NFSE002",
            DataConstituicao = new DateTime(2024, 1, 2),
            ValorIssqn = 2000m,
            TipoCredito = "ISSQN",
            SimplesNacional = false,
            Aliquota = 6.0m,
            ValorFaturado = 30000m,
            ValorDeducao = 0m,
            BaseCalculo = 30000m
        };

        var credito3 = new Credito
        {
            NumeroCredito = "333333",
            NumeroNfse = "NFSE001",
            DataConstituicao = new DateTime(2024, 1, 3),
            ValorIssqn = 1500m,
            TipoCredito = "Outros",
            SimplesNacional = true,
            Aliquota = 4.0m,
            ValorFaturado = 25000m,
            ValorDeducao = 0m,
            BaseCalculo = 25000m
        };

        await repo.AddAsync(credito1);
        await repo.AddAsync(credito2);
        await repo.AddAsync(credito3);

        var fetched = await repo.GetByNumeroNfseAsync("NFSE001");

        Assert.IsNotNull(fetched);
        Assert.AreEqual(2, fetched.Count);
        Assert.IsTrue(fetched.All(c => c.NumeroNfse == "NFSE001"));
        Assert.IsTrue(fetched.Any(c => c.NumeroCredito == "111111"));
        Assert.IsTrue(fetched.Any(c => c.NumeroCredito == "333333"));
        Assert.IsFalse(fetched.Any(c => c.NumeroCredito == "222222"));
    }

    [TestMethod]
    public async Task Add_MultipleCredits_CanBeRetrievedIndependently()
    {
        using var context = CreateInMemoryContext();
        var repo = new CreditoRepository(context);

        var credito1 = new Credito
        {
            NumeroCredito = "AAA111",
            NumeroNfse = "NFSE001",
            DataConstituicao = new DateTime(2024, 1, 1),
            ValorIssqn = 1000m,
            TipoCredito = "ISSQN",
            SimplesNacional = true,
            Aliquota = 5.0m,
            ValorFaturado = 20000m,
            ValorDeducao = 0m,
            BaseCalculo = 20000m
        };

        var credito2 = new Credito
        {
            NumeroCredito = "BBB222",
            NumeroNfse = "NFSE002",
            DataConstituicao = new DateTime(2024, 1, 2),
            ValorIssqn = 2000m,
            TipoCredito = "ISSQN",
            SimplesNacional = false,
            Aliquota = 6.0m,
            ValorFaturado = 30000m,
            ValorDeducao = 0m,
            BaseCalculo = 30000m
        };

        await repo.AddAsync(credito1);
        await repo.AddAsync(credito2);

        var fetched1 = await repo.GetByNumeroCreditoAsync("AAA111");
        var fetched2 = await repo.GetByNumeroCreditoAsync("BBB222");

        Assert.IsNotNull(fetched1);
        Assert.IsNotNull(fetched2);
        Assert.AreEqual("AAA111", fetched1!.NumeroCredito);
        Assert.AreEqual("BBB222", fetched2!.NumeroCredito);
        Assert.AreNotEqual(fetched1.NumeroCredito, fetched2.NumeroCredito);
    }
}


