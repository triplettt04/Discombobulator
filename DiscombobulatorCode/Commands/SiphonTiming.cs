using MegaCrit.Sts2.Core.Commands;

namespace Discombobulator.DiscombobulatorCode.Commands;

public static class SiphonTiming
{
    /// <summary> How long a brief glow lasts (an auto-chosen potion, a Cooldown change): one full pulse of OutlineGlow. </summary>
    public const float FlashGlowSeconds = 1.4f;

    /// <summary> How long a "nothing to choose" thought bubble shows, like the base game's HAND_FULL/NO_DRAW. </summary>
    public const double NothingToChooseThinkSeconds = 2.0;

    public const float AutoPickDelaySeconds = 0.6f;
    public const float AutoPickDelayFastSeconds = 0.2f;

    public static Task WaitAfterAutoPick() =>
        Cmd.CustomScaledWait(AutoPickDelayFastSeconds, AutoPickDelaySeconds, false, default);
}