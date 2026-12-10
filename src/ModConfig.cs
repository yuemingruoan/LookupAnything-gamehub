using GameHub.ModRuntime;

namespace LookupAnything;

public sealed class ModConfig
{
    public string LookupKey { get; set; } = "F1";
    public bool EnableGamepadCombo { get; set; } = true;
    public bool ShowGiftTastesOnItems { get; set; } = true;
    public int ScrollStepPixels { get; set; } = 48;

    public GhButton ResolveLookupButton()
    {
        if (Enum.TryParse<GhButton>(LookupKey, ignoreCase: true, out var parsed) && parsed != GhButton.None)
            return parsed;
        return GhButton.F1;
    }
}
