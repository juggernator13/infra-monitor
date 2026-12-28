using System.Collections.Concurrent;
using InfraMonitor.Application.Availability;
using InfraMonitor.Domain.Availability;

namespace InfraMonitor.Infrastructure.Availability;

public class InMemoryTargetStateRepository : ITargetStateRepository
{
    private readonly ConcurrentDictionary<string, TargetState> _targetStates = new();

    public Task AddStateAsync(TargetState targetState, CancellationToken token)
    {
        _targetStates[targetState.TargetName] = targetState;
        return Task.CompletedTask;
    }

    public Task<TargetState?> GetStateAsync(string target, CancellationToken token)
    {
        _targetStates.TryGetValue(target, out var targetState);
        return Task.FromResult<TargetState?>(targetState);
    }
}