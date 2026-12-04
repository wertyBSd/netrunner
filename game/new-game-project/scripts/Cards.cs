using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace Netrunner;

/// <summary>Serialized card definition, produced by build_game_data.py.</summary>
public sealed class CardData
{
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("title_ru")] public string TitleRu { get; set; } = "";
    [JsonPropertyName("text_ru")] public string TextRu { get; set; } = "";
    [JsonPropertyName("text_en")] public string TextEn { get; set; } = "";
    [JsonPropertyName("side")] public string Side { get; set; } = "";
    [JsonPropertyName("faction")] public string Faction { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("subtype")] public string Subtype { get; set; } = "";
    [JsonPropertyName("cost")] public int Cost { get; set; }
    [JsonPropertyName("strength")] public int Strength { get; set; }
    [JsonPropertyName("trash")] public int TrashCost { get; set; } = -1;
    [JsonPropertyName("agenda_points")] public int AgendaPoints { get; set; }
    [JsonPropertyName("advancement_cost")] public int AdvancementCost { get; set; }
    [JsonPropertyName("memory_units")] public int MemoryUnits { get; set; }
    [JsonPropertyName("influence")] public int Influence { get; set; }
    [JsonPropertyName("uniqueness")] public bool Uniqueness { get; set; }
    [JsonPropertyName("base_link")] public int BaseLink { get; set; }
    [JsonPropertyName("influence_limit")] public int InfluenceLimit { get; set; }
    [JsonPropertyName("minimum_deck_size")] public int MinimumDeckSize { get; set; }
    [JsonPropertyName("quantity")] public int Quantity { get; set; }
    [JsonPropertyName("set_code")] public string SetCode { get; set; } = "";
    [JsonPropertyName("set_name")] public string SetName { get; set; } = "";
    [JsonPropertyName("number")] public int Number { get; set; }
    [JsonPropertyName("progress")] public double Progress { get; set; }

    public bool IsAgenda => Type == "Agenda";
    public bool IsIce => Type == "ICE";
    public bool IsIdentity => Type == "Identity";
    public string DisplayName => string.IsNullOrWhiteSpace(TitleRu) ? Title : TitleRu;
}

/// <summary>A physical card in a deck / hand / server.</summary>
public sealed class CardInstance
{
    private static int _nextUid;
    public string Uid { get; } = "c" + (++_nextUid);
    public CardData Data { get; }
    public int Advancements { get; set; }
    public bool Rezzed { get; set; }
    public bool Installed { get; set; }
    public int HostedCounters { get; set; }

    public CardInstance(CardData data) => Data = data;

    public override string ToString() => Data.DisplayName;
}

public interface IDeckProvider
{
    List<(string Code, int Count)> RunnerDeck(CardDb db);
    List<(string Code, int Count)> CorpDeck(CardDb db);
}

/// <summary>Loads and caches all card definitions.</summary>
public sealed class CardDb
{
    private static CardDb? _instance;
    public static CardDb Instance => _instance ??= new CardDb();

    private readonly Dictionary<string, CardData> _byCode = new();
    public IReadOnlyList<CardData> All { get; }
    public IReadOnlyList<CardData> Core { get; }

    private CardDb()
    {
        using var file = Godot.FileAccess.Open("res://data/cards.json", Godot.FileAccess.ModeFlags.Read);
        if (file == null)
            throw new Exception("Cannot open res://data/cards.json. Run build_game_data.py first.");
        var json = file.GetAsText();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var cards = JsonSerializer.Deserialize<List<CardData>>(json, options) ?? new();
        foreach (var card in cards)
            _byCode[card.Code] = card;
        All = cards;
        Core = cards.Where(c => c.SetCode == "core").ToList();
    }

    public CardData Get(string code) =>
        _byCode.TryGetValue(code, out var card)
            ? card
            : throw new KeyNotFoundException("Unknown card code: " + code);

    public bool TryGet(string code, out CardData card) => _byCode.TryGetValue(code, out card!);

    public List<CardInstance> BuildDeck(IEnumerable<(string Code, int Count)> entries)
    {
        var deck = new List<CardInstance>();
        foreach (var (code, count) in entries)
        {
            var card = Get(code);
            for (var i = 0; i < count; i++)
                deck.Add(new CardInstance(card));
        }
        return deck;
    }
}

/// <summary>Two fixed, legal Core Set decks used by free play and the tutorial.</summary>
public sealed class CoreDecks : IDeckProvider
{
    // Runner: Kate "Mac" McCaffrey (Shaper), 45 cards, 3/15 influence.
    // Simple economy, all three breaker types, AI backup, damage prevention.
    private static readonly (string, int)[] Runner =
    {
        ("01033", 1), ("01034", 3), ("01035", 2), ("01036", 3),
        ("01038", 2), ("01040", 2), ("01041", 1), ("01042", 2),
        ("01043", 3), ("01044", 2), ("01045", 2), ("01046", 2),
        ("01047", 1), ("01048", 2), ("01049", 3), ("01050", 3),
        ("01051", 3), ("01052", 2), ("01053", 3), ("01019", 3),
    };

    // Corp: Weyland Consortium: Building a Better World, 45 cards, 9/15 influence.
    // 11 agendas, cheap ETR ice, economy and tag punishment.
    private static readonly (string, int)[] Corp =
    {
        ("01093", 1), ("01094", 3), ("01095", 2), ("01106", 3),
        ("01107", 3), ("01103", 3), ("01113", 3), ("01111", 3),
        ("01112", 2), ("01104", 2), ("01102", 1), ("01109", 2),
        ("01108", 2), ("01096", 1), ("01110", 3), ("01098", 3),
        ("01100", 2), ("01105", 1), ("01091", 2), ("01092", 1),
        ("01083", 2),
    };

    public List<(string Code, int Count)> RunnerDeck(CardDb db) => Filtered(Runner, db);
    public List<(string Code, int Count)> CorpDeck(CardDb db) => Filtered(Corp, db);

    private static List<(string Code, int Count)> Filtered((string, int)[] entries, CardDb db) =>
        entries.Where(e => db.TryGet(e.Item1, out _)).Select(e => (e.Item1, e.Item2)).ToList();
}
