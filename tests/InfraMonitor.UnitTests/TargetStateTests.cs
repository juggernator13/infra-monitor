using InfraMonitor.Domain.Availability;

namespace InfraMonitor.UnitTests;

public class TargetStateTests
{
    private const string TargetName = "router";
    private const int Threshold = 3;

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NewState_IsUnknownWithoutFailures()
    {
        var state = CreateState();

        AssertState(state, TargetStatus.Unknown, failures: 0, downSince: null);
    }

    [Fact]
    public void Apply_UnknownAndSuccess_BecomesUp()
    {
        var state = CreateState();

        var transition = state.Apply(Success(minute: 0), Threshold);

        AssertTransition(transition, TargetStatus.Unknown, TargetStatus.Up, minute: 0, downTime: null);
        AssertState(state, TargetStatus.Up, failures: 0, downSince: null);
    }

    [Fact]
    public void Apply_UnknownAndFailureBelowThreshold_StaysUnknown()
    {
        var state = CreateState();

        var transition = state.Apply(Failure(minute: 0), Threshold);

        Assert.Null(transition);
        AssertState(state, TargetStatus.Unknown, failures: 1, downSince: null);
    }

    [Fact]
    public void Apply_UnknownAndThresholdReached_BecomesDown()
    {
        var state = CreateState();

        Assert.Null(state.Apply(Failure(minute: 0), Threshold));
        Assert.Null(state.Apply(Failure(minute: 1), Threshold));
        var transition = state.Apply(Failure(minute: 2), Threshold);

        AssertTransition(transition, TargetStatus.Unknown, TargetStatus.Down, minute: 2, downTime: null);
        AssertState(state, TargetStatus.Down, failures: 3, downSince: At(2));
    }

    [Fact]
    public void Apply_UpAndSuccess_StaysUp()
    {
        var state = CreateUpState();

        var transition = state.Apply(Success(minute: 1), Threshold);

        Assert.Null(transition);
        AssertState(state, TargetStatus.Up, failures: 0, downSince: null);
    }

    [Fact]
    public void Apply_UpAndFailureBelowThreshold_StaysUp()
    {
        var state = CreateUpState();

        var transition = state.Apply(Failure(minute: 1), Threshold);

        Assert.Null(transition);
        AssertState(state, TargetStatus.Up, failures: 1, downSince: null);
    }

    [Fact]
    public void Apply_UpAndThresholdReached_BecomesDown()
    {
        var state = CreateUpState();

        Assert.Null(state.Apply(Failure(minute: 1), Threshold));
        Assert.Null(state.Apply(Failure(minute: 2), Threshold));
        var transition = state.Apply(Failure(minute: 3), Threshold);

        AssertTransition(transition, TargetStatus.Up, TargetStatus.Down, minute: 3, downTime: null);
        AssertState(state, TargetStatus.Down, failures: 3, downSince: At(3));
    }

    [Fact]
    public void Apply_DownAndFailure_StaysDownAndKeepsDownSince()
    {
        var state = CreateDownState();

        var transition = state.Apply(Failure(minute: 3), Threshold);

        Assert.Null(transition);
        Assert.Equal(TargetStatus.Down, state.TargetStatus);
        Assert.Equal(At(2), state.DownSince);
    }

    [Fact]
    public void Apply_DownAndSuccess_BecomesUpWithDownTime()
    {
        var state = CreateDownState();

        var transition = state.Apply(Success(minute: 5), Threshold);

        AssertTransition(transition, TargetStatus.Down, TargetStatus.Up, minute: 5, downTime: TimeSpan.FromMinutes(3));
        AssertState(state, TargetStatus.Up, failures: 0, downSince: null);
    }

    [Fact]
    public void Apply_SeveralFailuresWhileDownThenSuccess_CountsDownTimeFromTransition()
    {
        var state = CreateDownState();
        state.Apply(Failure(minute: 3), Threshold);
        state.Apply(Failure(minute: 4), Threshold);

        var transition = state.Apply(Success(minute: 10), Threshold);

        AssertTransition(transition, TargetStatus.Down, TargetStatus.Up, minute: 10, downTime: TimeSpan.FromMinutes(8));
    }

