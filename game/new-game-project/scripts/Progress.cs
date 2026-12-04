using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Netrunner;

/// <summary>Story/tutorial unlocks. Saved under user://progress.json.</summary>
public static class ProgressStore
{
    private static readonly string Path = ProjectSettings.GlobalizePath("user://progress.json");
    private static readonly string[] TutorialRewards = { "02087", "02104", "02056", "05014" };

    public static HashSet<string> Unlocked { get; private set; } = new();
    public static bool TutorialCompleted { get; private set; }

    public static void Load()
    {
        try
        {
            if (!File.Exists(Path)) return;
            var data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(Path));
            if (data == null) return;
            TutorialCompleted = data.TutorialCompleted;
            Unlocked = data.Unlocked.Where(c => c != null).Select(c => c!).ToHashSet();
        }
        catch (Exception e)
        {
            GD.PushWarning("Cannot load progress: " + e.Message);
        }
    }

    public static void CompleteTutorial()
    {
        TutorialCompleted = true;
        foreach (var code in TutorialRewards) Unlocked.Add(code);
        Save();
    }

    public static void Unlock(string code)
    {
        Unlocked.Add(code);
        Save();
    }

    private static void Save()
    {
        try
        {
            var data = new SaveData { TutorialCompleted = TutorialCompleted, Unlocked = Unlocked.ToList() };
            File.WriteAllText(Path, JsonSerializer.Serialize(data));
        }
        catch (Exception e)
        {
            GD.PushWarning("Cannot save progress: " + e.Message);
        }
    }

    private sealed class SaveData
    {
        public bool TutorialCompleted { get; set; }
        public List<string> Unlocked { get; set; } = new();
    }
}

/// <summary>Base decks plus any cards unlocked by the story/tutorial.</summary>
public static class DeckFactory
{
    public static (List<(string, int)> Runner, List<(string, int)> Corp) Build(CardDb db)
    {
        var runner = new CoreDecks().RunnerDeck(db).ToList();
        var corp = new CoreDecks().CorpDeck(db).ToList();
        foreach (var code in ProgressStore.Unlocked)
        {
            if (!db.TryGet(code, out var card)) continue;
            if (card.IsIdentity) continue;
            var (list, replace) = card.Side == "Runner"
                ? (runner, card.Type switch
                {
                    "Event" => "01049", "Program" => "01051", "Hardware" => "01038",
                    "Resource" => "01052", _ => "01049"
                })
                : (corp, card.Type switch
                {
                    "ICE" => "01111", "Agenda" => "01106", "Asset" => "01096",
                    "Operation" => "01083", "Upgrade" => "01091", _ => "01083"
                });
            var entry = list.FirstOrDefault(e => e.Item1 == code);
            if (entry.Item1 != null) continue;
            var victim = list.FirstOrDefault(e => e.Item1 == replace && e.Item2 > 1);
            if (victim.Item1 == null) continue;
            list.Remove(victim);
            list.Add((victim.Item1, victim.Item2 - 1));
            list.Add((code, 1));
        }
        return (runner, corp);
    }
}
