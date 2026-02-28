using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Translations;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;

namespace AdvertisementPlugin;

public class Advertisement : BasePlugin
{
    public override string ModuleName    => "Advertisement";
    public override string ModuleAuthor  => "broo";
    public override string ModuleVersion => "1.0.0";

    private PluginConfig _config = null!;

    private readonly List<Timer>       _activeTimers = new();
    private readonly PlayerHtmlState[] _htmlStates   = new PlayerHtmlState[65];

    // ---------------------------------------------------------------------------
    // Plugin lifecycle
    // ---------------------------------------------------------------------------

    public override void Load(bool hotReload)
    {
        _config = ReadConfig();

        RegisterEventHandler<EventPlayerConnectFull>(HandlePlayerConnect);
        RegisterListener<Listeners.OnClientAuthorized>((slot, _) => _htmlStates[slot] = new());
        RegisterListener<Listeners.OnTick>(TickHtmlCenter);

        ScheduleAdTimers();

        AddCommand("css_advert_reload", "Reload advertisement config", OnReloadCommand);

        if (hotReload)
        {
            foreach (var p in Utilities.GetPlayers())
                _htmlStates[p.Slot] = new();
        }
    }

    // ---------------------------------------------------------------------------
    // Welcome message
    // ---------------------------------------------------------------------------

    private HookResult HandlePlayerConnect(EventPlayerConnectFull @event, GameEventInfo _)
    {
        var player = @event.Userid;

        if (_config.Welcome is null || player is null || !player.IsValid || player.IsBot)
            return HookResult.Continue;

        var welcome = _config.Welcome;

        AddTimer(welcome.Delay, () =>
        {
            if (player is null || !player.IsValid) return;

            var text = BuildMessage(welcome.Text, player);

            switch (welcome.Type)
            {
                case OutputType.Chat:
                    player.PrintToChat($" {text}");
                    break;
                case OutputType.Center:
                    player.PrintToCenter(text);
                    break;
                case OutputType.CenterHtml:
                    StartHtmlDisplay(_htmlStates[player.Slot], text);
                    break;
            }
        });

        return HookResult.Continue;
    }

    // ---------------------------------------------------------------------------
    // Center HTML tick loop
    // ---------------------------------------------------------------------------

    private void TickHtmlCenter()
    {
        foreach (var player in Utilities.GetPlayers())
        {
            if (player is null || !player.IsValid || player.IsBot) continue;

            var state = _htmlStates[player.Slot];
            if (!state.Active) continue;

            if (!CanShowHtml(player)) continue;

            double elapsed = TimeSpan.FromSeconds(state.Ticks / 64.0).TotalSeconds;
            double limit   = _config.HtmlDuration ?? 5.0;

            if (elapsed < limit)
            {
                player.PrintToCenterHtml(state.Text);
                state.Ticks++;
            }
            else
            {
                state.Active = false;
            }
        }
    }

    private bool CanShowHtml(CCSPlayerController player)
    {
        return _config.HtmlOnlyForDead switch
        {
            true  => !player.PawnIsAlive,
            false => player.PawnIsAlive,
            null  => true
        };
    }

    // ---------------------------------------------------------------------------
    // Ad rotation
    // ---------------------------------------------------------------------------

    private void ScheduleAdTimers()
    {
        foreach (var block in _config.AdBlocks)
        {
            _activeTimers.Add(
                AddTimer(block.Interval, () => BroadcastNextMessage(block), TimerFlags.REPEAT)
            );
        }
    }

    private void ClearTimers()
    {
        foreach (var t in _activeTimers) t.Kill();
        _activeTimers.Clear();
    }

    private void BroadcastNextMessage(AdBlock block)
    {
        var entry = block.NextEntry;

        foreach (var (channel, raw) in entry)
        {
            switch (channel)
            {
                case "Chat":
                    BroadcastChat(raw);
                    break;
                case "Center":
                    BroadcastCenter(raw);
                    break;
                case "CenterHtml":
                    BroadcastCenterHtml(raw);
                    break;
            }
        }
    }

    // ---------------------------------------------------------------------------
    // Broadcast helpers
    // ---------------------------------------------------------------------------

    private void BroadcastChat(string raw)
    {
        foreach (var player in GetHumanPlayers())
            player.PrintToChat($" {BuildMessage(raw, player)}");
    }

    private void BroadcastCenter(string raw)
    {
        foreach (var player in GetHumanPlayers())
        {
            var text = BuildMessage(raw, player);

            if (_config.CenterAsHtml == true)
                StartHtmlDisplay(_htmlStates[player.Slot], text);
            else
                player.PrintToCenter(text);
        }
    }

    private void BroadcastCenterHtml(string raw)
    {
        foreach (var player in GetHumanPlayers())
            StartHtmlDisplay(_htmlStates[player.Slot], BuildMessage(raw, player));
    }

    private static IEnumerable<CCSPlayerController> GetHumanPlayers() =>
        Utilities.GetPlayers().Where(p => p.IsValid && !p.IsBot);

    private static void StartHtmlDisplay(PlayerHtmlState state, string text)
    {
        state.Active = true;
        state.Ticks  = 0;
        state.Text   = text;
    }

    // ---------------------------------------------------------------------------
    // Tag replacement
    // ---------------------------------------------------------------------------

