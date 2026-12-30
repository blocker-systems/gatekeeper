using BlockerSystems.Gatekeeper.Enums;

namespace BlockerSystems.Gatekeeper.Helpers;

public class Access
{
    public bool IsGranted { get; private init; }
    public Result Result { get; private init; } = Result.NotMatched;

    public static Access Granted() => new Access { IsGranted  = true, Result = Result.Matched };
    public static Access Denied() => new Access { Result = Result.Matched };
    public static Access NoResult() => new Access { Result = Result.NotMatched };
}
