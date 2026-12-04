using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Netrunner;

public enum Side { Runner, Corp }
public enum GameMode { Free, Tutorial, Story }
public enum RunStage { None, Approach, Encounter, Access, Finished }

public sealed class Server
{
    public string Name { get; }
    /// <summary>ICE from innermost (index 0) to outermost (last).</summary>
    public List<CardInstance> Ice { get; } = new();
    /// <summary>Agendas, assets and upgrades installed in the server.</summary>
    public List<CardInstance> Root { get; } = new();
    public bool IsRemote => Name.StartsWith("Remote", StringComparison.Ordinal);
    public Server(string name) => Name = name;
    public override string ToString() => Name;
}

public sealed class PlayerState
{
    public Side Side { get; }
    public string Name { get; set; } = "";
    public int Credits { get; set; }
    public int Clicks { get; set; } = 4;
    public int MaxHandSize { get; set; } = 5;
    public int Tags { get; set; }
    public int Score { get; set; }
    public int BadPublicity { get; set; }
    public int AstroTokens { get; set; }
    public CardInstance? Identity { get; set; }
    public List<CardInstance> Deck { get; } = new();
    public List<CardInstance> Hand { get; } = new();
    public List<CardInstance> Discard { get; } = new();
    public List<CardInstance> Scored { get; } = new();
    public List<CardInstance> Installed { get; } = new();
    public List<Server> Servers { get; } = new();

    public PlayerState(Side side) => Side = side;

    public int Link => (Identity?.Data.BaseLink ?? 0) +
        Installed.Where(c => c.Data.Code is "01039" or "01041" or "01052")
            .Sum(c => c.Data.Code == "01041" ? 2 : 1);
    public int MemoryUsed => Installed.Sum(c => c.Data.MemoryUnits);
    public int MemoryLimit => 4 +
        Installed.Where(c => c.Data.Code == "01038" || c.Data.Code == "01041").Sum(c => c.Data.Code == "01041" ? 2 : 1);
    public int InfluenceLimit => Identity?.Data.InfluenceLimit ?? 0;

    public IEnumerable<CardInstance> AllCards =>
        Hand.Concat(Installed).Concat(Discard).Concat(Scored)
            .Concat(Servers.SelectMany(s => s.Ice.Concat(s.Root)));
}

public sealed class RunState
{
    public Server Server { get; }
    public int IceIndex { get; set; }
    public RunStage Stage { get; set; } = RunStage.Approach;
    public int Boost { get; set; }
    public int Broken { get; set; }
    public int ExtraAccess { get; set; }
    public bool Successful { get; set; }
    public bool JackedOut { get; set; }
    public CardInstance? IceCard =>
        IceIndex >= 0 && IceIndex < Server.Ice.Count ? Server.Ice[IceIndex] : null;
    public RunState(Server server, int iceIndex) { Server = server; IceIndex = iceIndex; }
}

public sealed class BreakerAbility
{
    public CardInstance Card { get; init; } = null!;
    public bool IsBoost { get; init; }
    public int Amount { get; init; }
    public string IceType { get; init; } = "ice";
    public int Cost { get; init; }
    public string Label { get; init; } = "";
}

public sealed class GameState
{
    public PlayerState Runner { get; } = new(Side.Runner);
    public PlayerState Corp { get; } = new(Side.Corp);
    public Side Current { get; set; } = Side.Runner;
    public int Turn { get; set; } = 1;
    public bool RunnerMadeRunLastTurn { get; set; }
    public bool RunnerMadeSuccessfulRunLastTurn { get; set; }
    public int SuccessfulRuns { get; set; }
    public RunState? Run { get; set; }
    public Side? Winner { get; set; }
    public string WinReason { get; set; } = "";
    public List<string> Log { get; } = new();
    public GameMode Mode { get; set; } = GameMode.Free;

    public PlayerState Player(Side side) => side == Side.Runner ? Runner : Corp;
}

/// <summary>
/// Implements the core Android: Netrunner turn structure, runs, ICE, agenda scoring,
/// damage, traces and the simple effects of the Core Set cards used by the decks.
/// It does not know anything about the UI.
/// </summary>
public sealed class GameEngine
{
    private readonly CardDb _db = CardDb.Instance;
    private readonly Random _rng = new();
    private int _installDiscount;
    private bool _usedFreeInstall;
    private bool _usedCorpInstallBonus;
    private bool _netShieldUsed;

    public GameState S { get; private set; } = new();
    public event Action? Changed;

