using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;

namespace MapChat;

// Isinma (warmup) sirasinda herkes sohbetten harita degistirebilir:
//   !harita mirage   |   .harita mirage   |   .map de_mirage   |   .map 3257582863
// Sadece asagidaki liste calisir; yonetici yetkisi gerekmez.
public class MapChat : BasePlugin
{
    public override string ModuleName => "MapChat";
    public override string ModuleVersion => "1.2.0";
    public override string ModuleAuthor => "4 Boyut";

    private static readonly Dictionary<string, string> Maps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mirage"] = "de_mirage", ["inferno"] = "de_inferno", ["dust2"] = "de_dust2", ["nuke"] = "de_nuke",
        ["ancient"] = "de_ancient", ["anubis"] = "de_anubis", ["overpass"] = "de_overpass", ["vertigo"] = "de_vertigo",
        ["train"] = "de_train", ["office"] = "de_office", ["italy"] = "de_italy", ["agency"] = "de_agency",
        ["palais"] = "ws:3257582863", ["3257582863"] = "ws:3257582863",
        ["whistle"] = "ws:3308613773", ["3308613773"] = "ws:3308613773",
        ["shortdust"] = "ws:3070581293", ["dustshort"] = "ws:3070581293", ["3070581293"] = "ws:3070581293",
        ["dustwingman"] = "ws:3439120481", ["3439120481"] = "ws:3439120481",
    };

    private DateTime _last = DateTime.MinValue;

    public override void Load(bool hotReload)
    {
        AddCommandListener("say", OnSay);
        AddCommandListener("say_team", OnSay);
    }

    private HookResult OnSay(CCSPlayerController player, CommandInfo info)
    {
        try
        {
            string text = (info.ArgString ?? "").Trim().Trim('"').Trim();
            string low = text.ToLowerInvariant();
            string rest = null;
            foreach (var p in new[] { "!harita", ".harita", ".map", "!map" })
            {
                if (low == p || low.StartsWith(p + " ")) { rest = low.Substring(p.Length).Trim(); break; }
            }
            if (rest == null) return HookResult.Continue;

            if (rest.StartsWith("de_")) rest = rest.Substring(3);
            if (!Maps.TryGetValue(rest, out var target))
            {
                Reply(player, " \u0004[Harita]\u0001 Kullanim: !harita mirage | inferno | dust2 | nuke | ancient | anubis | overpass | vertigo | train | office | italy | agency | palais | whistle | shortdust | dustwingman");
                return HookResult.Handled;
            }
            if (!InWarmup())
            {
                Reply(player, " \u0004[Harita]\u0001 Harita sadece isinmada degistirilebilir.");
                return HookResult.Handled;
            }
            if ((DateTime.UtcNow - _last).TotalSeconds < 15)
            {
                Reply(player, " \u0004[Harita]\u0001 Biraz bekleyin, harita zaten degisiyor.");
                return HookResult.Handled;
            }
            _last = DateTime.UtcNow;
            string who = player != null && player.IsValid ? player.PlayerName : "Biri";
            Server.PrintToChatAll($" \u0004[Harita]\u0001 {who}: {rest} haritasina geciliyor (3 sn)...");
            AddTimer(3.0f, () =>
            {
                if (target.StartsWith("ws:")) Server.ExecuteCommand("host_workshop_map " + target.Substring(3));
                else Server.ExecuteCommand("changelevel " + target);
            }, TimerFlags.STOP_ON_MAPCHANGE);
            return HookResult.Handled;
        }
        catch (Exception e)
        {
            Console.WriteLine("[MapChat] hata: " + e.Message);
            return HookResult.Continue;
        }
    }

    private static bool InWarmup()
    {
        try
        {
            var gr = Utilities.FindAllEntitiesByDesignerName<CCSGameRulesProxy>("cs_gamerules").FirstOrDefault();
            if (gr?.GameRules == null) return true;
            return gr.GameRules.WarmupPeriod;
        }
        catch { return true; }
    }

    private static void Reply(CCSPlayerController p, string msg)
    {
        if (p != null && p.IsValid) p.PrintToChat(msg); else Server.PrintToConsole(msg);
    }
}
