using GameHub.ModRuntime;
using StardewValley;
using StardewValley.Menus;

namespace LookupAnything;

public sealed class LookupAnythingMod : IGameHubMod
{
    private IGameHubHost _host = null!;
    private ModConfig _config = new();

    public void Initialize(IGameHubHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        ModI18n.Initialize(_host.ModDirectory);
        _config = _host.Config.Read<ModConfig>();

        _host.Events.ButtonPressed += OnButtonPressed;

        _host.Console.RegisterCommand(
            "lookup_npc",
            "Opens the Lookup Anything card for a villager by name. Usage: lookup_npc <name>",
            (_, args) => HandleLookupNpcCommand(args));

        _host.Log.Info($"Lookup Anything initialized (LookupKey={_config.LookupKey}, GamepadCombo={_config.EnableGamepadCombo}).");
    }

    public void Shutdown()
    {
        if (_host == null)
            return;

        _host.Events.ButtonPressed -= OnButtonPressed;
    }

    private void OnButtonPressed(object? sender, GhButtonEventArgs e)
    {
        if (!Game1.hasLoadedGame || Game1.player == null)
            return;

        bool keyboardMatch = e.Button == _config.ResolveLookupButton();
        bool gamepadMatch = _config.EnableGamepadCombo &&
                            ((e.Button == GhButton.ControllerX && _host.Input.IsDown(GhButton.LeftShoulder)) ||
                             (e.Button == GhButton.LeftShoulder && _host.Input.IsDown(GhButton.ControllerX)));

        if (!keyboardMatch && !gamepadMatch)
            return;

        if (Game1.activeClickableMenu is LookupMenu activeLookup)
        {
            activeLookup.CloseAndRestore();
            _host.Input.Suppress(e.Button);
            return;
        }

        var cursor = _host.Input.GetCursorPosition();
        var subject = SubjectResolver.ResolveUnderCursor(cursor, _config);
        if (subject == null)
        {
            Game1.playSound("cancel");
            return;
        }

        IClickableMenu? previous = Game1.activeClickableMenu;
        Game1.activeClickableMenu = new LookupMenu(subject, previous, _config);
        Game1.playSound("bigSelect");
        _host.Input.Suppress(e.Button);
    }

    private void HandleLookupNpcCommand(string[] args)
    {
        if (!Game1.hasLoadedGame)
        {
            _host.Log.Warn("Load a save before running lookup_npc.");
            return;
        }

        string query = args.Length > 0 ? string.Join(" ", args) : "";
        if (string.IsNullOrWhiteSpace(query))
        {
            _host.Log.Warn("Usage: lookup_npc <name>");
            return;
        }

        NPC? npc = Game1.getCharacterFromName(query, mustBeVillager: false, includeEventActors: false);
        if (npc == null)
        {
            _host.Log.Warn($"Villager '{query}' not found.");
            return;
        }

        var subject = SubjectBuilder.BuildNpc(npc);
        Game1.activeClickableMenu = new LookupMenu(subject, Game1.activeClickableMenu, _config);
        Game1.playSound("bigSelect");
    }
}