    public PlayerState Runner => S.Runner;
    public PlayerState Corp => S.Corp;
    public PlayerState CurrentPlayer => S.Player(S.Current);
    public bool IsHumanTurn(Side humanSide) => S.Current == humanSide && S.Winner == null && S.Run == null;

    public void Start(GameMode mode, List<(string Code, int Count)> runnerDeck,
        List<(string Code, int Count)> corpDeck, string? runnerIdentity = null,
        string? corpIdentity = null)
    {
        S = new GameState { Mode = mode };
        _installDiscount = 0;
        _usedFreeInstall = false;
        _netShieldUsed = false;
        _usedCorpInstallBonus = false;

        SetupPlayer(Runner, runnerDeck, runnerIdentity);
        SetupPlayer(Corp, corpDeck, corpIdentity);
        Corp.Servers.Add(new Server("HQ"));
        Corp.Servers.Add(new Server("R&D"));
        Corp.Servers.Add(new Server("Archives"));

        for (var i = 0; i < 5; i++) { DrawRaw(Runner); DrawRaw(Corp); }

        Log("Игра началась. Хакер: " + Runner.Name + ". Корпорация: " + Corp.Name + ".");
        BeginTurn(Side.Runner);
        Changed?.Invoke();
    }

    private void SetupPlayer(PlayerState player, List<(string Code, int Count)> deck, string? identityCode)
    {
        var cards = _db.BuildDeck(deck);
        var identity = cards.FirstOrDefault(c => c.Data.IsIdentity);
        if (identityCode != null)
        {
            var idData = _db.Get(identityCode);
            identity = new CardInstance(idData);
            cards.RemoveAll(c => c.Data.IsIdentity);
        }
        player.Identity = identity;
        player.Name = identity?.Data.DisplayName ?? (player.Side == Side.Runner ? "Хакер" : "Корпорация");
        player.Deck.AddRange(cards.Where(c => !c.Data.IsIdentity));
        Shuffle(player.Deck);
    }

    /// <summary>Used by tutorial lessons to hand control to a specific side.</summary>
    public void SetCurrentTurn(Side side)
    {
        S.Current = side;
        S.Run = null;
        S.Winner = null;
        S.Player(side).Clicks = 4;
        S.Player(side == Side.Runner ? Side.Corp : Side.Runner).Clicks = 0;
        ChangedSafe();
    }

    public Server GetServer(string name) =>
        S.Corp.Servers.FirstOrDefault(s => s.Name == name) ??
        throw new KeyNotFoundException("Unknown server: " + name);

    public void Log(string message)
    {
        S.Log.Add($"[{S.Turn}] {message}");
        if (S.Log.Count > 250) S.Log.RemoveAt(0);
    }

    private void ChangedSafe() => Changed?.Invoke();

    private static void Shuffle<T>(IList<T> list)
    {
        var rng = Environment.TickCount ^ (int)DateTime.Now.Ticks;
        var random = new Random(rng);
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void DrawRaw(PlayerState player)
    {
        if (player.Deck.Count == 0)
        {
            if (player.Side == Side.Runner) ApplyDamage(Side.Runner, 1, "net", "Пустой стек: 1 net damage");
            else Log("У корпорации закончилась колода R&D.");
            return;
        }
        var card = player.Deck[0];
        player.Deck.RemoveAt(0);
        player.Hand.Add(card);
    }

    private void BeginTurn(Side side)
    {
        var player = S.Player(side);
        player.Clicks = 4;
        _installDiscount = 0;
        _usedFreeInstall = false;
        _usedCorpInstallBonus = false;
        _netShieldUsed = false;
        S.Current = side;
        DrawRaw(player);
        foreach (var asset in Corp.Installed.Concat(Corp.Servers.SelectMany(s => s.Root))
                     .Where(c => c.Rezzed && (c.Data.Code == "01109" || c.Data.Code == "01056")))
        {
            var amount = asset.Data.Code == "01056" ? 3 : 1;
            Corp.Credits += amount;
            Log($"«{asset.Data.DisplayName}»: +{amount} кредитов в начале хода.");
        }
        if (side == Side.Runner)
        {
            player.Credits += 1 + player.BadPublicity;
            Log("Ход хакера: +1 кредит, добор 1 карты.");
        }
        else
        {
            Log("Ход корпорации: добор 1 карты.");
        }
    }

    public string EndTurn(Side side)
    {
        if (S.Winner != null) return "Игра завершена.";
        if (S.Current != side) return "Сейчас не ваш ход.";
        if (S.Run != null) return "Сначала завершите взлом.";

        S.RunnerMadeRunLastTurn = side == Side.Runner && S.RunnerMadeRunLastTurn;
        var player = S.Player(side);
        var excess = Math.Max(0, player.Hand.Count - player.MaxHandSize);
        var discarded = 0;
        for (var i = 0; i < excess; i++)
        {
            // The Corporation cannot discard agendas from HQ.
            var index = player.Hand.FindLastIndex(c => !c.Data.IsAgenda);
            if (index < 0) break;
            var card = player.Hand[index];
            player.Hand.RemoveAt(index);
            player.Discard.Add(card);
            discarded++;
        }
        if (discarded > 0) Log($"{player.Name}: сброс {discarded} карт до лимита руки.");

        S.RunnerMadeRunLastTurn = side == Side.Runner;
        S.RunnerMadeSuccessfulRunLastTurn = false;
        if (side == Side.Corp) S.Turn++;
        BeginTurn(side == Side.Runner ? Side.Corp : Side.Runner);
        ChangedSafe();
        return "";
    }

    public string GainCredit(Side side)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        var p = S.Player(side);
        p.Clicks--;
        p.Credits++;
        Log($"{p.Name}: +1 кредит (клик).");
        ChangedSafe();
        return "";
    }

