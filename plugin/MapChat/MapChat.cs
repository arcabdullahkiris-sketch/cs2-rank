using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Timers;

namespace MapChat;

// Herkesin sohbetten harita degistirebilmesi: !harita mirage / !harita palais ...
// Sadece asagidaki listedeki haritalar calisir (yonetici yetkisi gerekmez).
public class MapChat : BasePlugin
{
    public override string ModuleName => "MapChat";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "4 Boyut";

    private static readonly Dictionary<string, string> Maps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mirage"] = "de_mirage", ["inferno"] = "de_inferno", ["dust2"] = "de_dust2", ["nuke"] = "de_nuke",
        ["ancient"] = "de_ancient", ["anubis"] = "de_anubis", ["overpass"] = "de_overpass", ["vertigo"] = "de_vertigo",
        ["train"] = "de_train", ["office"] = "de_office", ["italy"] = "de_italy", ["agency"] = "de_agency",
        ["palais"] = "ws:3257582863", ["whistle"] = "ws:3308613773",
    };

    private DateTime _last = DateTime.MinValue;

    [ConsoleCommand("css_harita", "Haritayi degistirir: !harita mirage")]
    public void OnHarita(CCSPlayerController player, CommandInfo cmd)
    {
        string arg = (cmd.ArgCount > 1 ? cmd.GetArg(1) : "").Trim().ToLowerInvariant();
        if (arg.StartsWith("de_")) arg = arg.Substring(3);
        if (!Maps.TryGetValue(arg, out var target))
        {
            Reply(player, " \u0004[Harita]\u0001 Kullanim: !harita mirage | inferno | dust2 | nuke | ancient | anubis | overpass | vertigo | train | office | italy | agency | palais | whistle");
            return;
        }
        if ((DateTime.UtcNow - _last).TotalSeconds < 15)
        {
            Reply(player, " \u0004[Harita]\u0001 Biraz bekleyin, harita zaten degisiyor.");
            return;
        }
        _last = DateTime.UtcNow;
        string who = player != null && player.IsValid ? player.PlayerName : "Biri";
        Server.PrintToChatAll($" \u0004[Harita]\u0001 {who}: {arg} haritasina geciliyor (3 sn)...");
        AddTimer(3.0f, () =>
        {
            if (target.StartsWith("ws:")) Server.ExecuteCommand("host_workshop_map " + target.Substring(3));
            else Server.ExecuteCommand("changelevel " + target);
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    private static void Reply(CCSPlayerController p, string msg)
    {
        if (p != null && p.IsValid) p.PrintToChat(msg); else Server.PrintToConsole(msg);
    }
}
