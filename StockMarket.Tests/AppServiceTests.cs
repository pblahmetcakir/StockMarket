using Moq;
using StockMarket.Backend.Entities;
using StockMarket.Backend.Repositories;
using StockMarket.Backend.Services;
using StockMarket.Types.Shared;

namespace StockMarket.Tests
{
    public sealed class AppServiceTests
    {
        private MockSequence mockSequence;

        private Mock<IClientRepository> clientRepositoryMock;
        private Mock<IAppSettingsRepository> appSettingsRepositoryMock;

        private AppService appService;

        [SetUp]
        public void SetUp()
        {
            mockSequence = new();

            clientRepositoryMock = new Mock<IClientRepository>(MockBehavior.Strict);
            appSettingsRepositoryMock = new Mock<IAppSettingsRepository>(MockBehavior.Strict);

            appService = new(clientRepositoryMock.Object, appSettingsRepositoryMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            clientRepositoryMock.VerifyAll();
            appSettingsRepositoryMock.VerifyAll();
        }

        private static AppSettings MakeSettings(
            int intervalMs = 1000,
            GeneratorType gen = GeneratorType.Deterministic,
            double startBalance = 10000,
            double startPrice = 100,
            double feePerTrade = 1,
            double feePerShare = 0.01,
            double slippageBps = 5)
            => new()
            {
                IntervalMs = intervalMs,
                GeneratorType = gen,
                StartBalance = startBalance,
                StartPrice = startPrice,
                FeePerTrade = feePerTrade,
                FeePerShare = feePerShare,
                SlippageBps = slippageBps
            };

        private static Client MakeClient(
            double balance,
            int shares,
            IEnumerable<LotDto>? lots = null,
            string? symbol = null)
        {
            symbol ??= Company.Apple;
            return new Client
            {
                Id = "Client-001",
                Balance = balance,
                Positions = new Dictionary<string, int> { { symbol, shares } },
                LotsBySymbol = new Dictionary<string, List<LotDto>>
                {
                    { symbol, lots?.ToList() ?? new List<LotDto>() }
                }
            };
        }

        private static LotDto Lot(string id, string symbol, int qty, int remaining, double price, DateTime? createdUtc = null)
            => new()
            {
                Id = id,
                Symbol = symbol,
                Quantity = qty,
                Remaining = remaining,
                Price = price,
                CreatedUtc = createdUtc ?? DateTime.UtcNow.AddMinutes(-1)
            };

        private static double ExecPriceBuy(double basePrice, AppSettings s, int qty)
        {
            var slippagePct = (s.SlippageBps / 10000.0) + (qty / 100.0) * 0.00001;
            return Math.Round(basePrice * (1.0 + slippagePct), 2, MidpointRounding.AwayFromZero);
        }

        private static double ExecPriceSell(double basePrice, AppSettings s, int qty)
        {
            var slippagePct = (s.SlippageBps / 10000.0) + (qty / 100.0) * 0.00001;
            return Math.Round(basePrice * (1.0 - slippagePct), 2, MidpointRounding.AwayFromZero);
        }

        [Test]
        public void Reset_ValidValues_SetsSettingsAndResetsClient_ReturnsSuccess()
        {
            var reqInterval = 1200;
            var reqGen = GeneratorType.Nondeterministic;
            var reqStartBal = 5000;
            var reqStartPrice = 150.25;
            var reqFeeTrade = 2.5;
            var reqFeeShare = 0.02;
            var reqSlippage = 7.5;

            appSettingsRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<AppSettings>(s =>
                    s.IntervalMs == reqInterval &&
                    s.GeneratorType == reqGen &&
                    s.StartBalance == reqStartBal &&
                    s.StartPrice == reqStartPrice &&
                    s.FeePerTrade == reqFeeTrade &&
                    s.FeePerShare == reqFeeShare &&
                    s.SlippageBps == reqSlippage)))
                .Verifiable();

            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    c.Id == "Client-001" &&
                    Math.Abs(c.Balance - AppSettings.Default.StartBalance) < 0.0001 &&
                    c.Positions.ContainsKey(Company.Apple) && c.Positions[Company.Apple] == 0 &&
                    c.LotsBySymbol.ContainsKey(Company.Apple) && c.LotsBySymbol[Company.Apple].Count == 0)))
                .Verifiable();

            var res = appService.Reset(reqInterval, reqGen, reqStartBal, reqStartPrice, reqFeeTrade, reqFeeShare, reqSlippage);

            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.IntervalMs, Is.EqualTo(reqInterval));
            Assert.That(res.Data!.GeneratorType, Is.EqualTo(reqGen));
            Assert.That(res.Data!.FeePerTrade, Is.EqualTo(reqFeeTrade));
        }

        [Test]
        public void Reset_ClampsToMinimumsAndZeroes_NegativesAndBelowMinimum()
        {
            var min = AppSettings.Minimum;
            var interval = min.IntervalMs - 100;
            var startBal = min.StartBalance - 5;
            var startPrice = min.StartPrice - 3;

            appSettingsRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<AppSettings>(s =>
                    s.IntervalMs == min.IntervalMs &&
                    s.StartBalance == min.StartBalance &&
                    s.StartPrice == min.StartPrice &&
                    s.FeePerTrade == 0 &&
                    s.FeePerShare == 0 &&
                    s.SlippageBps == 0)))
                .Verifiable();

            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.IsAny<Client>()))
                .Verifiable();

            var res = appService.Reset(interval, GeneratorType.Deterministic, startBal, startPrice, -1, -2, -3);

            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.IntervalMs, Is.EqualTo(min.IntervalMs));
        }

        [Test]
        public void GetClient_MapsPropertiesAndLots_ReturnsSuccess()
        {
            var symbol = Company.Apple;
            var lots = new List<LotDto>
            {
                Lot("L1", symbol, 5, 5, 100.12, DateTime.UtcNow.AddMinutes(-10)),
                Lot("L2", symbol, 3, 1, 101.34, DateTime.UtcNow.AddMinutes(-5))
            };
            var client = MakeClient(1234.56, 8, lots, symbol);

            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Get())
                .Returns(client);

            var res = appService.GetClient();

            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.Id, Is.EqualTo(client.Id));
            Assert.That(res.Data!.Balance, Is.EqualTo(client.Balance));
            Assert.That(res.Data!.Positions[symbol], Is.EqualTo(8));
            Assert.That(res.Data!.LotsBySymbol[symbol].Count, Is.EqualTo(2));
            Assert.That(res.Data!.LotsBySymbol[symbol][0].Id, Is.EqualTo("L1"));
        }

        [Test]
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void PlaceBuyOrder_InvalidSymbol_Fails(string? symbol)
        {
            var client = MakeClient(10000, 0, []);
            var settings = MakeSettings();

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceBuyOrder(symbol!, 10, 100);

            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Symbol is required."));
        }

        [Test]
        [TestCase(0)]
        [TestCase(-5)]
        public void PlaceBuyOrder_InvalidQuantity_Fails(int qty)
        {
            var client = MakeClient(10000, 0, []);
            var settings = MakeSettings();

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceBuyOrder(Company.Apple, qty, 100);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Quantity must be positive."));
        }

        [Test]
        [TestCase(0)]
        [TestCase(-1)]
        public void PlaceBuyOrder_InvalidBasePrice_Fails(double basePrice)
        {
            var client = MakeClient(10000, 0, []);
            var settings = MakeSettings();

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceBuyOrder(Company.Apple, 1, basePrice);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Invalid base price."));
        }

        [Test]
        public void PlaceBuyOrder_InsufficientBalance_Fails()
        {
            var client = MakeClient(5, 0, []);
            var settings = MakeSettings(feePerTrade: 1, feePerShare: 0.1, slippageBps: 0);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceBuyOrder(Company.Apple, 10, 10);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Insufficient funds"));
        }

        [Test]
        public void PlaceBuyOrder_Success_AddsLotAndUpdatesPositionAndBalance()
        {
            var symbol = Company.Apple;
            var client = MakeClient(10000, 2, [], symbol);
            var settings = MakeSettings(feePerTrade: 1.00, feePerShare: 0.01, slippageBps: 5);
            int qty = 10;
            double basePrice = 100.00;
            double execPrice = ExecPriceBuy(basePrice, settings, qty);
            double notional = execPrice * qty;
            double fees = Math.Round(settings.FeePerTrade + settings.FeePerShare * qty, 2, MidpointRounding.AwayFromZero);
            double totalCost = Math.Round(notional + fees, 2, MidpointRounding.AwayFromZero);
            double expectedNewCash = Math.Round(client.Balance - totalCost, 2, MidpointRounding.AwayFromZero);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    Math.Abs(c.Balance - expectedNewCash) < 0.0001 &&
                    c.Positions[symbol] == 2 + qty &&
                    c.LotsBySymbol[symbol].Any(l => l.Price == execPrice && l.Remaining == qty && l.Quantity == qty))))
                .Verifiable();

            var res = appService.PlaceBuyOrder(symbol, qty, basePrice);

            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.ExecutedPrice, Is.EqualTo(execPrice));
            Assert.That(res.Data!.Fees, Is.EqualTo(fees));
        }

        [Test]
        public void PlaceBuyOrder_WhenLotsBySymbolMissingSymbol_CreatesEntryAndLot()
        {
            var symbol = Company.Apple;
            var client = new Client
            {
                Id = "Client-001",
                Balance = 1000,
                Positions = new() { { symbol, 0 } },
                LotsBySymbol = [] // missing symbol key entirely
            };
            var settings = MakeSettings(feePerTrade: 0, feePerShare: 0, slippageBps: 0);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    c.LotsBySymbol.ContainsKey(symbol) &&
                    c.LotsBySymbol[symbol].Count == 1)))
                .Verifiable();

            var res = appService.PlaceBuyOrder(symbol, 1, 10);
            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.Side, Is.EqualTo("BUY"));
            Assert.That(res.Data!.Method, Is.EqualTo(BookingMethod.FIFO));
            Assert.That(res.Data!.BasePrice, Is.EqualTo(10));
        }

        [Test]
        public void PlaceBuyOrder_FeeRounding_AwayFromZero()
        {
            var symbol = Company.Apple;
            var client = MakeClient(100, 0, [], symbol);
            // Choose fees so FeePerShare*qty = 0.005 -> rounds to 0.01
            var settings = MakeSettings(feePerTrade: 0, feePerShare: 0.005, slippageBps: 0);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    Math.Abs(c.Balance - (100 - (10 + 0.01))) < 0.0001)))
                .Verifiable();

            var res = appService.PlaceBuyOrder(symbol, 1, 10);
            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.Fees, Is.EqualTo(0.01));
            Assert.That(res.Data!.TotalCost, Is.EqualTo(10.01));
        }

        [Test]
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void PlaceSellOrder_InvalidSymbol_Fails(string? symbol)
        {
            var settings = MakeSettings();
            var client = MakeClient(10000, 1, [Lot("L1", Company.Apple, 1, 1, 100)]);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(symbol!, 1, 100, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Symbol is required."));
        }

        [Test]
        [TestCase(0)]
        [TestCase(-2)]
        public void PlaceSellOrder_InvalidQuantity_Fails(int qty)
        {
            var settings = MakeSettings();
            var client = MakeClient(10000, 1, [Lot("L1", Company.Apple, 1, 1, 100)]);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(Company.Apple, qty, 100, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Quantity must be positive."));
        }

        [Test]
        [TestCase(0)]
        [TestCase(-5)]
        public void PlaceSellOrder_InvalidBasePrice_Fails(double basePrice)
        {
            var settings = MakeSettings();
            var client = MakeClient(10000, 1, [Lot("L1", Company.Apple, 1, 1, 100)]);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(Company.Apple, 1, basePrice, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Invalid base price."));
        }

        [Test]
        public void PlaceSellOrder_InsufficientShares_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var client = MakeClient(10000, 1, [Lot("L1", symbol, 1, 1, 100)], symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(symbol, 5, 100, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Insufficient shares"));
        }

        [Test]
        public void PlaceSellOrder_NoLots_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var client = new Client
            {
                Id = "Client-001",
                Balance = 10000,
                Positions = new Dictionary<string, int> { { symbol, 5 } },
                LotsBySymbol = []
            };

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(symbol, 2, 100, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("no lots"));
        }

        [Test]
        public void PlaceSellOrder_InconsistentLots_InsufficientLotQuantities_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var lots = new List<LotDto> { Lot("L1", symbol, 2, 2, 100) };
            var client = MakeClient(10000, shares: 10, lots: lots, symbol: symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(symbol, 5, 100, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Insufficient lot quantities"));
        }

        [Test]
        public void PlaceSellOrder_Specific_NullSelection_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var lots = new List<LotDto> { Lot("L1", symbol, 2, 2, 100) };
            var client = MakeClient(10000, 2, lots, symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var res = appService.PlaceSellOrder(symbol, 2, 100, BookingMethod.Specific, null);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Specific lot selection required"));
        }

        [Test]
        public void PlaceSellOrder_Specific_LotNotFound_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var lots = new List<LotDto> { Lot("L1", symbol, 2, 2, 100) };
            var client = MakeClient(10000, 2, lots, symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var sel = new Dictionary<string, int> { { "L2", 2 } };
            var res = appService.PlaceSellOrder(symbol, 2, 100, BookingMethod.Specific, sel);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Selected lot not found"));
        }

        [Test]
        public void PlaceSellOrder_Specific_InvalidQty_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var lots = new List<LotDto> { Lot("L1", symbol, 2, 2, 100) };
            var client = MakeClient(10000, 2, lots, symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var sel = new Dictionary<string, int> { { "L1", 0 } };
            var res = appService.PlaceSellOrder(symbol, 2, 100, BookingMethod.Specific, sel);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Invalid quantity"));
        }

        [Test]
        public void PlaceSellOrder_Specific_OverRemaining_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var lots = new List<LotDto> { Lot("L1", symbol, 2, 1, 100) };
            var client = MakeClient(10000, 2, lots, symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var sel = new Dictionary<string, int> { { "L1", 2 } };
            var res = appService.PlaceSellOrder(symbol, 2, 100, BookingMethod.Specific, sel);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Invalid quantity"));
        }

        [Test]
        public void PlaceSellOrder_Specific_SumMismatch_Fails()
        {
            var settings = MakeSettings();
            var symbol = Company.Apple;
            var lots = new List<LotDto> { Lot("L1", symbol, 2, 2, 100) };
            var client = MakeClient(10000, 2, lots, symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);

            var sel = new Dictionary<string, int> { { "L1", 1 } };
            var res = appService.PlaceSellOrder(symbol, 2, 100, BookingMethod.Specific, sel);
            Assert.That(res.Success, Is.False);
            Assert.That(res.Message, Does.Contain("Selected quantities must equal order quantity"));
        }

        [Test]
        public void PlaceSellOrder_FIFO_AcrossMultipleLots_SucceedsAndUpdates()
        {
            var symbol = Company.Apple;
            var lots = new List<LotDto>
            {
                Lot("L1", symbol, 5, 5, 100, DateTime.UtcNow.AddMinutes(-20)),
                Lot("L2", symbol, 5, 5, 110, DateTime.UtcNow.AddMinutes(-10))
            };
            var client = MakeClient(5000, 10, lots, symbol);
            var settings = MakeSettings(feePerTrade: 2, feePerShare: 0.02, slippageBps: 5);
            int qty = 7;
            double basePrice = 120;
            double execPrice = ExecPriceSell(basePrice, settings, qty);
            double proceeds = Math.Round(execPrice * qty, 2, MidpointRounding.AwayFromZero);
            double fees = Math.Round(settings.FeePerTrade + settings.FeePerShare * qty, 2, MidpointRounding.AwayFromZero);
            double expectedCash = Math.Round(client.Balance + (proceeds - fees), 2, MidpointRounding.AwayFromZero);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);
            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    Math.Abs(c.Balance - expectedCash) < 0.0001 &&
                    c.Positions[symbol] == 3 &&
                    c.LotsBySymbol[symbol].Count == 1 &&
                    c.LotsBySymbol[symbol][0].Id == "L2" &&
                    c.LotsBySymbol[symbol][0].Remaining == 3)))
                .Verifiable();

            var res = appService.PlaceSellOrder(symbol, qty, basePrice, BookingMethod.FIFO, null);
            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.Method, Is.EqualTo(BookingMethod.FIFO));
            Assert.That(res.Data!.ExecutedPrice, Is.EqualTo(execPrice));
            Assert.That(res.Data!.Side, Is.EqualTo("SELL"));
            Assert.That(res.Data!.BasePrice, Is.EqualTo(basePrice));
            Assert.That(res.Data!.SlippagePerShare, Is.LessThan(0));

            var expectedRealized = Math.Round((execPrice - 100) * 5 + (execPrice - 110) * 2, 2, MidpointRounding.AwayFromZero);
            Assert.That(res.Data!.RealizedPnl, Is.EqualTo(expectedRealized));

            Assert.That(res.Data!.Fills.Count, Is.EqualTo(2));
            var sumFeePortions = Math.Round(res.Data!.Fills.Sum(f => f.FeePortion), 2, MidpointRounding.AwayFromZero);
            Assert.That(Math.Abs(sumFeePortions - res.Data!.Fees), Is.LessThanOrEqualTo(0.01));
        }

        [Test]
        public void PlaceSellOrder_LIFO_AcrossMultipleLots_SucceedsAndUpdates()
        {
            var symbol = Company.Apple;
            var lots = new List<LotDto>
            {
                Lot("L1", symbol, 5, 5, 100, DateTime.UtcNow.AddMinutes(-20)),
                Lot("L2", symbol, 5, 5, 110, DateTime.UtcNow.AddMinutes(-10))
            };
            var client = MakeClient(5000, 10, lots, symbol);
            var settings = MakeSettings(feePerTrade: 2, feePerShare: 0.02, slippageBps: 5);
            int qty = 7;
            double basePrice = 120;
            double execPrice = ExecPriceSell(basePrice, settings, qty);
            double proceeds = Math.Round(execPrice * qty, 2, MidpointRounding.AwayFromZero);
            double fees = Math.Round(settings.FeePerTrade + settings.FeePerShare * qty, 2, MidpointRounding.AwayFromZero);
            double expectedCash = Math.Round(client.Balance + (proceeds - fees), 2, MidpointRounding.AwayFromZero);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);
            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    Math.Abs(c.Balance - expectedCash) < 0.0001 &&
                    c.Positions[symbol] == 3 &&
                    c.LotsBySymbol[symbol].Count == 1 &&
                    c.LotsBySymbol[symbol][0].Id == "L1" &&
                    c.LotsBySymbol[symbol][0].Remaining == 3)))
                .Verifiable();

            var res = appService.PlaceSellOrder(symbol, qty, basePrice, BookingMethod.LIFO, null);
            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.Method, Is.EqualTo(BookingMethod.LIFO));
            Assert.That(res.Data!.ExecutedPrice, Is.EqualTo(execPrice));
            Assert.That(res.Data!.Side, Is.EqualTo("SELL"));
            Assert.That(res.Data!.Fills.Count, Is.EqualTo(2));
            var expectedRealized = Math.Round((execPrice - 110) * 5 + (execPrice - 100) * 2, 2, MidpointRounding.AwayFromZero);
            Assert.That(res.Data!.RealizedPnl, Is.EqualTo(expectedRealized));
        }

        [Test]
        public void PlaceSellOrder_Specific_MultiLot_SucceedsAndUpdates()
        {
            var symbol = Company.Apple;
            var lots = new List<LotDto>
            {
                Lot("A", symbol, 5, 5, 100, DateTime.UtcNow.AddMinutes(-20)),
                Lot("B", symbol, 5, 5, 110, DateTime.UtcNow.AddMinutes(-10))
            };
            var client = MakeClient(2000, 10, lots, symbol);
            var settings = MakeSettings(feePerTrade: 1.5, feePerShare: 0.05, slippageBps: 4);
            int qty = 6;
            var sel = new Dictionary<string, int> { { "A", 1 }, { "B", 5 } };
            double basePrice = 115;
            double execPrice = ExecPriceSell(basePrice, settings, qty);
            double proceeds = Math.Round(execPrice * qty, 2, MidpointRounding.AwayFromZero);
            double fees = Math.Round(settings.FeePerTrade + settings.FeePerShare * qty, 2, MidpointRounding.AwayFromZero);
            double expectedCash = Math.Round(client.Balance + (proceeds - fees), 2, MidpointRounding.AwayFromZero);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);
            appSettingsRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(settings);
            clientRepositoryMock
                .InSequence(mockSequence)
                .Setup(r => r.Set(It.Is<Client>(c =>
                    Math.Abs(c.Balance - expectedCash) < 0.0001 &&
                    c.Positions[symbol] == 4)))
                .Callback<Client>(c =>
                {
                    var onlyLots = c.LotsBySymbol[symbol];
                    Assert.That(onlyLots.Count, Is.EqualTo(1));
                    Assert.That(onlyLots[0].Id, Is.EqualTo("A"));
                    Assert.That(onlyLots[0].Remaining, Is.EqualTo(4));
                })
                .Verifiable();

            var res = appService.PlaceSellOrder(symbol, qty, basePrice, BookingMethod.Specific, sel);
            Assert.That(res.Success, Is.True);
            Assert.That(res.Data, Is.Not.Null);
            Assert.That(res.Data!.Method, Is.EqualTo(BookingMethod.Specific));
            Assert.That(res.Data!.ExecutedPrice, Is.EqualTo(execPrice));
            Assert.That(res.Data!.Fills.Any(f => f.LotId == "A" && f.Quantity == 1), Is.True);
            Assert.That(res.Data!.Fills.Any(f => f.LotId == "B" && f.Quantity == 5), Is.True);
        }

        [Test]
        public void GetClient_LotMappingCreatesNewInstances()
        {
            var symbol = Company.Apple;
            var lotObj = Lot("LZ", symbol, 2, 2, 101.23, DateTime.UtcNow.AddMinutes(-3));
            var client = MakeClient(1000, 2, [lotObj], symbol);

            clientRepositoryMock.InSequence(mockSequence).Setup(r => r.Get()).Returns(client);

            var res = appService.GetClient();
            Assert.That(res.Success, Is.True);
            var dtoLot = res.Data!.LotsBySymbol[symbol][0];
            Assert.That(ReferenceEquals(dtoLot, lotObj), Is.False);
            Assert.That(dtoLot.Price, Is.EqualTo(lotObj.Price));
            Assert.That(dtoLot.Quantity, Is.EqualTo(lotObj.Quantity));
            Assert.That(dtoLot.Remaining, Is.EqualTo(lotObj.Remaining));
        }
    }
}
