using StockMarket.Backend.PriceGenerators;

namespace StockMarket.Tests;

public sealed class PriceGeneratorTests
{
    private static List<double> Sequence(IPriceGenerator gen, int len)
    {
        var list = new List<double>(len);
        for (int i = 0; i < len; i++)
        {
            list.Add(gen.GeneratePrice(i));
        }
        return list;
    }

    [Test]
    public void DeterministicPriceGenerator_IsDeterministic_AcrossInstances()
    {
        var startPrice = 123.45;
        var driftPerTick = 0.00005;
        var periodShort = 60;
        var periodLong = 360;
        var ampShort = 0.0025;
        var ampLong = 0.01;

        var g1 = new DeterministicPriceGenerator(startPrice, driftPerTick, periodShort, periodLong, ampShort, ampLong);
        var g2 = new DeterministicPriceGenerator(startPrice, driftPerTick, periodShort, periodLong, ampShort, ampLong);

        var s1 = Sequence(g1, 100);
        var s2 = Sequence(g2, 100);

        bool anyDifferent = false;
        for (int i = 0; i < s1.Count; i++)
        {
            if (s1[i] != s2[i]) { anyDifferent = true; break; }
        }
        Assert.That(anyDifferent, Is.False, "Expected deterministic generator to yield same sequences across instances.");
    }

    [Test]
    public void NondeterministicPriceGenerator_Default_IsNonDeterministic()
    {
        var g1 = new NondeterministicPriceGenerator(startPrice: 100.0);
        var g2 = new NondeterministicPriceGenerator(startPrice: 100.0);

        var s1 = Sequence(g1, 200);
        var s2 = Sequence(g2, 200);

        bool anyDifferent = false;
        for (int i = 0; i < s1.Count; i++)
        {
            if (s1[i] != s2[i]) { anyDifferent = true; break; }
        }
        Assert.That(anyDifferent, Is.True, "Expected nondeterministic generator to yield different sequences across instances without seeds.");
    }

    [Test]
    public void NondeterministicPriceGenerator_SameSeed_IsDeterministic()
    {
        int seed = 42;
        var g1 = new NondeterministicPriceGenerator(startPrice: 100.0, seed: seed);
        var g2 = new NondeterministicPriceGenerator(startPrice: 100.0, seed: seed);

        var s1 = Sequence(g1, 150);
        var s2 = Sequence(g2, 150);

        Assert.That(s1, Is.EqualTo(s2));
    }

    [Test]
    public void DeterministicPriceGenerator_Guards()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeterministicPriceGenerator(startPrice: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeterministicPriceGenerator(startPrice: 1, periodShort: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeterministicPriceGenerator(startPrice: 1, periodLong: 0));
        var gen = new DeterministicPriceGenerator(startPrice: 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => gen.GeneratePrice(-1));
    }

    [Test]
    public void NondeterministicPriceGenerator_Guards()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NondeterministicPriceGenerator(startPrice: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NondeterministicPriceGenerator(startPrice: 1, sigma: -0.01));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NondeterministicPriceGenerator(startPrice: 1, anchor: 0));
        var gen = new NondeterministicPriceGenerator(startPrice: 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => gen.GeneratePrice(-1));
    }
}
