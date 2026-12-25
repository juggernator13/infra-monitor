namespace InfraMonitor.Domain.Availability;

public class TargetState
{
    public required string TargetName { get; init; }
    public TargetStatus TargetStatus { get; private set; }
    public int Failures { get; private set; }
    public DateTimeOffset? DownSince { get; private set; }

    public StateTransition? Apply(CheckResult result, int limit)
    {
        if (result.TargetName != TargetName)
        {
            throw new ArgumentException($"Check result belongs to target '{TargetName}', but this state is for '{result.TargetName}'.", nameof(result));
        }

        if (limit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), "The limit must be greater than or equal to 1");
        }
        
        if (!result.IsSuccess)
        {
            Failures++;
            if (Failures >= limit)
            {
                switch (TargetStatus)
                {
                    case TargetStatus.Down:
                        return null;
                    
                    case TargetStatus.Up:
                        TargetStatus = TargetStatus.Down;
                        DownSince = result.CheckedAt;
                        return new StateTransition(TargetName, TargetStatus.Up, TargetStatus.Down, result.CheckedAt, null);
                    
                    case TargetStatus.Unknown:
                        TargetStatus = TargetStatus.Down;
                        DownSince = result.CheckedAt;
                        return new StateTransition(TargetName, TargetStatus.Unknown, TargetStatus.Down, result.CheckedAt, null);
                }
            }
        }
        else
        {
            Failures = 0;
            switch (TargetStatus)
            {
                case TargetStatus.Up:
                    return null;
                
                case TargetStatus.Unknown:
                    TargetStatus = TargetStatus.Up;
                    return new StateTransition(TargetName, TargetStatus.Unknown, TargetStatus.Up, result.CheckedAt, null);
                
                case TargetStatus.Down:
                    TargetStatus = TargetStatus.Up;
                    TimeSpan? downTime = result.CheckedAt - DownSince;
                    DownSince = null;
                    return new StateTransition(TargetName, TargetStatus.Down, TargetStatus.Up, result.CheckedAt, downTime);
            }
        }
        
        return null;
    }
}