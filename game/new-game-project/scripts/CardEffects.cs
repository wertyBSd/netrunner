using System;
using System.Linq;

namespace Netrunner;

/// <summary>
/// Effects of the Core Set cards that the prebuilt decks and tutorial use.
/// Cards without a handler still work as vanilla cards (cost, strength, trash cost,
/// ICE subroutines and agenda points), and the fact is written to the log.
/// </summary>
public static class CardEffects
{
    public static void OnPlay(GameEngine game, CardInstance card, Side side)
    {
        if (side == Side.Corp && game.Corp.Identity?.Data.Code == "01093" &&
            card.Data.Subtype.Contains("Transaction", StringComparison.OrdinalIgnoreCase))
            game.GainCredits(Side.Corp, 1);

        switch (card.Data.Code)
        {
            // Runner events
            case "01050": game.GainCredits(Side.Runner, 9); break;             // Sure Gamble
            case "01019": game.GainCredits(Side.Runner, 3); break;             // Easy Mark
            case "01049": game.GainCredits(Side.Runner, 2); break;             // Infiltration
            case "01034": game.DrawMany(Side.Runner, 3); break;                // Diesel
            case "01035": game.SetInstallDiscount(3); break;                   // Modded
            case "01036": game.StartRunFromEvent("R&D", 2); break;             // The Maker's Eye
            case "01002": game.MoveToHandFromDiscard(Side.Runner, "01034"); break;

            // Corp operations
            case "01110": game.GainCredits(Side.Corp, 9); break;               // Hedge Fund
            case "01098": game.GainCredits(Side.Corp, 3); break;               // Beanstalk Royalties
            case "01083": game.DrawMany(Side.Corp, 3); break;                  // Anonymous Tip
            case "01059": game.AddClicks(Side.Corp, 2); break;                 // Biotic Labor
            case "01100":                                                       // Shipment from Kaguya
                var targets = game.Corp.Servers.SelectMany(s => s.Root)
                    .Where(game.CanAdvance).Take(2).ToList();
                foreach (var target in targets) target.Advancements++;
                if (targets.Count > 0)
                    game.Log("Груз из Кагуа: +1 маркер на " + targets.Count + " карт.");
                break;
            case "01058": game.MoveToHandFromDiscard(Side.Corp, "01110"); break; // Archived Memories
            case "01072":                                                       // Neural EMP
                if (game.S.RunnerMadeRunLastTurn)
                    game.ApplyDamage(Side.Runner, 1, "net", "Neural EMP");
                else game.Log("Neural EMP: хакер не делал взлом в прошлом ходу.");
                break;
            case "01099":                                                       // Scorched Earth
                if (game.Runner.Tags > 0)
                    game.ApplyDamage(Side.Runner, 4, "meat", "Выжженная земля");
                else game.Log("Выжженная земля: хакер не помечен, эффект не сработал.");
                break;
            case "01086":                                                       // SEA Source
                if (game.DoTrace(3)) game.GiveTag(Side.Runner, 1, "SEA Source");
                break;
            case "01084":                                                       // Closed Accounts
                if (game.Runner.Tags > 0)
                {
                    game.Log("Закрытые счета: хакер потерял " + game.Runner.Credits + " кредитов.");
                    game.Runner.Credits = 0;
                }
                break;
            default:
                if (!string.IsNullOrWhiteSpace(card.Data.TextEn))
                    game.Log($"«{card.Data.DisplayName}»: эффект не реализован, карта разыграна.");
                break;
        }
    }

    public static void OnInstall(GameEngine game, CardInstance card, Side side)
    {
        switch (card.Data.Code)
        {
            case "01053": card.HostedCounters = 12; break; // Armitage Codebusting
            case "01056": card.HostedCounters = 12; break; // Adonis Campaign
            case "01108": card.HostedCounters = 3; break;  // Melange Mining Corp.
            case "01001":                                   // Noise
                if (game.Corp.Deck.Count > 0)
                {
                    var top = game.Corp.Deck[0];
                    game.Corp.Deck.RemoveAt(0);
                    game.Corp.Discard.Add(top);
                    game.Log("Нойз: верхняя карта R&D отправлена в архив.");
                }
                break;
        }
    }

    public static void OnRez(GameEngine game, CardInstance card)
    {
        if (card.Data.Code == "01092")
            game.Log("Район СанСан: агенды в этом сервере требуют на 1 маркер меньше.");
    }

    public static void OnScore(GameEngine game, CardInstance card)
    {
        switch (card.Data.Code)
        {
            case "01081": game.AddAstroToken(); break;                          // AstroScript
            case "01082": game.GiveTag(Side.Runner, 2, "Экстренные новости"); break;
            case "01094":                                                       // Hostile Takeover
                game.GainCredits(Side.Corp, 7);
                game.Corp.BadPublicity++;
                break;
            case "01095": game.GiveTag(Side.Runner, 1, "Награда за голову"); break;
            case "01055": game.GainCredits(Side.Corp, 3); break;                // Accelerated Beta Test
            case "01106": game.GainCredits(Side.Corp, 3); break;                // Priority Requisition
        }
        if (game.Corp.Identity?.Data.Code == "01067")
            game.ApplyDamage(Side.Runner, 1, "net", "Джинтэки: агенда засчитана");
    }

    public static void OnSteal(GameEngine game, CardInstance card)
    {
        if (game.Corp.Identity?.Data.Code == "01067")
            game.ApplyDamage(Side.Runner, 1, "net", "Джинтэки: агенда украдена");
        if (card.Data.Code == "01081") game.Log("Украден АстроСкрипт — маркеры корпорации не увеличиваются.");
    }

    /// <summary>Returns true if the ambush already resolved and the card should not be trashed.</summary>
    public static bool OnAccess(GameEngine game, CardInstance card, Server server, RunState run)
    {
        switch (card.Data.Code)
        {
            case "01069": // Project Junebug
                if (game.Corp.Credits >= 1 && card.Advancements > 0)
                {
                    game.Corp.Credits--;
                    game.ApplyDamage(Side.Runner, card.Advancements * 2, "net", "Проект Майский жук");
                    return true;
                }
                break;
            case "01070": // Snare!
                if (game.Corp.Credits >= 4 && server.Name != "Archives")
                {
                    game.Corp.Credits -= 4;
                    game.ApplyDamage(Side.Runner, 3, "net", "Ловушка!");
                    game.GiveTag(Side.Runner, 1, "Ловушка!");
                    return true;
                }
                break;
            case "01087": // Ghost Branch
                if (card.Advancements > 0)
                {
                    game.GiveTag(Side.Runner, card.Advancements, "Призрачный отдел");
                    return true;
                }
                break;
            case "01057": // Aggressive Secretary
                if (game.Corp.Credits >= 2 && card.Advancements > 0)
                {
                    game.Corp.Credits -= 2;
                    var victim = game.Runner.Installed.FirstOrDefault(c => c.Data.Type == "Program");
                    if (victim != null)
                    {
                        game.Runner.Installed.Remove(victim);
                        game.Runner.Discard.Add(victim);
                        game.Log("Агрессивный секретарь: утилизирована «" + victim.Data.DisplayName + "».");
                    }
                    return true;
                }
                break;
        }
        return false;
    }
}
