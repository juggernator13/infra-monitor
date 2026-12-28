// ReSharper disable AccessToDisposedClosure
using InfraMonitor.Domain.Availability;
using InfraMonitor.Infrastructure.Availability;

namespace InfraMonitor.UnitTests;

public class InMemoryCheckResultRepositoryTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryCheckResultRepository _repository = new();

    [Fact]
    public async Task GetLastAsync_UnknownTarget_ReturnsEmptyList()
    {
        var results = await _repository.GetLastAsync("router", CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task GetLastAsync_SeveralResults_ReturnsThemFromOldestToNewest()
    {
        var first = CreateResult("router", second: 0);
        var second = CreateResult("router", second: 1);
        await _repository.AddAsync(first, CancellationToken.None);
        await _repository.AddAsync(second, CancellationToken.None);

        var results = await _repository.GetLastAsync("router", CancellationToken.None);

        Assert.Equal([first, second], results);
    }

    [Fact]
    public async Task GetLastAsync_TwoTargets_ReturnsOnlyRequestedTarget()
    {
        var router = CreateResult("router", second: 0);
        var site = CreateResult("site", second: 0);
        await _repository.AddAsync(router, CancellationToken.None);
        await _repository.AddAsync(site, CancellationToken.None);

        Assert.Equal([router], await _repository.GetLastAsync("router", CancellationToken.None));
        Assert.Equal([site], await _repository.GetLastAsync("site", CancellationToken.None));
    }

    [Fact]
    public async Task AddAsync_101Results_KeepsLast100()
    {
        var added = Enumerable.Range(0, 101).Select(i => CreateResult("router", second: i)).ToList();
        foreach (var result in added)
        {
            await _repository.AddAsync(result, CancellationToken.None);
        }

        var results = await _repository.GetLastAsync("router", CancellationToken.None);

        Assert.Equal(added.Skip(1), results);
    }

    [Fact]
    public async Task AddAsync_AfterRead_DoesNotChangeReturnedList()
    {
        var first = CreateResult("router", second: 0);
        await _repository.AddAsync(first, CancellationToken.None);
        var results = await _repository.GetLastAsync("router", CancellationToken.None);

        await _repository.AddAsync(CreateResult("router", second: 1), CancellationToken.None);

        Assert.Equal([first], results);
    }

    [Fact]
    public async Task AddAsync_ParallelWritesToSeveralTargets_KeepsAllResults()
    {
        const int writersCount = 10;
        const int targetsCount = 10;
        const int resultsPerWriter = 10;
        
        using var barrier = new Barrier(writersCount);

        var tasks = Enumerable.Range(0, writersCount).Select(writer => Task.Run(async () =>
        {
            barrier.SignalAndWait();
            
            for (int i = 0; i < resultsPerWriter; i++)
            {
                for (int target = 0; target < targetsCount; target++)
                {
                    var result = CreateResult($"{target}", writer * resultsPerWriter + i);
                    await _repository.AddAsync(result, CancellationToken.None);
                }
            }
        }));

        await Task.WhenAll(tasks);

        for (int target = 0; target < targetsCount; target++)
        {
            var targetName = $"{target}";
            var expected = Enumerable.Range(0, writersCount * resultsPerWriter)
                .Select(second => CreateResult(targetName, second));
            var actual = await _repository.GetLastAsync($"{target}", CancellationToken.None);

            Assert.Equal(expected, actual.OrderBy(r => r.CheckedAt));
        }
    }

    [Fact]
    public async Task AddAsync_ParallelWritesOverLimit_KeepsExactly100()
    {
        const int writersCount = 10;
        const int resultsPerWriter = 100;

        using var barrier = new Barrier(writersCount);

        var tasks = Enumerable.Range(0, writersCount).Select(writer => Task.Run(async () =>
        {
            barrier.SignalAndWait();
            
            for (int i = 0; i < resultsPerWriter; i++)
            {
                var result = CreateResult("router", writer * resultsPerWriter + i);
                await _repository.AddAsync(result, CancellationToken.None);
            }
        }));

        await Task.WhenAll(tasks);

        var lastResults = await _repository.GetLastAsync("router", CancellationToken.None);

        Assert.Equal(100, lastResults.Count);
        Assert.Equal(100, lastResults.Distinct().Count());
    }

    [Fact]
    public async Task GetLastAsync_ReadDuringWrites_ReturnsConsistentList()
    {
        using var barrier = new Barrier(2);

        var writer = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            
            for (int i = 0; i < 100000; i++)
            {
                var result = CreateResult("router", i);
                await _repository.AddAsync(result, CancellationToken.None);
            }
        });

        var reader = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            
            for (int i = 0; i < 1000; i++)
            {
                var lastResults = await _repository.GetLastAsync("router", CancellationToken.None);
                Assert.True(lastResults.Count <= 100);
                Assert.DoesNotContain(null, lastResults);
                Assert.Equal(lastResults.OrderBy(l => l.CheckedAt), lastResults);
            }
        });

        await Task.WhenAll(writer, reader);
    }

    private static CheckResult CreateResult(string targetName, int second) =>
        new(targetName, IsSuccess: true, TimeSpan.FromMilliseconds(5), Start.AddSeconds(second));
}
