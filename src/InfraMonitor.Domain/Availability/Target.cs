using System.Collections.Immutable;

namespace InfraMonitor.Domain.Availability;

public class Target
{
    public required string Name { get; init; } 
    public required CheckType CheckType { get; init; }
    public string? Address { get; init; } 
    public int? TcpPort { get; init; }
    public string? Url { get; init; } 
    private readonly ImmutableArray<int>? _httpCodes;
    public IReadOnlyList<int>? HttpCodes { get => _httpCodes; init => _httpCodes = value?.ToImmutableArray(); }

    public bool IsExpectedStatusCode(int code)
    {
        if (HttpCodes is null || HttpCodes.Count == 0 )
        {
            return code is >= 200 and <= 299;
        }
        return HttpCodes.Contains(code);
    }
}
