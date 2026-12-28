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

    private static CheckResult CreateResult(string targetName, int second) =>
        new(targetName, IsSuccess: true, TimeSpan.FromMilliseconds(5), Start.AddSeconds(second));
}
