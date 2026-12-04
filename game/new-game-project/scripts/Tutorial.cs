using System;
using System.Collections.Generic;
using System.Linq;

namespace Netrunner;

public sealed class TutorialStep
{
    public string Title { get; init; } = "";
    public string Task { get; init; } = "";
    public string Hint { get; init; } = "";
    public Side HumanSide { get; init; } = Side.Runner;
    public Action<GameEngine> Setup { get; init; } = _ => { };
    public Func<GameEngine, bool> Done { get; init; } = _ => false;
}

/// <summary>Six guided lessons. Each lesson sets up a tiny board state.</summary>
public sealed class Tutorial
{
    private readonly GameEngine _game;
    private readonly List<TutorialStep> _steps;
    private int _index;

    public Tutorial(GameEngine game)
    {
        _game = game;
        _steps = new List<TutorialStep>
        {
            new()
            {
                Title = "Урок 1. Кредиты и клики",
                Task = "Нажми «+1 кредит» один раз. У тебя 4 клика на ход.",
                Hint = "Клик — main действие. Кредиты нужны для установки карт, льда и взлома.",
                HumanSide = Side.Runner,
                Setup = g =>
                {
                    Reset(g);
                    g.Runner.Credits = 3;
                    g.Runner.Hand.Add(new CardInstance(CardDb.Instance.Get("01050")));
                    g.Corp.Servers[0].Ice.Add(new CardInstance(CardDb.Instance.Get("01113")));
                },
                Done = g => g.Runner.Credits >= 4
            },
            new()
            {
                Title = "Урок 2. Установка взломщика",
                Task = "Установи «Разъедатель» (Corroder) из руки.",
                Hint = "Выбери карту в руке, затем нажми «Установить». Программы занимают MU.",
                HumanSide = Side.Runner,
                Setup = g =>
                {
                    Reset(g);
                    g.Runner.Credits = 10;
                    g.Runner.Hand.Add(new CardInstance(CardDb.Instance.Get("01007")));
                    g.Corp.Servers[0].Ice.Add(new CardInstance(CardDb.Instance.Get("01113")));
                },
                Done = g => g.Runner.Installed.Any(c => c.Data.Code == "01007")
            },
            new()
            {
                Title = "Урок 3. Взлом и лёд",
                Task = "Сделай взлом HQ, сломай лёд и получи доступ к картам.",
                Hint = "Нажми «Взлом» → HQ. Корпорация активирует лёд. Используй способность взломщика «Сломать barrier», затем «Продолжить».",
                HumanSide = Side.Runner,
                Setup = g =>
                {
                    Reset(g);
                    g.Runner.Credits = 10;
                    g.Runner.Installed.Add(new CardInstance(CardDb.Instance.Get("01007")));
                    var ice = new CardInstance(CardDb.Instance.Get("01113"));
                    ice.Rezzed = true;
                    g.Corp.Servers[0].Ice.Add(ice);
                    g.Corp.Hand.Add(new CardInstance(CardDb.Instance.Get("01110")));
                },
                Done = g => g.S.SuccessfulRuns >= 1
            },
            new()
            {
                Title = "Урок 4. Агенда корпорации",
                Task = "Установи «Враждебное поглощение» в новый удалённый сервер.",
                Hint = "Теперь ты корпорация. Выбери агенду в руке и нажми «Установить» → «Новый удалённый сервер».",
                HumanSide = Side.Corp,
                Setup = g =>
                {
                    Reset(g);
                    g.Corp.Credits = 10;
                    g.Corp.Hand.Add(new CardInstance(CardDb.Instance.Get("01094")));
                    g.Runner.Installed.Add(new CardInstance(CardDb.Instance.Get("01011")));
                },
                Done = g => g.Corp.Servers.Any(s => s.IsRemote && s.Root.Any(c => c.Data.IsAgenda))
            },
            new()
            {
                Title = "Урок 5. Продвижение агенды",
                Task = "Продвинь агенду нужное число раз и засчитай её.",
                Hint = "Каждое продвижение стоит 1 кредит и 1 клик. Когда маркеров станет столько, сколько указано на агенде, она засчитывается автоматически.",
                HumanSide = Side.Corp,
                Setup = g =>
                {
                    Reset(g);
                    g.Corp.Credits = 10;
                    var agenda = new CardInstance(CardDb.Instance.Get("01094"));
                    var server = new Server("Remote 1");
                    server.Root.Add(agenda);
                    g.Corp.Servers.Add(server);
                    g.Runner.Installed.Add(new CardInstance(CardDb.Instance.Get("01011")));
                },
                Done = g => g.Corp.Score >= 1
            },
            new()
            {
                Title = "Урок 6. Кража агенды",
                Task = "Взломай удалённый сервер и укради агенду.",
                Hint = "У хакера есть «Гордиев клинок» для code gate. Нажми «Взлом» → Remote 1, сломай все подпрограммы льда и забери агенду.",
                HumanSide = Side.Runner,
                Setup = g =>
                {
                    Reset(g);
                    g.Runner.Credits = 10;
                    g.Runner.Installed.Add(new CardInstance(CardDb.Instance.Get("01043")));
                    var ice = new CardInstance(CardDb.Instance.Get("01063")); // Viktor 1.0, sentry
                    ice.Rezzed = true;
                    var remote = new Server("Remote 1");
                    remote.Ice.Add(ice);
                    remote.Root.Add(new CardInstance(CardDb.Instance.Get("01094")));
                    g.Corp.Servers.Add(remote);
                },
                Done = g => g.Runner.Score >= 1
            }
        };
    }

    public int Index => _index;
    public int Count => _steps.Count;
    public TutorialStep Current => _steps[Math.Min(_index, _steps.Count - 1)];
    public bool Completed => _index >= _steps.Count;

    public void Start(GameEngine game)
    {
        _index = 0;
        game.Start(GameMode.Tutorial, new CoreDecks().RunnerDeck(CardDb.Instance),
            new CoreDecks().CorpDeck(CardDb.Instance));
        Current.Setup(game);
        game.SetCurrentTurn(Current.HumanSide);
    }

    public bool OnAction()
    {
        if (Completed || !Current.Done(_game)) return false;
        _index++;
        if (Completed)
        {
            _game.Log("Обучение завершено! Открыты новые карты для сюжетного режима.");
            return true;
        }
        Current.Setup(_game);
        _game.SetCurrentTurn(Current.HumanSide);
        _game.Log("=== " + Current.Title + " ===");
        return true;
    }

    private static void Reset(GameEngine g)
    {
        g.S.Run = null;
        g.S.Winner = null;
        g.S.SuccessfulRuns = 0;
        g.Runner.Hand.Clear();
        g.Runner.Installed.Clear();
        g.Runner.Discard.Clear();
        g.Runner.Scored.Clear();
        g.Runner.Score = 0;
        g.Corp.Hand.Clear();
        g.Corp.Installed.Clear();
        g.Corp.Discard.Clear();
        g.Corp.Scored.Clear();
        g.Corp.Score = 0;
        g.Corp.Servers.Clear();
        g.Corp.Servers.Add(new Server("HQ"));
        g.Corp.Servers.Add(new Server("R&D"));
        g.Corp.Servers.Add(new Server("Archives"));
        for (var i = 0; i < 3; i++) g.Runner.Deck.Add(new CardInstance(CardDb.Instance.Get("01034")));
        for (var i = 0; i < 3; i++) g.Corp.Deck.Add(new CardInstance(CardDb.Instance.Get("01110")));
    }
}