    private string BuildMessage(string template, CCSPlayerController player)
    {
        var map = NativeAPI.GetMapName();

        var result = template
            .Replace("{PLAYERNAME}",  player.PlayerName)
            .Replace("{MAP}",         map)
            .Replace("{TIME}",        DateTime.Now.ToString("HH:mm:ss"))
            .Replace("{DATE}",        DateTime.Now.ToString("dd.MM.yyyy"))
            .Replace("{SERVERNAME}",  ConVar.Find("hostname")!.StringValue)
            .Replace("{IP}",          ConVar.Find("ip")!.StringValue)
            .Replace("{PORT}",        ConVar.Find("hostport")!.GetPrimitiveValue<int>().ToString())
            .Replace("{MAXPLAYERS}",  Server.MaxPlayers.ToString())
            .Replace("{PLAYERS}",     Utilities.GetPlayers()
                                         .Count(u => u.PlayerPawn.Value?.IsValid == true).ToString())
            .Replace("\n",            "\u2029");

        if (_config.MapAliases != null && _config.MapAliases.TryGetValue(map, out var alias))
            result = result.Replace(map, alias);

        return result.ReplaceColorTags();
    }

    // ---------------------------------------------------------------------------
    // Reload command
    // ---------------------------------------------------------------------------

    private void OnReloadCommand(CCSPlayerController? caller, CommandInfo _)
    {
        if (caller != null && !AdminManager.PlayerHasPermissions(caller, "@css/root"))
        {
            caller.PrintToChat(" \x04[Advertisement]\x01 У вас нет прав для этой команды.");
            return;
        }

        ClearTimers();
        _config = ReadConfig();
        ScheduleAdTimers();

        const string notice = "\x04[Advertisement]\x01 Конфигурация успешно перезагружена.";

        if (caller == null) Console.WriteLine(notice);
        else                caller.PrintToChat(notice);
    }

    // ---------------------------------------------------------------------------
    // Config
    // ---------------------------------------------------------------------------

    private PluginConfig ReadConfig()
    {
        var dir  = Path.Combine(Application.RootDirectory, "configs/plugins/Advertisement");
        var file = Path.Combine(dir, "Advertisement.json");

        Directory.CreateDirectory(dir);

        if (!File.Exists(file))
            return WriteDefaultConfig(file);

        return JsonSerializer.Deserialize<PluginConfig>(
            File.ReadAllText(file),
            new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip }
        )!;
    }

    private PluginConfig WriteDefaultConfig(string file)
    {
        var cfg = new PluginConfig
        {
            CenterAsHtml    = false,
            HtmlDuration    = 5,
            HtmlOnlyForDead = null,
            Welcome = new WelcomeConfig
            {
                Type  = OutputType.Chat,
                Text  = "{LIGHTGREEN}Добро пожаловать, {GREEN}{PLAYERNAME}{DEFAULT}! Приятной игры.",
                Delay = 3
            },
            AdBlocks = new List<AdBlock>
            {
                new()
                {
                    Interval = 40,
                    Messages = new List<Dictionary<string, string>>
                    {
                        new() { ["Chat"] = "{LIGHTBLUE}[ADS] {DEFAULT}Сайт сервера: {OLIVE}example.com" },
                        new() { ["Chat"] = "{LIGHTBLUE}[ADS] {DEFAULT}Текущая карта: {OLIVE}{MAP}" },
                        new()
                        {
                            ["Chat"]   = "{LIGHTBLUE}[ADS] {DEFAULT}Онлайн: {OLIVE}{PLAYERS}/{MAXPLAYERS}",
                            ["Center"] = "Онлайн: {PLAYERS} / {MAXPLAYERS}"
                        }
                    }
                }
            },
            MapAliases = new Dictionary<string, string>
            {
                ["de_mirage"]  = "Mirage",
                ["de_dust2"]   = "Dust II",
                ["de_inferno"] = "Inferno"
            }
        };

        File.WriteAllText(file, JsonSerializer.Serialize(cfg,
            new JsonSerializerOptions { WriteIndented = true }));

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[Advertisement] Создан конфиг по умолчанию: {file}");
        Console.ResetColor();

        return cfg;
    }
}

// =============================================================================
// Data models
// =============================================================================

public class PlayerHtmlState
{
    public bool   Active { get; set; }
    public string Text   { get; set; } = string.Empty;
    public int    Ticks  { get; set; }
}

public enum OutputType
{
    Chat       = 0,
    Center     = 1,
    CenterHtml = 2
}

public class WelcomeConfig
{
    [JsonPropertyName("MessageType")]
    public OutputType Type { get; set; }

    [JsonPropertyName("Message")]
    public required string Text { get; set; }

    [JsonPropertyName("DisplayDelay")]
    public float Delay { get; set; } = 2f;
}

public class AdBlock
{
    public float Interval { get; set; }
    public List<Dictionary<string, string>> Messages { get; set; } = new();

    private int _cursor;

    [JsonIgnore]
    public Dictionary<string, string> NextEntry => Messages[_cursor++ % Messages.Count];
}

public class PluginConfig
{
    [JsonPropertyName("PrintToCenterHtml")]
    public bool? CenterAsHtml { get; set; }

    [JsonPropertyName("HtmlCenterDuration")]
    public double? HtmlDuration { get; set; }

    [JsonPropertyName("ShowHtmlWhenDead")]
    public bool? HtmlOnlyForDead { get; set; }

    [JsonPropertyName("WelcomeMessage")]
    public WelcomeConfig? Welcome { get; set; }

    [JsonPropertyName("Ads")]
    public List<AdBlock> AdBlocks { get; set; } = new();

    [JsonPropertyName("MapsName")]
    public Dictionary<string, string>? MapAliases { get; set; }
}
