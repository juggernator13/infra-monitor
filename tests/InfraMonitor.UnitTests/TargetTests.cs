using InfraMonitor.Domain.Availability;

namespace InfraMonitor.UnitTests;

public class TargetTests
{
    [Theory]
    [InlineData(199, false)]
    [InlineData(200, true)]
    [InlineData(299, true)]
    [InlineData(300, false)]
    public void IsExpectedStatusCode_CodesNotSet_Accepts2xxOnly(int code, bool expected)
    {
        var target = CreateTarget(httpCodes: null);

        Assert.Equal(expected, target.IsExpectedStatusCode(code));
    }

    [Theory]
    [InlineData(401, true)]
    [InlineData(200, false)]
    public void IsExpectedStatusCode_CodesSet_AcceptsOnlyListedCodes(int code, bool expected)
    {
        var target = CreateTarget(httpCodes: [401]);

        Assert.Equal(expected, target.IsExpectedStatusCode(code));
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(300, false)]
    public void IsExpectedStatusCode_EmptyCodes_BehavesAsNotSet(int code, bool expected)
    {
        var target = CreateTarget(httpCodes: []);

        Assert.Equal(expected, target.IsExpectedStatusCode(code));
    }

    [Fact]
    public void IsExpectedStatusCode_SourceListChangedAfterCreation_IgnoresChange()
    {
        var codes = new List<int> { 401 };
        var target = CreateTarget(codes);

        codes.Add(500);

        Assert.False(target.IsExpectedStatusCode(500));
    }

    private static Target CreateTarget(IReadOnlyList<int>? httpCodes) => new()
    {
        Name = "site",
        CheckType = CheckType.Http,
        HttpCodes = httpCodes
    };
}