    public string Draw(Side side)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        var p = S.Player(side);
        p.Clicks--;
        DrawRaw(p);
        Log($"{p.Name}: добор карты (клик).");
        ChangedSafe();
        return "";
    }

    private string CheckAction(Side side)
    {
        if (S.Winner != null) return "Игра завершена.";
        if (S.Current != side) return "Сейчас не ваш ход.";
        if (S.Run != null) return "Сначала завершите взлом.";
        if (CurrentPlayer.Clicks <= 0) return "Нет кликов.";
        return "";
    }

    public string Install(Side side, string uid, string? serverName = null)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        var p = S.Player(side);
        var card = p.Hand.FirstOrDefault(c => c.Uid == uid);
        if (card == null) return "Карты нет в руке.";
        var type = card.Data.Type;
        var runnerCard = type is "Program" or "Hardware" or "Resource";
        var corpCard = type is "Agenda" or "Asset" or "Upgrade" or "ICE";
        if (side == Side.Runner && !runnerCard) return "Хакер не может установить эту карту.";
        if (side == Side.Corp && !corpCard) return "Корпорация не может установить эту карту.";

        var cost = Math.Max(0, card.Data.Cost - _installDiscount);
        if (side == Side.Runner && p.Identity?.Data.Code == "01033" && !_usedFreeInstall &&
            type is "Program" or "Hardware")
        {
            cost = Math.Max(0, cost - 1);
            _usedFreeInstall = true;
        }
        if (p.Credits < cost) return "Недостаточно кредитов.";
        if (side == Side.Runner && p.MemoryUsed + card.Data.MemoryUnits > p.MemoryLimit)
            return "Недостаточно памяти (MU).";

        Server? server = null;
        if (side == Side.Corp)
        {
            if (type == "ICE")
            {
                server = S.Corp.Servers.FirstOrDefault(s => s.Name == serverName);
                if (server == null) return "Выберите сервер для льда.";
            }
            else
            {
                if (serverName == null || serverName == "New")
                {
                    var index = S.Corp.Servers.Count(s => s.IsRemote) + 1;
                    server = new Server("Remote " + index);
                    S.Corp.Servers.Add(server);
                }
                else
                {
                    server = S.Corp.Servers.FirstOrDefault(s => s.Name == serverName && s.IsRemote);
                    if (server == null) return "Агенды и активы ставятся только в удалённый сервер.";
                }
            }
        }

        p.Clicks--;
        p.Credits -= cost;
        _installDiscount = 0;
        p.Hand.Remove(card);
        card.Installed = true;
        if (side == Side.Runner) p.Installed.Add(card);
        else if (type == "ICE") server!.Ice.Add(card);
        else server!.Root.Add(card);

        if (side == Side.Runner)
            Log($"{p.Name}: установил «{card.Data.DisplayName}» за {cost} кредитов.");
        else
            Log($"Корпорация установила карту в {server!.Name}.");
        if (side == Side.Corp && Corp.Identity?.Data.Code == "01054" && !_usedCorpInstallBonus)
        {
            _usedCorpInstallBonus = true;
            Corp.Credits++;
            Log("Хаас-Биороид: +1 кредит за первую установку в ходу.");
        }
        CardEffects.OnInstall(this, card, side);
        CheckWin();
        ChangedSafe();
        return "";
    }

    public string Advance(Side side, string uid)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        if (side != Side.Corp) return "Только корпорация продвигает карты.";
        var card = Corp.Servers.Where(s => s.IsRemote).SelectMany(s => s.Root)
            .FirstOrDefault(c => c.Uid == uid);
        if (card == null) return "Карты нет в удалённом сервере.";
        if (!CanAdvance(card)) return "Эта карта не может быть продвинута.";
        if (Corp.Credits < 1) return "Недостаточно кредитов.";
        Corp.Clicks--;
        Corp.Credits--;
        card.Advancements++;
        var advanceServer = Corp.Servers.FirstOrDefault(s => s.Root.Contains(card));
        Log($"Корпорация продвинула карту в {advanceServer?.Name ?? "сервере"} (+1 маркер).");
        if (card.Data.IsAgenda && card.Advancements >= EffectiveAdvancementCost(card))
            ScoreAgenda(card);
        ChangedSafe();
        return "";
    }

    public bool CanAdvance(CardInstance card) =>
        card.Data.IsAgenda || card.Data.Code is "01056" or "01069" or "01057" or "01103" or "01108";

    public int EffectiveAdvancementCost(CardInstance card)
    {
        var cost = card.Data.AdvancementCost;
        if (card.Data.IsAgenda) cost -= Corp.AstroTokens;
        var server = Corp.Servers.FirstOrDefault(s => s.Root.Contains(card));
        if (server != null && server.Root.Any(c => c.Data.Code == "01092" && c.Rezzed)) cost--;
        return Math.Max(1, cost);
    }

    private void ScoreAgenda(CardInstance card)
    {
        var server = Corp.Servers.FirstOrDefault(s => s.Root.Contains(card));
        server?.Root.Remove(card);
        Corp.Scored.Add(card);
        Corp.Score += card.Data.AgendaPoints;
        Log($"Корпорация засчитала «{card.Data.DisplayName}»: +{card.Data.AgendaPoints} очка.");
        CardEffects.OnScore(this, card);
        CheckWin();
    }

    public string Play(Side side, string uid)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        var p = S.Player(side);
        var card = p.Hand.FirstOrDefault(c => c.Uid == uid);
        if (card == null) return "Карты нет в руке.";
        if (card.Data.Type is not ("Event" or "Operation")) return "Эта карта не играется как событие.";
        if (p.Credits < card.Data.Cost) return "Недостаточно кредитов.";
        p.Clicks--;
        p.Credits -= card.Data.Cost;
        p.Hand.Remove(card);
        p.Discard.Add(card);
        Log($"{p.Name}: сыграл «{card.Data.DisplayName}».");
        CardEffects.OnPlay(this, card, side);
        CheckWin();
        ChangedSafe();
        return "";
    }

    public string Rez(Side side, string uid)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        if (side != Side.Corp) return "Только корпорация активирует карты.";
        var card = Corp.Servers.SelectMany(s => s.Ice.Concat(s.Root)).FirstOrDefault(c => c.Uid == uid);
        if (card == null) return "Карты нет на столе.";
        if (card.Rezzed) return "Карта уже активирована.";
        if (Corp.Credits < card.Data.Cost) return "Недостаточно кредитов на активацию.";
        Corp.Clicks--;
        Corp.Credits -= card.Data.Cost;
        card.Rezzed = true;
        Log($"Корпорация активировала «{card.Data.DisplayName}» за {card.Data.Cost} кредитов.");
        CardEffects.OnRez(this, card);
        ChangedSafe();
        return "";
    }

    public string TrashInstalled(Side side, string uid)
    {
        if (S.Winner != null) return "Игра завершена.";
        if (side != Side.Runner) return "Только хакер утилизирует чужие карты.";
        var card = Corp.Servers.SelectMany(s => s.Ice.Concat(s.Root)).FirstOrDefault(c => c.Uid == uid);
        if (card == null) return "Карты нет на столе.";
        var server = Corp.Servers.First(s => s.Ice.Contains(card) || s.Root.Contains(card));
        server.Ice.Remove(card);
        server.Root.Remove(card);
        Corp.Discard.Add(card);
        Log($"Хакер утилизировал «{card.Data.DisplayName}».");
        ChangedSafe();
        return "";
    }

    // ---------------- Runs ----------------

    public string StartRun(Side side, string serverName)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        if (side != Side.Runner) return "Взломы делает только хакер.";
        var server = GetServer(serverName);
        Runner.Clicks--;
        S.RunnerMadeRunLastTurn = true;
        S.Run = new RunState(server, server.Ice.Count - 1);
        Log($"Хакер начал взлом сервера {server.Name}.");
        if (S.Run.IceCard == null) Access(server);
        ChangedSafe();
        return "";
    }

    /// <summary>Used by run events that already paid for their click.</summary>
    public string StartRunFromEvent(string serverName, int extraAccess = 0)
    {
        var server = GetServer(serverName);
        S.RunnerMadeRunLastTurn = true;
        S.Run = new RunState(server, server.Ice.Count - 1) { ExtraAccess = extraAccess };
        Log($"Событие: взлом сервера {server.Name}.");
        if (S.Run.IceCard == null) Access(server);
        ChangedSafe();
        return "";
    }

    /// <summary>Click abilities of installed runner cards (Magnum Opus, Armitage, Melange).</summary>
    public string UseClickAbility(Side side, string uid)
    {
        var error = CheckAction(side);
        if (error != "") return error;
        var p = S.Player(side);
        var card = p.Installed.FirstOrDefault(c => c.Uid == uid);
        if (card == null && side == Side.Corp)
            card = Corp.Servers.SelectMany(s => s.Root).FirstOrDefault(c => c.Uid == uid);
        if (card == null) return "Карты нет на столе.";
        switch (card.Data.Code)
        {
            case "01044":
                p.Clicks--;
                GainCredits(Side.Runner, 2);
                break;
            case "01053":
                if (card.HostedCounters <= 0) return "На карте нет кредитов.";
                p.Clicks--;
                card.HostedCounters -= 2;
                GainCredits(Side.Runner, Math.Min(2, card.HostedCounters + 2));
                break;
            case "01108":
                if (card.HostedCounters <= 0) return "Карта уже использована.";
                p.Clicks--;
                card.HostedCounters--;
                Log($"Melange Mining Corp.: осталось кликов {card.HostedCounters}.");
                if (card.HostedCounters == 0) GainCredits(Side.Corp, 7);
                break;
            default:
                return "У этой карты нет способности за клик.";
        }
        ChangedSafe();
        return "";
    }

    public string JackOut(Side side)
    {
        if (S.Run == null || S.Current != side) return "Нельзя уйти из этого взлома.";
        if (S.Run.Stage != RunStage.Approach) return "После встречи с льдом уйти нельзя.";
        S.Run.JackedOut = true;
        Log("Хакер прервал взлом.");
        S.Run = null;
        ChangedSafe();
        return "";
    }

    /// <summary>Approach the next piece of ice; corp decides whether to rez it.</summary>
    public string Approach(Side side, bool rez)
    {
        var run = S.Run;
        if (run == null || S.Current != side) return "Нет активного взлома.";
        if (run.Stage != RunStage.Approach) return "Не сейчас.";
        if (run.IceIndex < 0) { Access(run.Server); ChangedSafe(); return ""; }
        var ice = run.IceCard!;
        if (ice.Rezzed || (rez && Corp.Credits >= ice.Data.Cost))
        {
            if (!ice.Rezzed)
            {
                Corp.Credits -= ice.Data.Cost;
                ice.Rezzed = true;
                Log($"Корпорация активировала «{ice.Data.DisplayName}».");
            }
            run.Stage = RunStage.Encounter;
            run.Broken = 0;
            run.Boost = 0;
            Log($"Встреча с льдом «{ice.Data.DisplayName}» (сила {ice.Data.Strength + ice.Advancements}).");
        }
        else
        {
            if (!ice.Rezzed) Log($"Лёд «{ice.Data.DisplayName}» не активирован — взлом продолжается.");
            run.IceIndex--;
            if (run.IceIndex < 0) Access(run.Server);
        }
        ChangedSafe();
        return "";
    }

    public string IceType(CardInstance ice)
    {
        var sub = ice.Data.Subtype.ToLowerInvariant();
        if (sub.Contains("barrier")) return "barrier";
        if (sub.Contains("sentry")) return "sentry";
        if (sub.Contains("code gate")) return "code gate";
        if (sub.Contains("tracer")) return "tracer";
        return "ice";
    }

    public int SubroutineCount(CardInstance ice) =>
        Math.Max(1, Regex.Matches(ice.Data.TextEn + "\n" + ice.Data.TextRu, @"\[Subroutine\]").Count);

    public List<BreakerAbility> BreakerAbilities()
    {
        var result = new List<BreakerAbility>();
        foreach (var card in Runner.Installed.Where(c => c.Data.Type == "Program"))
        {
            var lines = (card.Data.TextEn + "\n" + card.Data.TextRu).Split('\n');
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                var boost = Regex.Match(line, @"(\d+)\[Credits\]:\s*\+(\d+)\s*strength", RegexOptions.IgnoreCase);
                if (boost.Success)
                {
                    result.Add(new BreakerAbility
                    {
                        Card = card, IsBoost = true, Cost = int.Parse(boost.Groups[1].Value),
                        Amount = int.Parse(boost.Groups[2].Value),
                        Label = $"+{boost.Groups[2].Value} силы ({boost.Groups[1].Value}¤)"
                    });
                    continue;
                }
                var breaker = Regex.Match(line,
                    @"(\d+)\[Credits\]:\s*Break\s+(?:up to \d+\s+)?(barrier|sentry|code gate|tracer|ice)\s*(?:subroutine)?",
                    RegexOptions.IgnoreCase);
                if (breaker.Success)
                {
                    result.Add(new BreakerAbility
                    {
                        Card = card, IsBoost = false, Cost = int.Parse(breaker.Groups[1].Value),
                        IceType = breaker.Groups[2].Value.ToLowerInvariant(),
                        Label = $"Сломать {breaker.Groups[2].Value} ({breaker.Groups[1].Value}¤)"
                    });
                }
            }
        }
        return result;
    }

    public string UseBreaker(Side side, BreakerAbility ability)
    {
        var run = S.Run;
        if (run == null || side != Side.Runner || run.Stage != RunStage.Encounter)
            return "Сейчас нельзя использовать взломщик.";
        var ice = run.IceCard;
        if (ice == null) return "Нет льда.";
        if (Runner.Credits < ability.Cost) return "Недостаточно кредитов.";
        if (!ability.IsBoost && ability.IceType != "ice" && ability.IceType != IceType(ice))
            return "Этот взломщик не подходит к данному льду.";
        if (!ability.IsBoost && run.Broken >= SubroutineCount(ice)) return "Все подпрограммы уже сломаны.";

        Runner.Credits -= ability.Cost;
        if (ability.IsBoost) run.Boost += ability.Amount;
        else run.Broken++;
        Log($"Хакер: «{ability.Card.Data.DisplayName}» → {ability.Label}.");
        ChangedSafe();
        return "";
    }

    public string ContinueRun(Side side)
    {
        var run = S.Run;
        if (run == null || side != Side.Runner || run.Stage != RunStage.Encounter)
            return "Сейчас не встреча с льдом.";
        var ice = run.IceCard!;
        var total = SubroutineCount(ice);
        var ended = false;
        for (var i = run.Broken; i < total && !ended; i++)
            ended = ResolveSubroutine(ice, i + 1);
        if (ended)
        {
            Log("Взлом остановлен подпрограммой льда.");
            S.Run = null;
            ChangedSafe();
            return "";
        }
        run.IceIndex--;
        run.Boost = 0;
        run.Broken = 0;
        if (run.IceIndex < 0) Access(run.Server);
        else run.Stage = RunStage.Approach;
        ChangedSafe();
        return "";
    }

    private bool ResolveSubroutine(CardInstance ice, int index)
    {
        var text = ice.Data.TextEn + "\n" + ice.Data.TextRu;
        var parts = Regex.Split(text, @"\[Subroutine\]");
        var body = parts.Length > index ? parts[index] : text;
        var lower = body.ToLowerInvariant();
        if (ice.Data.Code == "01090")
        {
            if (Runner.Credits >= 3)
            {
                Runner.Credits -= 3;
                Log("Tollbooth: хакер заплатил 3 кредита.");
                return false;
            }
            Log("Tollbooth: не хватает 3 кредитов — взлом остановлен.");
            return true;
        }
        if (ice.Data.Code == "01064")
        {
            var victim = Runner.Installed.FirstOrDefault(c => c.Data.Type == "Program");
            if (victim != null)
            {
                Runner.Installed.Remove(victim);
                Runner.Discard.Add(victim);
                Log("Rototurret: утилизирована программа «" + victim.Data.DisplayName + "».");
            }
            return true;
        }
        if (ice.Data.Code == "01075")
        {
            ApplyDamage(Side.Runner, 3, "net", "Chum");
            return false;
        }
        if (lower.Contains("end the run") || lower.Contains("заверши взлом") || lower.Contains("прерви взлом"))
        {
            Log("Подпрограмма: конец взлома.");
            return true;
        }
        var damage = Regex.Match(body, @"(\d+)\s*(net|meat|brain)\s*damage", RegexOptions.IgnoreCase);
        if (damage.Success)
        {
            var amount = int.Parse(damage.Groups[1].Value);
            ApplyDamage(Side.Runner, amount, damage.Groups[2].Value, "Подпрограмма «" + ice.Data.DisplayName + "»");
            return false;
        }
        if (lower.Contains("do 3 net damage") || lower.Contains("нанеси 3 net damage"))
        {
            ApplyDamage(Side.Runner, 3, "net", "Подпрограмма «" + ice.Data.DisplayName + "»");
            return false;
        }
        var trace = Regex.Match(body, @"trace\s*(\d+)", RegexOptions.IgnoreCase);
        if (trace.Success)
        {
            if (DoTrace(int.Parse(trace.Groups[1].Value))) GiveTag(Side.Runner, 1, "след");
            return false;
        }
        if (lower.Contains("give the runner 1 tag") || lower.Contains("дай хакеру 1 тэг"))
        {
            GiveTag(Side.Runner, 1, "подпрограмма");
            return false;
        }
        if (lower.Contains("trash") && lower.Contains("program"))
        {
            var victim = Runner.Installed.FirstOrDefault(c => c.Data.Type == "Program");
            if (victim != null)
            {
                Runner.Installed.Remove(victim);
                Runner.Discard.Add(victim);
                Log("Подпрограмма: утилизирована программа «" + victim.Data.DisplayName + "».");
            }
            return false;
        }
        Log("Подпрограмма «" + ice.Data.DisplayName + "»: эффект не реализован, взлом продолжается.");
        return false;
    }

    private void Access(Server server)
    {
        var run = S.Run;
        if (run == null) return;
        var accessed = new List<CardInstance>();
        switch (server.Name)
        {
            case "HQ":
                if (Corp.Hand.Count > 0) accessed.Add(Corp.Hand[_rng.Next(Corp.Hand.Count)]);
                break;
            case "R&D":
                var count = 1 + run.ExtraAccess;
                accessed.AddRange(Corp.Deck.Take(count));
                break;
            case "Archives":
                accessed.AddRange(Corp.Discard);
                break;
            default:
                accessed.AddRange(server.Root);
                break;
        }

        run.Stage = RunStage.Access;
        run.Successful = true;
        Log($"Хакер получает доступ к {server.Name}: {accessed.Count} карт.");
        foreach (var card in accessed.ToList())
        {
            if (card.Data.IsAgenda)
            {
                if (!TrySteal(card, server)) continue;
            }
            else
            {
                var handled = CardEffects.OnAccess(this, card, server, run);
                if (!handled && card.Data.TrashCost >= 0 && Runner.Credits >= card.Data.TrashCost)
                {
                    Runner.Credits -= card.Data.TrashCost;
                    RemoveCard(card);
                    Corp.Discard.Add(card);
                    Log($"Хакер утилизировал «{card.Data.DisplayName}» за {card.Data.TrashCost} кредитов.");
                }
            }
            CheckWin();
        }
        S.RunnerMadeSuccessfulRunLastTurn = true;
        S.SuccessfulRuns++;
        S.Run = null;
        ChangedSafe();
    }

    private bool TrySteal(CardInstance card, Server server)
    {
        var redHerring = server.Root.Any(c => c.Data.Code == "01091" && c.Rezzed);
        var cost = redHerring ? 5 : 0;
        if (Runner.Credits < cost)
        {
            Log("Red Herrings: не хватает 5 кредитов, чтобы украть агенду.");
            return false;
        }
        Runner.Credits -= cost;
        RemoveCard(card);
        Runner.Scored.Add(card);
        Runner.Score += card.Data.AgendaPoints;
        Log($"Хакер украл «{card.Data.DisplayName}»: +{card.Data.AgendaPoints} очка.");
        CardEffects.OnSteal(this, card);
        return true;
    }

    private void RemoveCard(CardInstance card)
    {
        Runner.Hand.Remove(card);
        Runner.Installed.Remove(card);
        Runner.Deck.Remove(card);
        Runner.Discard.Remove(card);
        Corp.Hand.Remove(card);
        Corp.Deck.Remove(card);
        Corp.Discard.Remove(card);
        Corp.Scored.Remove(card);
        foreach (var server in Corp.Servers)
        {
            server.Ice.Remove(card);
            server.Root.Remove(card);
        }
    }

    // ---------------- Damage, tags, traces ----------------

    public string ApplyDamage(Side target, int amount, string type, string reason)
    {
        var player = S.Player(target);
        if (target == Side.Runner && type == "net" && !_netShieldUsed &&
            Runner.Installed.Any(c => c.Data.Code == "01045"))
        {
            _netShieldUsed = true;
            amount = Math.Max(0, amount - 1);
            Log("Сетевой щит: предотвращено 1 net damage.");
        }
        var actual = Math.Min(amount, player.Hand.Count);
        for (var i = 0; i < actual; i++)
        {
            var card = player.Hand[^1];
            player.Hand.RemoveAt(player.Hand.Count - 1);
            player.Discard.Add(card);
        }
        Log($"{reason}: {amount} {type} damage (сброшено {actual} карт).");
        if (amount > actual && target == Side.Runner)
        {
            S.Winner = Side.Corp;
            S.WinReason = "Хакер погиб от урона (flatline).";
            Log(S.WinReason);
        }
        ChangedSafe();
        return "";
    }

    public string GiveTag(Side target, int amount, string reason)
    {
        var player = S.Player(target);
        player.Tags += amount;
        Log($"{player.Name}: +{amount} тэг ({reason}). Всего тэгов: {player.Tags}.");
        ChangedSafe();
        return "";
    }

    public bool DoTrace(int strength)
    {
        var boost = Math.Min(Corp.Credits, Math.Max(0, strength + 2 - Runner.Link));
        var evasion = Math.Min(Runner.Credits, Math.Max(0, strength + boost - Runner.Link));
        Corp.Credits -= boost;
        Runner.Credits -= evasion;
        var success = strength + boost > Runner.Link + evasion;
        Log($"След {strength}: корпорация +{boost}, хакер +{evasion} → " + (success ? "успешно" : "успешно увернуться"));
        ChangedSafe();
        return success;
    }

    public void GainCredits(Side side, int amount)
    {
        S.Player(side).Credits += amount;
        Log($"{S.Player(side).Name}: +{amount} кредитов.");
        ChangedSafe();
    }

    public void DrawMany(Side side, int amount)
    {
        for (var i = 0; i < amount; i++) DrawRaw(S.Player(side));
        Log($"{S.Player(side).Name}: добор {amount} карт.");
        ChangedSafe();
    }

    public void AddClicks(Side side, int amount)
    {
        S.Player(side).Clicks += amount;
        Log($"{S.Player(side).Name}: +{amount} кликов.");
        ChangedSafe();
    }

    public void SetInstallDiscount(int amount)
    {
        _installDiscount = Math.Max(_installDiscount, amount);
        Log($"Скидка на следующую установку: {amount} кредитов.");
    }

    public void AddExtraAccess(int amount)
    {
        if (S.Run != null) S.Run.ExtraAccess += amount;
        ChangedSafe();
    }

    public void AddAstroToken()
    {
        Corp.AstroTokens++;
        Log("AstroScript: +1 маркер (следующие агенды дешевле на 1 маркер продвижения).");
    }

    public CardInstance? FindInHand(Side side, string code) =>
        S.Player(side).Hand.FirstOrDefault(c => c.Data.Code == code);

    public void MoveToHandFromDiscard(Side side, string code)
    {
        var p = S.Player(side);
        var card = p.Discard.FirstOrDefault(c => c.Data.Code == code) ??
                   (side == Side.Runner ? Corp : Runner).Discard.FirstOrDefault(c => c.Data.Code == code);
        if (card != null)
        {
            if (side == Side.Runner) Corp.Discard.Remove(card);
            else Runner.Discard.Remove(card);
            p.Discard.Remove(card);
            p.Hand.Add(card);
            Log($"{p.Name}: вернул «{card.Data.DisplayName}» в руку.");
        }
        ChangedSafe();
    }

    public void CheckWin()
    {
        if (S.Winner != null) return;
        if (Corp.Score >= 6)
        {
            S.Winner = Side.Corp;
            S.WinReason = "Корпорация набрала 6 очков агенд.";
            Log(S.WinReason);
        }
        else if (Runner.Score >= 7)
        {
            S.Winner = Side.Runner;
            S.WinReason = "Хакер набрал 7 очков агенд.";
            Log(S.WinReason);
        }
    }
}
