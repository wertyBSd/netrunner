using System;
using System.Linq;
using Godot;

namespace Netrunner;

/// <summary>Headless smoke test: create an empty selftest.flag in the project and run it.</summary>
public static class SelfTest
{
    public static void Run()
    {
        try
        {
            var db = CardDb.Instance;
            GD.Print($"SELFTEST cards={db.All.Count} core={db.Core.Count}");
            var (runner, corp) = DeckFactory.Build(db);
            GD.Print($"SELFTEST decks runner={runner.Sum(e => e.Item2)} corp={corp.Sum(e => e.Item2)}");

            var game = new GameEngine();
            game.Start(GameMode.Free, runner, corp);
            for (var i = 0; i < 300 && game.S.Winner == null; i++)
            {
                if (game.S.Run != null)
                {
                    AiController.MaybeRez(game);
                    if (game.S.Run != null && game.S.Current == Side.Corp &&
                        game.S.Run.Stage == RunStage.Approach)
                        game.Approach(Side.Runner, false);
                    if (game.S.Run != null && game.S.Current == Side.Runner)
                        AiController.ResolveRun(game);
                }
                else
                {
                    AiController.TakeTurn(game, game.S.Current);
                }
            }
            GD.Print($"SELFTEST result winner={game.S.Winner} reason={game.S.WinReason} " +
                     $"turn={game.S.Turn} runner={game.Runner.Score} corp={game.Corp.Score} " +
                     $"runs={game.S.SuccessfulRuns}");
            foreach (var line in game.S.Log.Skip(Math.Max(0, game.S.Log.Count - 8)))
                GD.Print("LOG " + line);

            TestTutorial();
            GD.Print("SELFTEST OK");
        }
        catch (Exception e)
        {
            GD.PrintErr("SELFTEST FAIL " + e);
        }
    }

    private static void TestTutorial()
    {
        var game = new GameEngine();
        var tutorial = new Tutorial(game);
        tutorial.Start(game);
        void Step(string name)
        {
            if (!tutorial.OnAction()) GD.PrintErr($"SELFTEST tutorial stuck at {tutorial.Index}: {name}");
            else GD.Print($"SELFTEST tutorial step {tutorial.Index}/{tutorial.Count} after {name}");
        }

        game.GainCredit(Side.Runner); Step("credit");
        var corroder = game.Runner.Hand.First(c => c.Data.Code == "01007");
        game.Install(Side.Runner, corroder.Uid); Step("install corroder");
        game.StartRun(Side.Runner, "HQ");
        game.Approach(Side.Runner, false);
        var boost = game.BreakerAbilities().First(a => a.IsBoost);
        game.UseBreaker(Side.Runner, boost);
        var breaker = game.BreakerAbilities().First(a => !a.IsBoost && a.IceType == "barrier");
        game.UseBreaker(Side.Runner, breaker);
        game.ContinueRun(Side.Runner); Step("run HQ");
        var agenda = game.Corp.Hand.First(c => c.Data.IsAgenda);
        game.Install(Side.Corp, agenda.Uid, "New"); Step("install agenda");
        var remoteAgenda = game.Corp.Servers.SelectMany(s => s.Root).First(c => c.Data.IsAgenda);
        game.Advance(Side.Corp, remoteAgenda.Uid);
        if (game.S.Winner == null) game.Advance(Side.Corp, remoteAgenda.Uid);
        Step("score agenda");
        game.S.Winner = null;
        game.StartRun(Side.Runner, "Remote 1");
        game.Approach(Side.Runner, false);
        var sentry = game.BreakerAbilities().First(a => !a.IsBoost && a.IceType == "code gate");
        var ice = game.S.Run!.IceCard!;
        for (var guard = 0; guard < 6 && game.S.Run != null && game.S.Run.Broken < game.SubroutineCount(ice); guard++)
            game.UseBreaker(Side.Runner, sentry);
        game.ContinueRun(Side.Runner); Step("steal agenda");
        GD.Print($"SELFTEST tutorial completed={tutorial.Completed}");
    }
}
