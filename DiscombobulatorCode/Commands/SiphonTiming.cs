using MegaCrit.Sts2.Core.Commands;

namespace Discombobulator.DiscombobulatorCode.Commands;

public static class SiphonTiming
{
    /// <summary> How long an auto-chosen relic glows: one full pulse of OutlineGlow. </summary>
    public const float AutoPickGlowSeconds = 1.4f;

    public const float AutoPickDelaySeconds = 0.6f;
    public const float AutoPickDelayFastSeconds = 0.3f;

    public static Task WaitAfterAutoPick() =>
        Cmd.CustomScaledWait(AutoPickDelayFastSeconds, AutoPickDelaySeconds, false, default);
}