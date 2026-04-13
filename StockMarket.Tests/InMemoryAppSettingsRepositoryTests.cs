using StockMarket.Backend.Repositories;
using StockMarket.Types.Shared;

namespace StockMarket.Tests;

public sealed class InMemoryAppSettingsRepositoryTests
{
    [Test]
    public void Get_ReturnsCopy_And_ValuesMatch_Default()
    {
        var repo = new InMemoryAppSettingsRepository();

        var s1 = repo.Get();
        var s2 = repo.Get();

        Assert.That(s1, Is.Not.SameAs(s2));
        Assert.That(s1.IntervalMs, Is.EqualTo(AppSettings.Default.IntervalMs));
        Assert.That(s1.StartPrice, Is.EqualTo(AppSettings.Default.StartPrice));
        Assert.That(s1.StartBalance, Is.EqualTo(AppSettings.Default.StartBalance));
        Assert.That(s1.GeneratorType, Is.EqualTo(AppSettings.Default.GeneratorType));
        Assert.That(s1.FeePerTrade, Is.EqualTo(AppSettings.Default.FeePerTrade));
        Assert.That(s1.FeePerShare, Is.EqualTo(AppSettings.Default.FeePerShare));
        Assert.That(s1.SlippageBps, Is.EqualTo(AppSettings.Default.SlippageBps));
    }

    [Test]
    public void Get_ModifyingReturnedInstance_DoesNotAffectRepository()
    {
        var repo = new InMemoryAppSettingsRepository();
        var s1 = repo.Get();
        s1.IntervalMs += 5000;
        s1.StartBalance += 123;

        var s2 = repo.Get();
        Assert.That(s2.IntervalMs, Is.EqualTo(AppSettings.Default.IntervalMs));
        Assert.That(s2.StartBalance, Is.EqualTo(AppSettings.Default.StartBalance));
    }

    [Test]
    public void Set_Then_Get_ReturnsCopyOfSetValues()
    {
        var repo = new InMemoryAppSettingsRepository();
        var newS = new AppSettings
        {
            IntervalMs = 2222,
            GeneratorType = GeneratorType.Nondeterministic,
            StartBalance = 12345,
            StartPrice = 321.45,
            FeePerTrade = 2.5,
            FeePerShare = 0.03,
            SlippageBps = 7.5
        };

        repo.Set(newS);

        var got = repo.Get();
        Assert.That(got, Is.Not.SameAs(newS));
        Assert.That(got.IntervalMs, Is.EqualTo(2222));
        Assert.That(got.GeneratorType, Is.EqualTo(GeneratorType.Nondeterministic));
        Assert.That(got.StartBalance, Is.EqualTo(12345));
        Assert.That(got.StartPrice, Is.EqualTo(321.45));
        Assert.That(got.FeePerTrade, Is.EqualTo(2.5));
        Assert.That(got.FeePerShare, Is.EqualTo(0.03));
        Assert.That(got.SlippageBps, Is.EqualTo(7.5));

        got.IntervalMs = 9999;
        var got2 = repo.Get();
        Assert.That(got2.IntervalMs, Is.EqualTo(2222));
    }

    [Test]
    public void Set_WithReference_ThenMutateOriginal_IsReflectedByRepository()
    {
        var repo = new InMemoryAppSettingsRepository();
        var s = repo.Get();
        s.IntervalMs = 3333;
        repo.Set(s);

        s.IntervalMs = 4444;

        var got = repo.Get();
        Assert.That(got.IntervalMs, Is.EqualTo(4444));
    }
}

