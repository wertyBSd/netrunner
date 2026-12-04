using System;
using System.Linq;

namespace Netrunner;

/// <summary>Simple but reasonable heuristic opponent. Uses only legal engine actions.</summary>
public static class AiController
{
    public static void TakeTurn(GameEngine g, Side side)
    {
        for (var guard = 0; guard < 24 && g.S.Winner == null && g.S.Current == side && g.S.Run == null; guard++)
        {
            if (g.S.Player(side).Clicks <= 0) break;
            if (side == Side.Runner) { RunnerAction(g); continue; }
            CorpAction(g);
        }
        if (g.S.Winner == null && g.S.Current == side && g.S.Run == null)
            g.EndTurn(side);
    }

    private static void RunnerAction(GameEngine g)
    {
        var p = g.Runner;

        // Cheap money events first.
        foreach (var code in new[] { "01050", "01019", "01049" })
        {
            var card = p.Hand.FirstOrDefault(c => c.Data.Code == code);
            if (card != null && p.Credits >= card.Data.Cost && g.Play(Side.Runner, card.Uid) == "") return;
        }

        // Income from installed economy cards.
        foreach (var card in p.Installed.Where(c => c.Data.Code is "01044" or "01053"))
            if (g.UseClickAbility(Side.Runner, card.Uid) == "") return;

        // Install missing breakers.
        var iceTypes = g.Corp.Servers.SelectMany(s => s.Ice).Select(g.IceType).ToList();
        var priorities = new[] { "code gate", "barrier", "sentry" };
        foreach (var type in priorities)
        {
            if (p.Installed.Any(c => c.Data.Subtype.ToLowerInvariant().Contains(type))) continue;
            var breaker = p.Hand
                .Where(c => c.Data.Type == "Program" && c.Data.Subtype.ToLowerInvariant().Contains(type))
                .OrderBy(c => c.Data.Cost).FirstOrDefault();
            if (breaker == null) continue;
            var discount = p.Identity?.Data.Code == "01033" ? 1 : 0;
            if (p.Credits >= breaker.Data.Cost - discount &&
                p.MemoryUsed + breaker.Data.MemoryUnits <= p.MemoryLimit &&
                g.Install(Side.Runner, breaker.Uid) == "") return;
        }

        // Extra memory / link hardware.
        foreach (var card in p.Hand.Where(c => c.Data.Code is "01038" or "01041" or "01052"))
            if (p.Credits >= card.Data.Cost && g.Install(Side.Runner, card.Uid) == "") return;

        if (p.Credits < 6 && p.Clicks > 1)
        {
            if (g.GainCredit(Side.Runner) == "") return;
        }

        if (p.Hand.Count <= 3)
        {
            var drawer = p.Hand.FirstOrDefault(c => c.Data.Code == "01034");
            if (drawer != null && g.Play(Side.Runner, drawer.Uid) == "") return;
            if (g.Draw(Side.Runner) == "") return;
        }

        // Prefer a remote with an agenda; otherwise R&D, then HQ.
        var targets = g.Corp.Servers
            .OrderBy(s => s.IsRemote && s.Root.Any(c => c.Data.IsAgenda) ? 0 : 1)
            .ThenBy(s => s.IsRemote ? 1 : 0)
            .ThenBy(s => s.Ice.Count)
            .ToList();
        foreach (var server in targets)
            if (g.StartRun(Side.Runner, server.Name) == "") return;

        if (g.GainCredit(Side.Runner) == "") return;
        g.Draw(Side.Runner);
    }

    /// <summary>Corp decision when the runner approaches an unrezzed piece of ice.</summary>
    public static bool ShouldRez(GameEngine g, CardInstance ice)
    {
        if (ice.Rezzed || g.Corp.Credits < ice.Data.Cost) return false;
        var server = g.S.Run?.Server;
        var valuable = server != null && (server.IsRemote || server.Name is "HQ" or "R&D");
        return valuable && g.Corp.Credits >= ice.Data.Cost + (ice.Data.Cost > 4 ? 1 : 0);
    }

    public static void MaybeRez(GameEngine g)
    {
        var run = g.S.Run;
        if (run == null || run.Stage != RunStage.Approach) return;
        var ice = run.IceCard;
        if (ice != null && !ice.Rezzed && ShouldRez(g, ice))
            g.Approach(Side.Runner, true);
    }

