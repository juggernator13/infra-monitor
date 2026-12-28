using InfraMonitor.Domain.Availability;

namespace InfraMonitor.Application.Availability;

public interface ICheckResultRepository
{
    Task AddAsync(CheckResult checkResult, CancellationToken token);
    Task<IReadOnlyList<CheckResult>> GetLastAsync(string targetName, CancellationToken token);
}