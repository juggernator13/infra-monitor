namespace InfraMonitor.Domain.Availability;

public record CheckResult(string TargetName, bool IsSuccess, TimeSpan? CheckTime, DateTimeOffset CheckedAt);