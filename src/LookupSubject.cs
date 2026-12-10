using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace LookupAnything;

internal sealed class LookupField
{
    public string Label { get; }
    public string Value { get; }
    public Color? AccentColor { get; }

    public LookupField(string label, string value, Color? accentColor = null)
    {
        Label = label;
        Value = value;
        AccentColor = accentColor;
    }
}

internal sealed class LookupSubject
{
    public string Title { get; }
    public string Subtitle { get; }
    public string? Description { get; }
    public List<LookupField> Fields { get; } = new();

    public NPC? PreviewNpc { get; set; }
    public Item? PreviewItem { get; set; }
    public Texture2D? PreviewTexture { get; set; }
    public Rectangle? PreviewSourceRect { get; set; }

    public LookupSubject(string title, string subtitle, string? description = null)
    {
        Title = title;
        Subtitle = subtitle;
        Description = description;
    }

    public void AddField(string label, string value, Color? accentColor = null)
    {
        if (!string.IsNullOrWhiteSpace(value))
            Fields.Add(new LookupField(label, value, accentColor));
    }
}
