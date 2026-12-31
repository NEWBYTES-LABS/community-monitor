namespace CommunityMonitor.Api.Domain;

public static class UserLevel
{
    public static int Compute(int reportCount) => reportCount switch
    {
        >= 21 => 3,
        >= 6 => 2,
        >= 1 => 1,
        _ => 0,
    };
}
