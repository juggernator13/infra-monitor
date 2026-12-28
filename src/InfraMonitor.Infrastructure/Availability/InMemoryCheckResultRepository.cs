using InfraMonitor.Application.Availability;
using InfraMonitor.Domain.Availability;

namespace InfraMonitor.Infrastructure.Availability;

public class InMemoryCheckResultRepository : ICheckResultRepository
{
    private readonly Dictionary<string, Queue<CheckResult>> _resultsByTarget = new();
    private const int ResultsLimit = 100;
    private readonly Lock _lock = new();
    
    
    public Task AddAsync(CheckResult checkResult, CancellationToken token)
    {
        lock (_lock)
        {
            if (!_resultsByTarget.TryGetValue(checkResult.TargetName, out var queue))
            {
                queue = new Queue<CheckResult>();
                _resultsByTarget.Add(checkResult.TargetName, queue);
            }
            else if (queue.Count >= ResultsLimit)
            {
                queue.Dequeue();
            }

            queue.Enqueue(checkResult);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CheckResult>> GetLastAsync(string targetName, CancellationToken token)
    {
        lock (_lock)
        {
            if (_resultsByTarget.TryGetValue(targetName, out var queue))
            {
                return Task.FromResult<IReadOnlyList<CheckResult>>(queue.ToList());
            }
        }
        return Task.FromResult<IReadOnlyList<CheckResult>>(new List<CheckResult>());
    }
}