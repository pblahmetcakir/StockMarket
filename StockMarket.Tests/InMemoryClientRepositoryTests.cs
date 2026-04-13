using StockMarket.Backend.Entities;
using StockMarket.Backend.Repositories;
using StockMarket.Types.Shared;

namespace StockMarket.Tests;

public sealed class InMemoryClientRepositoryTests
{
    private static Client MakeClient(double balance, Dictionary<string, int>? positions = null, Dictionary<string, List<LotDto>>? lotsBySymbol = null)
    {
        return new Client
        {
            Id = "Client-001",
            Balance = balance,
            Positions = positions ?? new Dictionary<string, int> { { Company.Apple, 0 } },
            LotsBySymbol = lotsBySymbol ?? new Dictionary<string, List<LotDto>> { { Company.Apple, new List<LotDto>() } }
        };
    }

    [Test]
    public void Get_ReturnsIndependentCopies_ForClientAndReferenceTypes()
    {
        var repo = new InMemoryClientRepository();

        var c1 = repo.Get();
        var c2 = repo.Get();

        Assert.That(c1, Is.Not.SameAs(c2));
        Assert.That(c1.Positions, Is.Not.SameAs(c2.Positions));
        Assert.That(c1.LotsBySymbol, Is.Not.SameAs(c2.LotsBySymbol));

        c1.Balance += 1000;
        c1.Positions[Company.Apple] = 99;
        c1.LotsBySymbol[Company.Apple] = new List<LotDto> { new() { Id = "X", Symbol = Company.Apple, Quantity = 1, Remaining = 1, Price = 10, CreatedUtc = DateTime.UtcNow } };

        var c3 = repo.Get();
        Assert.That(c3.Balance, Is.EqualTo(AppSettings.Default.StartBalance));
        Assert.That(c3.Positions[Company.Apple], Is.EqualTo(0));
        Assert.That(c3.LotsBySymbol[Company.Apple].Count, Is.EqualTo(0));
    }

    [Test]
    public void Set_Then_Get_ReturnsCopyOfSetClient()
    {
        var repo = new InMemoryClientRepository();

        var positions = new Dictionary<string, int> { { Company.Apple, 5 }, { "MSFT", 3 } };
        var lotsBySymbol = new Dictionary<string, List<LotDto>>
        {
            { Company.Apple, new List<LotDto> { new() { Id = "L1", Symbol = Company.Apple, Quantity = 5, Remaining = 5, Price = 100, CreatedUtc = DateTime.UtcNow.AddMinutes(-1) } } },
        };
        var newClient = MakeClient(balance: 4321.0, positions: positions, lotsBySymbol: lotsBySymbol);

        repo.Set(newClient);

        var got = repo.Get();
        Assert.That(got, Is.Not.SameAs(newClient));
        Assert.That(got.Balance, Is.EqualTo(4321.0));
        Assert.That(got.Positions[Company.Apple], Is.EqualTo(5));
        Assert.That(got.Positions["MSFT"], Is.EqualTo(3));
        Assert.That(got.LotsBySymbol[Company.Apple].Count, Is.EqualTo(1));

        got.Balance = 9999;
        got.Positions[Company.Apple] = 0;
        got.LotsBySymbol[Company.Apple] = new List<LotDto>();

        var got2 = repo.Get();
        Assert.That(got2.Balance, Is.EqualTo(4321.0));
        Assert.That(got2.Positions[Company.Apple], Is.EqualTo(5));
        Assert.That(got2.LotsBySymbol[Company.Apple].Count, Is.EqualTo(1));
    }

    [Test]
    public void Get_ModifyingReturnedPositionsOrLotsDictionary_DoesNotAffectRepositoryUntilSet()
    {
        var repo = new InMemoryClientRepository();
        var c = repo.Get();

        c.Positions[Company.Apple] = 42;
        c.LotsBySymbol[Company.Apple] = new List<LotDto> { new() { Id = "A", Symbol = Company.Apple, Quantity = 2, Remaining = 2, Price = 50, CreatedUtc = DateTime.UtcNow } };

        var again = repo.Get();
        Assert.That(again.Positions[Company.Apple], Is.EqualTo(0));
        Assert.That(again.LotsBySymbol[Company.Apple].Count, Is.EqualTo(0));

        repo.Set(c);
        var afterSet = repo.Get();
        Assert.That(afterSet.Positions[Company.Apple], Is.EqualTo(42));
        Assert.That(afterSet.LotsBySymbol[Company.Apple].Count, Is.EqualTo(1));
    }
}