    [Fact]
    public void Apply_ThresholdIsOne_FirstFailureBecomesDown()
    {
        var state = CreateState();

        var transition = state.Apply(Failure(minute: 0), 1);

        AssertTransition(transition, TargetStatus.Unknown, TargetStatus.Down, minute: 0, downTime: null);
        AssertState(state, TargetStatus.Down, failures: 1, downSince: At(0));
    }

    [Fact]
    public void Apply_SuccessBetweenFailures_ResetsFailureCount()
    {
        var state = CreateUpState();
        state.Apply(Failure(minute: 1), Threshold);
        state.Apply(Failure(minute: 2), Threshold);
        state.Apply(Success(minute: 3), Threshold);

        var transition = state.Apply(Failure(minute: 4), Threshold);

        Assert.Null(transition);
        AssertState(state, TargetStatus.Up, failures: 1, downSince: null);
    }

    [Fact]
    public void Apply_UnknownFailuresThenSuccess_ResetsFailureCount()
    {
        var state = CreateState();
        state.Apply(Failure(minute: 0), Threshold);
        state.Apply(Failure(minute: 1), Threshold);

        state.Apply(Success(minute: 2), Threshold);

        AssertState(state, TargetStatus.Up, failures: 0, downSince: null);
    }

    [Fact]
    public void Apply_SecondOutageAfterRecovery_BecomesDownAgain()
    {
        var state = CreateDownState();
        state.Apply(Success(minute: 3), Threshold);

        Assert.Null(state.Apply(Failure(minute: 4), Threshold));
        Assert.Null(state.Apply(Failure(minute: 5), Threshold));
        var transition = state.Apply(Failure(minute: 6), Threshold);

        AssertTransition(transition, TargetStatus.Up, TargetStatus.Down, minute: 6, downTime: null);
        AssertState(state, TargetStatus.Down, failures: 3, downSince: At(6));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Apply_ThresholdBelowOne_ThrowsAndKeepsState(int threshold)
    {
        var state = CreateState();

        Assert.Throws<ArgumentOutOfRangeException>(() => state.Apply(Failure(minute: 0), threshold));
        AssertState(state, TargetStatus.Unknown, failures: 0, downSince: null);
    }

    [Fact]
    public void Apply_ResultOfAnotherTarget_ThrowsAndKeepsState()
    {
        var state = CreateState();
        var result = new CheckResult("nas", false, null, At(0));

        Assert.Throws<ArgumentException>(() => state.Apply(result, Threshold));
        AssertState(state, TargetStatus.Unknown, failures: 0, downSince: null);
    }

    private static TargetState CreateState() => new() { TargetName = TargetName };

    private static TargetState CreateUpState()
    {
        var state = CreateState();
        state.Apply(Success(minute: 0), Threshold);
        return state;
    }

    // Down с минуты 2: неудачи на минутах 0, 1 и 2
    private static TargetState CreateDownState()
    {
        var state = CreateState();
        for (var minute = 0; minute < Threshold; minute++)
        {
            state.Apply(Failure(minute), Threshold);
        }
        return state;
    }

    private static DateTimeOffset At(int minute) => Start.AddMinutes(minute);

    private static CheckResult Success(int minute) =>
        new(TargetName, true, TimeSpan.FromMilliseconds(12), At(minute));

    private static CheckResult Failure(int minute) =>
        new(TargetName, false, null, At(minute));

    private static void AssertState(
        TargetState state, TargetStatus status, int failures, DateTimeOffset? downSince)
    {
        Assert.Equal(status, state.TargetStatus);
        Assert.Equal(failures, state.Failures);
        Assert.Equal(downSince, state.DownSince);
    }

    private static void AssertTransition(
        StateTransition? transition, TargetStatus before, TargetStatus after, int minute, TimeSpan? downTime)
    {
        Assert.Equal(new StateTransition(TargetName, before, after, At(minute), downTime), transition);
    }
}