    /// <summary>Resolve an AI-controlled runner's encounter/run until it ends.</summary>
    public static void ResolveRun(GameEngine g)
    {
        for (var guard = 0; guard < 20 && g.S.Run != null && g.S.Winner == null; guard++)
        {
            var run = g.S.Run;
            if (run.Stage == RunStage.Approach)
            {
                g.Approach(Side.Runner, false);
                continue;
            }
            if (run.Stage != RunStage.Encounter) break;

            var ice = run.IceCard!;
            var abilities = g.BreakerAbilities()
                .Where(a => g.Runner.Credits >= a.Cost)
                .ToList();

            var iceStrength = ice.Data.Strength + ice.Advancements;
            if (run.Boost < iceStrength)
            {
                var boost = abilities.Where(a => a.IsBoost)
                    .OrderBy(a => a.Cost).FirstOrDefault();
                if (boost != null && g.UseBreaker(Side.Runner, boost) == "") continue;
            }
            var total = g.SubroutineCount(ice);
            if (run.Broken < total)
            {
                var breaker = abilities.Where(a => !a.IsBoost)
                    .FirstOrDefault(a => a.IceType == "ice" || a.IceType == g.IceType(ice));
                if (breaker != null && g.UseBreaker(Side.Runner, breaker) == "") continue;
            }
            if (g.ContinueRun(Side.Runner) != "") break;
        }
    }

    private static void CorpAction(GameEngine g)
    {
        var p = g.Corp;
        var hand = p.Hand;

        // Economy operations.
        foreach (var code in new[] { "01110", "01098", "01083" })
        {
            var card = hand.FirstOrDefault(c => c.Data.Code == code);
            if (card != null && p.Credits >= card.Data.Cost && g.Play(Side.Corp, card.Uid) == "") return;
        }

        // Score an agenda that is ready.
        foreach (var server in p.Servers.Where(s => s.IsRemote))
        foreach (var agenda in server.Root.Where(c => c.Data.IsAgenda).ToList())
            if (agenda.Advancements >= g.EffectiveAdvancementCost(agenda) - 1 && p.Credits >= 1 &&
                g.Advance(Side.Corp, agenda.Uid) == "") return;

        // Advance installed cards before spending clicks on other things.
        var advanceable = p.Servers.Where(s => s.IsRemote)
            .SelectMany(s => s.Root)
            .Where(c => g.CanAdvance(c) &&
                (c.Data.IsAgenda ? c.Advancements < g.EffectiveAdvancementCost(c) : c.Advancements < 2))
            .OrderByDescending(c => c.Data.IsAgenda)
            .FirstOrDefault();
        if (advanceable != null && p.Credits >= 1 && g.Advance(Side.Corp, advanceable.Uid) == "") return;

        // Protect central servers.
        var ice = hand.Where(c => c.Data.Type == "ICE").OrderBy(c => c.Data.Cost).FirstOrDefault();
        if (ice != null)
        {
            var target = p.Servers
                .OrderBy(s => s.IsRemote && s.Root.Any(c => c.Data.IsAgenda) ? 0 : 1)
                .ThenBy(s => s.Ice.Count)
                .ThenBy(s => s.Name == "R&D" ? 0 : s.Name == "HQ" ? 1 : 2)
                .FirstOrDefault();
            if (target != null && p.Credits >= ice.Data.Cost &&
                g.Install(Side.Corp, ice.Uid, target.Name) == "")
            {
                if (ice.Data.Cost <= 4 && g.S.Run == null)
                    g.Rez(Side.Corp, ice.Uid); // rez cheap central ice to threaten the runner
                return;
            }
        }

        // Install agendas only into a remote that already has at least one layer of ice.
        var agendaCard = hand.FirstOrDefault(c => c.Data.IsAgenda);
        if (agendaCard != null && p.Credits >= agendaCard.Data.Cost &&
            p.Servers.Any(s => s.IsRemote && s.Ice.Count > 0) &&
            p.Servers.Count(s => s.IsRemote) < 3)
        {
            if (g.Install(Side.Corp, agendaCard.Uid) == "") return;
        }

        // Income assets.
        var asset = hand.FirstOrDefault(c => c.Data.Code is "01109" or "01108")
                    ?? hand.FirstOrDefault(c => c.Data.Type == "Asset");
        if (asset != null && p.Credits >= asset.Data.Cost + 1)
        {
            if (g.Install(Side.Corp, asset.Uid) == "")
            {
                var installed = p.Servers.SelectMany(s => s.Root).FirstOrDefault(c => c.Data.Code == asset.Data.Code);
                if (installed != null && p.Credits >= installed.Data.Cost + 1) g.Rez(Side.Corp, installed.Uid);
                return;
            }
        }

        if (p.Credits < 8 && g.GainCredit(Side.Corp) == "") return;
        if (p.Hand.Count < 4 && g.Draw(Side.Corp) == "") return;
        g.GainCredit(Side.Corp);
    }
}
