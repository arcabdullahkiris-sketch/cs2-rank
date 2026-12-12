using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Cvars;

namespace ShortHandedMoney;

// Eksik oyunlu takima (orn. 4v5, 5v6, 6v7) her raunt basinda oyuncu basi 350$ ekler.
// Ilk raunt ve ikinci yarinin ilk raunt (tabanca raunt) haric.
public class ShortHandedMoney : BasePlugin
{
    public override string ModuleName => "ShortHandedMoney";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "4 Boyut";

    private const int Bonus = 350;

    public override void Load(bool hotReload)
    {
        RegisterEventHandler<EventRoundStart>(OnRoundStart);
    }

    private HookResult OnRoundStart(EventRoundStart ev, GameEventInfo info)
    {
        var proxy = Utilities.FindAllEntitiesByDesignerName<CCSGameRulesProxy>("cs_gamerules").FirstOrDefault();
        var rules = proxy?.GameRules;
        if (rules == null || rules.WarmupPeriod) return HookResult.Continue;

        int played = rules.TotalRoundsPlayed;
        int maxRounds = ConVar.Find("mp_maxrounds")?.GetPrimitiveValue<int>() ?? 24;
        int half = Math.Max(1, maxRounds / 2);
        if (played == 0 || played == half) return HookResult.Continue;

        var players = Utilities.GetPlayers()
            .Where(p => p != null && p.IsValid && !p.IsBot && !p.IsHLTV && (p.TeamNum == 2 || p.TeamNum == 3))
            .ToList();
        int t = players.Count(p => p.TeamNum == 2);
        int ct = players.Count(p => p.TeamNum == 3);
        if (t == ct || t == 0 || ct == 0) return HookResult.Continue;

        byte shortTeam = t < ct ? (byte)2 : (byte)3;
        int maxMoney = ConVar.Find("mp_maxmoney")?.GetPrimitiveValue<int>() ?? 16000;

        foreach (var p in players.Where(p => p.TeamNum == shortTeam))
        {
            var money = p.InGameMoneyServices;
            if (money == null) continue;
            money.Account = Math.Min(maxMoney, money.Account + Bonus);
            Utilities.SetStateChanged(p, "CCSPlayerController", "m_pInGameMoneyServices");
            p.PrintToChat($" \u0004[Eksik takim destegi]\u0001 +${Bonus}");
        }
        return HookResult.Continue;
    }
}
