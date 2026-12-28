using InfraMonitor.Domain.Availability;

namespace InfraMonitor.Application.Availability;

public interface ITargetStateRepository
{
    Task AddStateAsync(TargetState targetState, CancellationToken token);
    Task<TargetState?> GetStateAsync(string target, CancellationToken token);
}