namespace InfraMonitor.Domain.Availability;

public record StateTransition(string Target, TargetStatus Before, TargetStatus After, DateTimeOffset Since, TimeSpan? DownTime);