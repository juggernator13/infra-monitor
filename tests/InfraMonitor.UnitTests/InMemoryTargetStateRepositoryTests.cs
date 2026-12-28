using InfraMonitor.Domain.Availability;
using InfraMonitor.Infrastructure.Availability;

namespace InfraMonitor.UnitTests;

public class InMemoryTargetStateRepositoryTests
{
    private readonly InMemoryTargetStateRepository _repository = new();

    [Fact]
    public async Task GetStateAsync_UnknownTarget_ReturnsNull()
    {
        var state = await _repository.GetStateAsync("router", CancellationToken.None);

        Assert.Null(state);
    }

    [Fact]
    public async Task GetStateAsync_SavedState_ReturnsIt()
    {
        var saved = CreateState("router", failures: 2);
        await _repository.AddStateAsync(saved, CancellationToken.None);

        var state = await _repository.GetStateAsync("router", CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal("router", state.TargetName);
        Assert.Equal(2, state.Failures);
    }

    [Fact]
    public async Task AddStateAsync_SameTargetTwice_ReplacesPreviousState()
    {
        await _repository.AddStateAsync(CreateState("router", failures: 1), CancellationToken.None);
        await _repository.AddStateAsync(CreateState("router", failures: 2), CancellationToken.None);

        var state = await _repository.GetStateAsync("router", CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal(2, state.Failures);
    }

    [Fact]
    public async Task GetStateAsync_TwoTargets_ReturnsOnlyRequestedTarget()
    {
        await _repository.AddStateAsync(CreateState("router", failures: 1), CancellationToken.None);
        await _repository.AddStateAsync(CreateState("site", failures: 2), CancellationToken.None);

        var router = await _repository.GetStateAsync("router", CancellationToken.None);
        var site = await _repository.GetStateAsync("site", CancellationToken.None);

        Assert.Equal(1, router?.Failures);
        Assert.Equal(2, site?.Failures);
    }

    private static TargetState CreateState(string targetName, int failures)
    {
        var state = new TargetState { TargetName = targetName };
        var checkedAt = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

        for (int i = 0; i < failures; i++)
        {
            state.Apply(new CheckResult(targetName, IsSuccess: false, CheckTime: null, checkedAt), limit: 3);
        }

        return state;
    }
}
