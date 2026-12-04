using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace Netrunner;

public partial class Main : Control
{
    private enum ModalKind { None, Rules, Log, GameOver, TutorialDone }

    private readonly GameEngine _game = new();
    private Tutorial? _tutorial;
    private Side _humanSide = Side.Runner;
    private GameMode? _mode;
    private string? _selectedUid;
    private bool _choosingServerForInstall;
    private bool _aiBusy;
    private Control _root = null!;
    private Control _overlay = null!;
    private Control _modalHost = null!;
    private Control _toastHost = null!;
    private NeonBackground _background = null!;
    private bool _gameOverShown;
    private bool _tutorialCompleteShown;
    private float _clock;
    private int _session;
    private ModalKind _modalKind;
    private Tween? _toastTween;

    // ---------------------------------------------------------------- lifecycle

    public override void _Ready()
    {
        if (Godot.FileAccess.FileExists("res://selftest.flag"))
        {
            SelfTest.Run();
            GetTree().Quit();
            return;
        }

        ProgressStore.Load();
        Theme = UiTheme.CreateTheme();

        _background = new NeonBackground();
        _background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_background);

        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        _overlay = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_overlay);

        _modalHost = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _modalHost.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _overlay.AddChild(_modalHost);

        _toastHost = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _toastHost.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _overlay.AddChild(_toastHost);

        ShowMenu();
    }

    public override void _Process(double delta)
    {
        _clock += (float)delta;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;

        if (key.Keycode == Key.Escape)
        {
            HandleEscape();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (key.Keycode is Key.H or Key.F1)
        {
            if (_mode != null) ShowRulesModal();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_mode == null || _modalKind != ModalKind.None || _aiBusy) return;

        if (key.Keycode == Key.Key1 && MyTurn)
        {
            Action(() => _game.GainCredit(_humanSide));
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.Key2 && MyTurn)
        {
            Action(() => _game.Draw(_humanSide));
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.E && MyTurn)
        {
            EndTurn();
            GetViewport().SetInputAsHandled();
        }
    }

    private void HandleEscape()
    {
        if (_modalKind is ModalKind.Rules or ModalKind.Log or ModalKind.TutorialDone)
        {
            CloseModal();
            return;
        }
        if (_modalKind == ModalKind.GameOver) return;
        if (_choosingServerForInstall)
        {
            _choosingServerForInstall = false;
            Refresh();
            return;
        }
        if (_selectedUid != null)
        {
            _selectedUid = null;
            Refresh();
        }
    }

    private void ClearUi()
    {
        foreach (var child in _root.GetChildren())
        {
            _root.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void ClearModal()
    {
        _modalKind = ModalKind.None;
        foreach (var child in _modalHost.GetChildren())
        {
            _modalHost.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void ClearToasts()
    {
        _toastTween?.Kill();
        _toastTween = null;
        foreach (var child in _toastHost.GetChildren())
        {
            _toastHost.RemoveChild(child);
            child.QueueFree();
        }
    }

    // ---------------------------------------------------------------- navigation

    private void ShowMenu()
    {
        _session++;
        _mode = null;
        _tutorial = null;
        _selectedUid = null;
        _choosingServerForInstall = false;
        _aiBusy = false;
        _gameOverShown = false;
        _tutorialCompleteShown = false;
        CloseModal();
        ClearToasts();
        ClearUi();
        if (_background != null) _background.Subtle = false;
        BuildMenu();
    }

    private void ShowStory()
    {
        _session++;
        _mode = null;
        _tutorial = null;
        _selectedUid = null;
        _choosingServerForInstall = false;
        _aiBusy = false;
        CloseModal();
        ClearUi();
        if (_background != null) _background.Subtle = false;
        BuildStoryScreen();
    }

    private void StartTutorial()
    {
        _session++;
        _mode = GameMode.Tutorial;
        _tutorial = new Tutorial(_game);
        _tutorial.Start(_game);
        _humanSide = _tutorial.Current.HumanSide;
        _selectedUid = null;
        _choosingServerForInstall = false;
        _aiBusy = false;
        _gameOverShown = false;
        _tutorialCompleteShown = false;
        CloseModal();
        ClearToasts();
        ClearUi();
        if (_background != null) _background.Subtle = true;
        Refresh();
    }

    private void StartFree(Side side)
    {
        _session++;
        _mode = GameMode.Free;
        _tutorial = null;
        _humanSide = side;
        _selectedUid = null;
        _choosingServerForInstall = false;
        _aiBusy = false;
        _gameOverShown = false;
        _tutorialCompleteShown = false;
        CloseModal();
        ClearToasts();

        var (runner, corp) = DeckFactory.Build(CardDb.Instance);
        _game.Start(GameMode.Free, runner, corp);
        if (_background != null) _background.Subtle = true;
        Refresh();
        if (_game.S.Current != _humanSide) RunAi();
    }

    private void Restart()
    {
        if (_mode == GameMode.Tutorial || _tutorial != null) StartTutorial();
        else StartFree(_humanSide);
    }

    private void Refresh()
    {
        if (_mode == null) return;
        _selectedUid = FindCard(_selectedUid)?.Uid;
        ClearUi();
        BuildGame();
        MaybeShowEndModals();
    }

    // ---------------------------------------------------------------- actions

    private bool MyTurn => _mode != null && !_aiBusy && _game.S.Winner == null &&
                           _game.S.Current == _humanSide && _game.S.Run == null;

    private List<CardInstance> HumanHand => _humanSide == Side.Runner ? _game.Runner.Hand : _game.Corp.Hand;

    private CardInstance? SelectedCard() => FindCard(_selectedUid);

    private CardInstance? FindCard(string? uid)
    {
        if (string.IsNullOrEmpty(uid)) return null;
        var cards = new List<CardInstance>();
        cards.AddRange(_game.Runner.Installed);
        cards.AddRange(_game.Runner.Scored);
        cards.AddRange(_game.Runner.Discard);
        cards.AddRange(_game.Corp.Scored);
        cards.AddRange(_game.Corp.Discard);
        foreach (var server in _game.Corp.Servers)
        {
            cards.AddRange(server.Ice);
            cards.AddRange(server.Root);
        }
        if (_humanSide == Side.Runner) cards.AddRange(_game.Runner.Hand);
        else cards.AddRange(_game.Corp.Hand);
        if (_game.Runner.Identity != null) cards.Add(_game.Runner.Identity);
        if (_game.Corp.Identity != null) cards.Add(_game.Corp.Identity);
        return cards.FirstOrDefault(c => c.Uid == uid);
    }

    private bool IsVisibleToHuman(CardInstance? card)
    {
        if (card == null) return false;
        if (card.Data.IsIdentity) return true;
        if (card.Data.Side == "Runner") return true;
        if (_humanSide == Side.Corp) return true;
        if (card.Rezzed) return true;
        if (_game.Corp.Scored.Contains(card)) return true;
        if (_game.Corp.Discard.Contains(card)) return true;
        return false;
    }

    private string CardLocation(CardInstance card)
    {
        if (card == _game.Runner.Identity) return "Личность хакера";
        if (card == _game.Corp.Identity) return "Личность корпорации";
        if (HumanHand.Contains(card)) return "В руке";
        if (_game.Runner.Installed.Contains(card)) return "В риге";
        foreach (var server in _game.Corp.Servers)
            if (server.Ice.Contains(card) || server.Root.Contains(card))
                return "Сервер " + ServerDisplayName(server);
        if (_game.Runner.Scored.Contains(card) || _game.Corp.Scored.Contains(card)) return "Засчитанная агенда";
        if (_game.Runner.Discard.Contains(card) || _game.Corp.Discard.Contains(card)) return "В сбросе";
        return "В колоде";
    }

    private void SelectCard(string uid)
    {
        _choosingServerForInstall = false;
        _selectedUid = _selectedUid == uid ? null : uid;
        Refresh();
    }

    private void Action(Func<string> action)
    {
        var before = CaptureSnapshot();
        var error = action();
        if (!string.IsNullOrWhiteSpace(error))
        {
            _game.Log("! " + error);
            ShowToast(error, UiTheme.Red);
            Refresh();
            return;
        }
        AfterAction();
        AnimateChange(before);
    }

    private sealed record Snapshot(
        int RunnerHand, int RunnerInstalled, int RunnerScore,
        int CorpHand, int CorpRoot, int CorpIce, int CorpScore,
        int Turn, string? RunServer, RunStage RunStage);

    private Snapshot CaptureSnapshot() => new(
        _game.Runner.Hand.Count, _game.Runner.Installed.Count, _game.Runner.Score,
        _game.Corp.Hand.Count,
        _game.Corp.Servers.Sum(s => s.Root.Count),
        _game.Corp.Servers.Sum(s => s.Ice.Count),
        _game.Corp.Score,
        _game.S.Turn,
        _game.S.Run?.Server.Name,
        _game.S.Run?.Stage ?? RunStage.None);

    private void AnimateChange(Snapshot before)
    {
        if (_background == null) return;
        var now = CaptureSnapshot();

        if (now.RunnerScore > before.RunnerScore)
            _background.Burst(new Vector2(Size.X * 0.5f, Size.Y), UiTheme.Green);
        if (now.CorpScore > before.CorpScore)
            _background.Burst(new Vector2(Size.X * 0.5f, 0), UiTheme.Purple);

        if (now.RunnerInstalled > before.RunnerInstalled)
            _background.Burst(new Vector2(Size.X * 0.5f, Size.Y * 0.72f), UiTheme.Green);
        if (now.CorpRoot + now.CorpIce > before.CorpRoot + before.CorpIce)
            _background.Burst(new Vector2(Size.X * 0.5f, Size.Y * 0.28f), UiTheme.Orange);

        if (now.RunServer != before.RunServer && now.RunServer != null)
            _background.Burst(new Vector2(Size.X * 0.5f, Size.Y * 0.45f), UiTheme.Magenta);

        if (now.Turn != before.Turn)
            _background.Burst(new Vector2(0, Size.Y * 0.5f), UiTheme.Cyan);

        if (now.RunnerHand < before.RunnerHand && now.RunnerScore == before.RunnerScore &&
            now.CorpRoot + now.CorpIce == before.CorpRoot + before.CorpIce)
            _background.Burst(new Vector2(Size.X * 0.5f, Size.Y * 0.85f), UiTheme.Gold);
    }

    private void AfterAction()
    {
        if (_tutorial != null)
        {
            if (_tutorial.OnAction())
            {
                if (_tutorial.Completed)
                {
                    ProgressStore.CompleteTutorial();
                }
                else
                {
                    _humanSide = _tutorial.Current.HumanSide;
                    _selectedUid = null;
                    _choosingServerForInstall = false;
                }
            }
        }

        Refresh();

        if (_tutorial == null && _game.S.Winner == null && _game.S.Current != _humanSide)
            RunAi();
    }

    private void EndTurn()
    {
        if (!MyTurn) return;
        Action(() => _game.EndTurn(_humanSide));
    }

    private void InstallSelected()
    {
        var card = SelectedCard();
        if (card == null) return;
        if (_humanSide == Side.Runner)
        {
            Action(() => _game.Install(Side.Runner, card.Uid));
            return;
        }
        _choosingServerForInstall = true;
        Refresh();
    }

    private void PlaySelected()
    {
        var card = SelectedCard();
        if (card == null) return;
        Action(() => _game.Play(_humanSide, card.Uid));
    }

    private void UseAbilitySelected()
    {
        var card = SelectedCard();
        if (card == null) return;
        Action(() => _game.UseClickAbility(_humanSide, card.Uid));
    }

    private void AdvanceSelected()
    {
        var card = SelectedCard();
        if (card == null) return;
        Action(() => _game.Advance(Side.Corp, card.Uid));
    }

    private void RezSelected()
    {
        var card = SelectedCard();
        if (card == null) return;
        Action(() => _game.Rez(Side.Corp, card.Uid));
    }

    private bool IsValidInstallTarget(Server server, CardInstance card) =>
        card.Data.IsIce || server.IsRemote;

    private void TryInstallToServer(string serverName)
    {
        if (!_choosingServerForInstall) return;
        var card = SelectedCard();
        if (card == null) return;
        var server = _game.Corp.Servers.FirstOrDefault(s => s.Name == serverName);
        if (server == null || !IsValidInstallTarget(server, card))
        {
            ShowToast(card.Data.IsIce ? "Выбери любой сервер." : "Агенды и активы ставятся только в удалённый сервер.", UiTheme.Red);
            return;
        }
        _choosingServerForInstall = false;
        Action(() => _game.Install(Side.Corp, card.Uid, serverName));
    }

    private void TryInstallNewRemote()
    {
        if (!_choosingServerForInstall) return;
        var card = SelectedCard();
        if (card == null) return;
        if (card.Data.IsIce)
        {
            ShowToast("Лёд устанавливается в существующий сервер.", UiTheme.Red);
            return;
        }
        _choosingServerForInstall = false;
        Action(() => _game.Install(Side.Corp, card.Uid, "New"));
    }

    private void CancelInstall()
    {
        _choosingServerForInstall = false;
        Refresh();
    }

    // ---------------------------------------------------------------- run actions

    private void StartRun(string serverName)
    {
        if (!MyTurn || _humanSide != Side.Runner) return;
        Action(() => _game.StartRun(Side.Runner, serverName));
    }

    private void ContinueApproach()
    {
        var run = _game.S.Run;
        if (run == null) return;
        AiController.MaybeRez(_game);
        if (_game.S.Run != null && _game.S.Run.Stage == RunStage.Approach)
            _game.Approach(Side.Runner, false);
        AfterAction();
    }

    private void JackOut()
    {
        Action(() => _game.JackOut(Side.Runner));
    }

    private void UseBreakerAbility(BreakerAbility ability)
    {
        Action(() => _game.UseBreaker(Side.Runner, ability));
    }

    private void ContinueRun()
    {
        Action(() => _game.ContinueRun(Side.Runner));
    }

    private void RezIce(bool rez)
    {
        Action(() => _game.Approach(Side.Runner, rez));
    }

    // ---------------------------------------------------------------- AI

    private async void RunAi()
    {
        if (_aiBusy || _tutorial != null || _mode == null) return;
        var session = _session;
        _aiBusy = true;
        Refresh();
        try
        {
            for (var guard = 0; guard < 60; guard++)
            {
                if (session != _session || _mode == null || _game.S.Winner != null ||
                    _game.S.Current == _humanSide)
                    break;

                if (_game.S.Run != null)
                {
                    if (_humanSide == Side.Corp)
                    {
                        if (_game.S.Run.Stage == RunStage.Approach) break;
                        AiController.ResolveRun(_game);
                    }
                    else
                    {
                        AiController.MaybeRez(_game);
                        if (_game.S.Run != null && _game.S.Run.Stage == RunStage.Approach)
                            _game.Approach(Side.Runner, false);
                    }
                }
                else
                {
                    AiController.TakeTurn(_game, _game.S.Current);
                }

                Refresh();
                await ToSignal(GetTree().CreateTimer(0.16), SceneTreeTimer.SignalName.Timeout);
                if (session != _session) break;
            }
        }
        finally
        {
            if (session == _session)
            {
                _aiBusy = false;
                Refresh();
            }
        }
    }

    // ---------------------------------------------------------------- toasts / modals

    private void ShowToast(string message, Color color)
    {
        ClearToasts();

        var holder = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        holder.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        holder.OffsetTop = 62;
        holder.OffsetBottom = 118;
        _toastHost.AddChild(holder);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        holder.AddChild(center);

        var panel = UiTheme.Panel(new Color(0.02f, 0.035f, 0.06f, 0.98f), new Color(color, 0.75f), 10, 1, 18);
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        center.AddChild(panel);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(UiTheme.Padded(row, 12, 6, 14, 6));
        row.AddChild(UiTheme.IconBadge("!", color, 24, 13));
        row.AddChild(UiTheme.Text(message, 11, UiTheme.Ink, true));

        panel.Modulate = new Color(1, 1, 1, 0);
        var tween = panel.CreateTween();
        tween.TweenProperty(panel, "modulate", Colors.White, 0.12)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(2.2);
        tween.TweenProperty(panel, "modulate", new Color(1, 1, 1, 0), 0.28)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(panel)) panel.QueueFree();
        }));
        _toastTween = tween;
    }

    private void CloseModal()
    {
        ClearModal();
    }

    private void ShowModal(string title, Color color, Control content, float width, float height,
        ModalKind kind, bool dismissible, bool scrollable = true, bool showClose = true)
    {
        ClearModal();
        _modalKind = kind;

        var dim = new ColorRect
        {
            Color = new Color(0, 0, 0, 0.74f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _modalHost.AddChild(dim);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _modalHost.AddChild(center);

        var panel = UiTheme.Panel(new Color(0.022f, 0.038f, 0.065f, 0.99f), new Color(color, 0.55f), 16, 1, 30);
        panel.CustomMinimumSize = new Vector2(width, height);
        panel.MouseFilter = Control.MouseFilterEnum.Stop;
        panel.Modulate = new Color(1, 1, 1, 0);
        center.AddChild(panel);

        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 8);
        panel.AddChild(UiTheme.Padded(body, 18, 12, 18, 14));

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        body.AddChild(header);
        header.AddChild(UiTheme.Text(title, 16, color, true));
        header.AddChild(UiTheme.HSpacer());
        if (showClose) header.AddChild(UiTheme.MiniButton("×", CloseModal, UiTheme.Dim));
        body.AddChild(UiTheme.HDivider(new Color(color, 0.30f)));

        if (scrollable)
        {
            var scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto
            };
            scroll.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(0, 0, 0, 0), null, 0, 0, 0));
            content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            content.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            scroll.AddChild(content);
            body.AddChild(scroll);
        }
        else
        {
            content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            content.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            body.AddChild(content);
        }

        if (dismissible)
        {
            dim.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    CloseModal();
            };
        }

        var tween = panel.CreateTween();
        tween.TweenProperty(panel, "modulate", Colors.White, 0.15)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    private void ShowRulesModal()
    {
        var content = BuildRulesContent();
        ShowModal("ПРАВИЛА ИГРЫ", UiTheme.Cyan, content, 840, 680, ModalKind.Rules, true);
    }

    private void ShowLogModal()
    {
        var content = BuildLogContent();
        ShowModal("ЖУРНАЛ СОБЫТИЙ", UiTheme.Cyan, content, 800, 620, ModalKind.Log, true, false);
    }

    private void MaybeShowEndModals()
    {
        if (_game.S.Winner != null)
        {
            if (_gameOverShown) return;
            _gameOverShown = true;
            ShowGameOverModal();
            return;
        }

        if (_tutorial?.Completed == true && !_tutorialCompleteShown)
        {
            _tutorialCompleteShown = true;
            ShowTutorialCompleteModal();
        }
    }

    private void ShowGameOverModal()
    {
        var won = _game.S.Winner == _humanSide;
        var color = won ? UiTheme.Green : UiTheme.Red;
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);

        var iconCenter = new CenterContainer();
        iconCenter.AddChild(new LogoMark
        {
            CustomMinimumSize = new Vector2(86, 86),
            Accent = color,
            Accent2 = won ? UiTheme.Cyan : UiTheme.Magenta
        });
        content.AddChild(iconCenter);
        content.AddChild(UiTheme.Text(won ? "ПОБЕДА" : "ПОРАЖЕНИЕ", 30, color, true, HorizontalAlignment.Center));
        content.AddChild(UiTheme.Wrapped(_game.S.WinReason, 12, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider(new Color(color, 0.25f)));

        var stats = new HBoxContainer();
        stats.AddThemeConstantOverride("separation", 8);
        content.AddChild(stats);
        stats.AddChild(UiTheme.StatTile("ХАКЕР", $"{_game.Runner.Score}/7", UiTheme.Green, "◆"));
        stats.AddChild(UiTheme.StatTile("КОРПОРАЦИЯ", $"{_game.Corp.Score}/6", UiTheme.Orange, "◆"));
        stats.AddChild(UiTheme.StatTile("ХОДОВ", _game.S.Turn.ToString(), UiTheme.Cyan, "⏱"));
        stats.AddChild(UiTheme.StatTile("ВЗЛОМОВ", _game.S.SuccessfulRuns.ToString(), UiTheme.Magenta, "▲"));

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 10);
        content.AddChild(buttons);
        buttons.AddChild(UiTheme.Button("В МЕНЮ", ShowMenu, UiTheme.PanelHi, 13));
        buttons.AddChild(UiTheme.Button(_mode == GameMode.Tutorial ? "ПОВТОРИТЬ ОБУЧЕНИЕ" : "СЫГРАТЬ ЕЩЁ РАЗ",
            Restart, new Color(color, 0.35f), 13));
        content.AddChild(UiTheme.Text("Та же сторона, новый расклад.", 9, UiTheme.Dim, false, HorizontalAlignment.Center));

        ShowModal(won ? "СИСТЕМА ВЗЛОМАНА" : "СИСТЕМА ЗАЩИЩЕНА", color, content, 620, 440,
            ModalKind.GameOver, false, false, false);
    }

    private void ShowTutorialCompleteModal()
    {
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        var iconCenter = new CenterContainer();
        iconCenter.AddChild(new LogoMark
        {
            CustomMinimumSize = new Vector2(80, 80),
            Accent = UiTheme.Gold,
            Accent2 = UiTheme.Cyan
        });
        content.AddChild(iconCenter);
        content.AddChild(UiTheme.Text("ОБУЧЕНИЕ ЗАВЕРШЕНО", 26, UiTheme.Gold, true, HorizontalAlignment.Center));
        content.AddChild(UiTheme.Wrapped(
            "Ты освоил клики, установку, взлом, лёд и агенды. В свободной игре доступны новые карты.",
            12, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider(new Color(UiTheme.Gold, 0.25f)));

        var rewards = new HFlowContainer();
        rewards.AddThemeConstantOverride("h_separation", 6);
        rewards.AddThemeConstantOverride("v_separation", 6);
        foreach (var code in ProgressStore.Unlocked.OrderBy(c => c))
            if (CardDb.Instance.TryGet(code, out var card))
                rewards.AddChild(UiTheme.Chip(card.DisplayName, UiTheme.Purple, 9));
        if (rewards.GetChildCount() == 0)
            content.AddChild(UiTheme.Text("Новые карты уже в твоей колоде.", 10, UiTheme.Cyan));
        else
            content.AddChild(rewards);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 10);
        content.AddChild(buttons);
        buttons.AddChild(UiTheme.Button("В МЕНЮ", ShowMenu, UiTheme.PanelHi, 13));
        buttons.AddChild(UiTheme.Button("СВОБОДНАЯ ИГРА · ХАКЕР", () => StartFree(Side.Runner),
            new Color(UiTheme.Green, 0.30f), 13));
        buttons.AddChild(UiTheme.Button("СВОБОДНАЯ ИГРА · КОРПОРАЦИЯ", () => StartFree(Side.Corp),
            new Color(UiTheme.Orange, 0.30f), 13));

        ShowModal("НОВЫЙ УРОВЕНЬ ДОСТУПА", UiTheme.Gold, content, 720, 450,
            ModalKind.TutorialDone, true, false);
    }

    // ---------------------------------------------------------------- menu

    private void BuildMenu()
    {
        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 48);
        margin.AddThemeConstantOverride("margin_right", 48);
        margin.AddThemeConstantOverride("margin_top", 30);
        margin.AddThemeConstantOverride("margin_bottom", 26);
        _root.AddChild(margin);

        var center = new CenterContainer();
        margin.AddChild(center);

        var box = new VBoxContainer();
        box.CustomMinimumSize = new Vector2(1220, 0);
        box.AddThemeConstantOverride("separation", 18);
        center.AddChild(box);

        // Hero
        var hero = new HBoxContainer();
        hero.AddThemeConstantOverride("separation", 22);
        box.AddChild(hero);

        hero.AddChild(new LogoMark
        {
            CustomMinimumSize = new Vector2(108, 108),
            Accent = UiTheme.Cyan,
            Accent2 = UiTheme.Magenta
        });

        var titles = new VBoxContainer();
        titles.AddThemeConstantOverride("separation", 0);
        titles.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        hero.AddChild(titles);
        titles.AddChild(UiTheme.Text("ANDROID: NETRUNNER", 46, UiTheme.Ink, true));
        titles.AddChild(UiTheme.Text("НЕОНОВЫЙ КИБЕРПАНК · КАРТОЧНАЯ ДУЭЛЬ", 12,
            new Color(UiTheme.Cyan, 0.85f), true));
        titles.AddChild(UiTheme.Spacer(8));
        titles.AddChild(UiTheme.Wrapped(
            "Хакер вскрывает серверы мегакорпорации. Корпорация строит лёд, " +
            "продвигает агенды и защищает свои секреты. Побеждает тот, кто первым " +
            "наберёт заветные очки.", 13, UiTheme.Muted));

        var heroBadges = new HFlowContainer();
        heroBadges.AddThemeConstantOverride("h_separation", 8);
        heroBadges.AddThemeConstantOverride("v_separation", 6);
        heroBadges.AddChild(UiTheme.Chip("6 УРОКОВ", UiTheme.Gold, 9));
        heroBadges.AddChild(UiTheme.Chip("CORE SET · 90 КАРТ", UiTheme.Cyan, 9));
        heroBadges.AddChild(UiTheme.Chip("PVE · ИИ-ОППОНЕНТ", UiTheme.Green, 9));
        heroBadges.AddChild(UiTheme.Chip("РУССКИЙ ЯЗЫК", UiTheme.Purple, 9));
        titles.AddChild(UiTheme.Spacer(8));
        titles.AddChild(heroBadges);

        hero.AddChild(UiTheme.HSpacer(20));
        var heroButtons = new VBoxContainer();
        heroButtons.AddThemeConstantOverride("separation", 8);
        heroButtons.Alignment = BoxContainer.AlignmentMode.Center;
        hero.AddChild(heroButtons);
        var rulesButton = UiTheme.Button("КАК ИГРАТЬ", ShowRulesModal,
            new Color(UiTheme.Cyan, 0.20f), 13);
        rulesButton.CustomMinimumSize = new Vector2(186, 38);
        heroButtons.AddChild(rulesButton);
        var storyButton = UiTheme.Button("СЮЖЕТ", ShowStory,
            new Color(UiTheme.Purple, 0.20f), 13);
        storyButton.CustomMinimumSize = new Vector2(186, 38);
        heroButtons.AddChild(storyButton);

        // Mode cards
        var modes = new HBoxContainer();
        modes.AddThemeConstantOverride("separation", 16);
        box.AddChild(modes);
        modes.AddChild(BuildTutorialModeCard());
        modes.AddChild(BuildStoryModeCard());
        modes.AddChild(BuildFreeModeCard());

        // Footer
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 10);
        box.AddChild(footer);
        footer.AddChild(UiTheme.Text("ANDROID: NETRUNNER · FAN PROJECT · NOT AFFILIATED WITH WIZARDS OF THE COAST",
            8, UiTheme.Dim, true));
        footer.AddChild(UiTheme.HSpacer());
        if (ProgressStore.TutorialCompleted)
            footer.AddChild(UiTheme.Chip("ОБУЧЕНИЕ ПРОЙДЕНО", UiTheme.Green, 9, true));
        else
            footer.AddChild(UiTheme.Chip("НОВИЧОК", UiTheme.Gold, 9));
        footer.AddChild(UiTheme.Chip("v0.4", UiTheme.Dim, 9));
    }

    private Control BuildTutorialModeCard()
    {
        return ModeCard("РЕЖИМ 01", "ОБУЧЕНИЕ", UiTheme.Gold,
            "Шесть коротких уроков: клики, установка, взлом, лёд, агенды и кража. " +
            "Каждый урок показывает ровно то, что нужно сделать.", box =>
        {
            var progress = ProgressStore.TutorialCompleted ? 6 : 0;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            box.AddChild(row);
            row.AddChild(UiTheme.Text("ПРОГРЕСС", 8, UiTheme.Dim, true));
            row.AddChild(UiTheme.HSpacer());
            row.AddChild(UiTheme.Text($"{progress}/6", 9, UiTheme.Gold, true));
            box.AddChild(UiTheme.Bar(progress, 6, UiTheme.Gold, 6));
            box.AddChild(UiTheme.Spacer(4));
            box.AddChild(UiTheme.Wrapped(ProgressStore.TutorialCompleted
                ? "Обучение пройдено. Можно повторить или сразу перейти в свободную игру."
                : "Рекомендуется для первого запуска: правила объясняются на деле.", 9, UiTheme.Dim));
            box.AddChild(UiTheme.Spacer(6));
            box.AddChild(UiTheme.Button(ProgressStore.TutorialCompleted ? "ПОВТОРИТЬ ОБУЧЕНИЕ" : "НАЧАТЬ ОБУЧЕНИЕ",
                StartTutorial, new Color(UiTheme.Gold, 0.28f), 12));
        });
    }

    private Control BuildStoryModeCard()
    {
        return ModeCard("РЕЖИМ 02", "СЮЖЕТ", UiTheme.Purple,
            "Кампания о войне корпораций и одиночке с декой. Главы открывают новые карты, " +
            "которые попадают в свободную игру.", box =>
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            box.AddChild(row);
            row.AddChild(UiTheme.Text("ОТКРЫТО КАРТ", 8, UiTheme.Dim, true));
            row.AddChild(UiTheme.HSpacer());
            row.AddChild(UiTheme.Text(ProgressStore.Unlocked.Count.ToString(), 9, UiTheme.Purple, true));
            box.AddChild(UiTheme.Bar(ProgressStore.Unlocked.Count, 4, UiTheme.Purple, 6));
            box.AddChild(UiTheme.Spacer(4));
            box.AddChild(UiTheme.Wrapped(ProgressStore.TutorialCompleted
                ? "Глава 1 доступна после обучения. Остальные главы ещё в разработке."
                : "Сюжет откроется после прохождения обучения.", 9, UiTheme.Dim));
            box.AddChild(UiTheme.HDivider(new Color(UiTheme.Purple, 0.20f)));
            box.AddChild(UiTheme.Chip(ProgressStore.TutorialCompleted ? "ГЛАВА 1 · ДОСТУПНА" : "ГЛАВА 1 · ЗАКРЫТА",
                ProgressStore.TutorialCompleted ? UiTheme.Green : UiTheme.Dim, 9));
            box.AddChild(UiTheme.Spacer(6));
            box.AddChild(UiTheme.Button("ОТКРЫТЬ КАМПАНИЮ", ShowStory,
                new Color(UiTheme.Purple, 0.28f), 12));
        });
    }

    private Control BuildFreeModeCard()
    {
        return ModeCard("РЕЖИМ 03", "СВОБОДНАЯ ИГРА", UiTheme.Green,
            "Полная партия по правилам Core Set против ИИ. Выбери сторону, " +
            "собери кредиты и доведи дело до победных очков.", box =>
        {
            box.AddChild(UiTheme.Chip("КОЛОДЫ: KATE · WEYLAND", UiTheme.Cyan, 9));
            box.AddChild(UiTheme.Spacer(4));
            box.AddChild(UiTheme.Wrapped("45 карт у каждой стороны. Все карты из Core Set, " +
                "кроме тех, что открываются в сюжете.", 9, UiTheme.Dim));
            box.AddChild(UiTheme.Spacer(4));
            box.AddChild(UiTheme.HDivider(new Color(UiTheme.Green, 0.20f)));
            box.AddChild(UiTheme.Text("ВЫБЕРИ СТОРОНУ", 8, UiTheme.Dim, true));
            box.AddChild(UiTheme.Button("▲  ИГРАТЬ ХАКЕРОМ", () => StartFree(Side.Runner),
                new Color(UiTheme.Green, 0.26f), 12));
            box.AddChild(UiTheme.Button("◆  ИГРАТЬ КОРПОРАЦИЕЙ", () => StartFree(Side.Corp),
                new Color(UiTheme.Orange, 0.26f), 12));
        });
    }

    private static Control ModeCard(string overline, string title, Color accent, string description,
        Action<VBoxContainer> fill)
    {
        var panel = UiTheme.Panel(new Color(0.035f, 0.060f, 0.10f, 0.94f),
            new Color(accent, 0.32f), 14, 1, 14);
        panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        panel.CustomMinimumSize = new Vector2(360, 320);

        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", 6);
        panel.AddChild(UiTheme.Padded(outer, 16, 14, 16, 14));

        outer.AddChild(UiTheme.Overline(overline, new Color(accent, 0.9f)));
        outer.AddChild(UiTheme.Text(title, 22, UiTheme.Ink, true));
        outer.AddChild(UiTheme.HDivider(new Color(accent, 0.30f)));
        outer.AddChild(UiTheme.Wrapped(description, 11, UiTheme.Muted));

        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 6);
        body.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        outer.AddChild(body);
        fill(body);
        return panel;
    }

    private void BuildStoryScreen()
    {
        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 48);
        margin.AddThemeConstantOverride("margin_right", 48);
        margin.AddThemeConstantOverride("margin_top", 28);
        margin.AddThemeConstantOverride("margin_bottom", 28);
        _root.AddChild(margin);

        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        margin.AddChild(scroll);

        var box = new VBoxContainer();
        box.CustomMinimumSize = new Vector2(1180, 0);
        box.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(box);

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        box.AddChild(header);
        header.AddChild(UiTheme.Button("←  В МЕНЮ", ShowMenu, new Color(UiTheme.PanelHi, 0.9f), 11));
        header.AddChild(UiTheme.Text("СЮЖЕТНАЯ КАМПАНИЯ", 24, UiTheme.Purple, true));
        header.AddChild(UiTheme.HSpacer());
        header.AddChild(UiTheme.Chip($"КАРТ ОТКРЫТО: {ProgressStore.Unlocked.Count}", UiTheme.Purple, 9));

        var hero = UiTheme.Panel(new Color(0.055f, 0.035f, 0.09f, 0.90f),
            new Color(UiTheme.Purple, 0.30f), 14, 1, 14);
        box.AddChild(hero);
        var heroRow = new HBoxContainer();
        heroRow.AddThemeConstantOverride("separation", 18);
        hero.AddChild(UiTheme.Padded(heroRow, 18, 14, 18, 14));
        heroRow.AddChild(new LogoMark
        {
            CustomMinimumSize = new Vector2(86, 86),
            Accent = UiTheme.Purple,
            Accent2 = UiTheme.Gold
        });
        var heroText = new VBoxContainer();
        heroText.AddThemeConstantOverride("separation", 3);
        heroText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        heroRow.AddChild(heroText);
        heroText.AddChild(UiTheme.Text("ЧЁРНЫЙ РЫНОК ДАННЫХ", 26, UiTheme.Ink, true));
        heroText.AddChild(UiTheme.Wrapped("Три главы о том, как один хакер влез в сеть, которую " +
            "не должно было быть возможно вскрыть. Каждая глава добавляет карты в свободную игру.", 12, UiTheme.Muted));
        heroText.AddChild(UiTheme.Text(ProgressStore.TutorialCompleted
            ? "ПРОЛОГ ПРОЙДЕН · ГЛАВА 1 ЖДЁТ"
            : "СНАЧАЛА ПРОЙДИ ОБУЧЕНИЕ", 9,
            ProgressStore.TutorialCompleted ? UiTheme.Green : UiTheme.Gold, true));
        heroRow.AddChild(UiTheme.Chip(ProgressStore.TutorialCompleted ? "ДОСТУПНО" : "ЗАКРЫТО",
            ProgressStore.TutorialCompleted ? UiTheme.Green : UiTheme.Dim, 10, true));

        var chapters = new HBoxContainer();
        chapters.AddThemeConstantOverride("separation", 14);
        box.AddChild(chapters);
        chapters.AddChild(StoryChapter("ГЛАВА 01", "ПЕРВЫЙ КОНТАКТ", UiTheme.Cyan,
            "Ночной заказ: вытащить данные из старого узла Weyland. Просто? Только если не считать льда.",
            ProgressStore.TutorialCompleted, "НАГРАДА: 2 КАРТЫ"));
        chapters.AddChild(StoryChapter("ГЛАВА 02", "ЛЕДЯНОЙ ЛАБИРИНТ", UiTheme.Purple,
            "След ведёт в лаборатории Jinteki. Здесь данные умеют давать сдачи.",
            false, "В РАЗРАБОТКЕ"));
        chapters.AddChild(StoryChapter("ГЛАВА 03", "КОРПОРАТИВНАЯ ВОЙНА", UiTheme.Orange,
            "NBN выходит на сцену. Правда стоит дороже, чем любой кредит.",
            false, "В РАЗРАБОТКЕ"));

        var unlocks = UiTheme.Panel(new Color(0.035f, 0.060f, 0.10f, 0.90f),
            new Color(UiTheme.Purple, 0.22f), 12, 1, 8);
        box.AddChild(unlocks);
        var unlockBox = new VBoxContainer();
        unlockBox.AddThemeConstantOverride("separation", 8);
        unlocks.AddChild(UiTheme.Padded(unlockBox, 14, 10, 14, 12));
        var unlockHeader = new HBoxContainer();
        unlockHeader.AddThemeConstantOverride("separation", 8);
        unlockBox.AddChild(unlockHeader);
        unlockHeader.AddChild(UiTheme.Text("ОТКРЫТЫЕ КАРТЫ", 12, UiTheme.Purple, true));
        unlockHeader.AddChild(UiTheme.HSpacer());
        unlockHeader.AddChild(UiTheme.Button("СВОБОДНАЯ ИГРА", () => StartFree(Side.Runner),
            new Color(UiTheme.Green, 0.24f), 11));
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        flow.AddThemeConstantOverride("v_separation", 6);
        if (ProgressStore.Unlocked.Count == 0)
            flow.AddChild(UiTheme.Text("Пройди обучение, чтобы открыть первые карты.", 10, UiTheme.Dim));
        foreach (var code in ProgressStore.Unlocked.OrderBy(c => c))
            if (CardDb.Instance.TryGet(code, out var card))
                flow.AddChild(UiTheme.Chip(card.DisplayName, UiTheme.Purple, 9));
        unlockBox.AddChild(flow);
    }

    private static Control StoryChapter(string number, string title, Color accent,
        string description, bool available, string footer)
    {
        var panel = UiTheme.Panel(new Color(0.035f, 0.060f, 0.10f, 0.92f),
            new Color(accent, available ? 0.42f : 0.16f), 12, 1, 8);
        panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        panel.CustomMinimumSize = new Vector2(360, 190);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(UiTheme.Padded(box, 14, 12, 14, 12));
        box.AddChild(UiTheme.Overline(number, new Color(accent, available ? 0.9f : 0.45f)));
        box.AddChild(UiTheme.Text(title, 17, available ? UiTheme.Ink : UiTheme.Dim, true));
        box.AddChild(UiTheme.HDivider(new Color(accent, 0.20f)));
        box.AddChild(UiTheme.Wrapped(description, 10, available ? UiTheme.Muted : UiTheme.Dim));
        box.AddChild(UiTheme.HSpacer(1));
        box.AddChild(UiTheme.Chip(footer, available ? accent : UiTheme.Dim, 8));
        if (available)
        {
            var button = UiTheme.Button("НАЧАТЬ ГЛАВУ", () => { }, new Color(accent, 0.20f), 11);
            button.Disabled = true;
            button.TooltipText = "Сюжетные миссии ещё в разработке.";
            box.AddChild(button);
        }
        return panel;
    }

    // ---------------------------------------------------------------- playmat

    private void BuildGame()
    {
        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        _root.AddChild(margin);

        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", 8);
        margin.AddChild(outer);
        outer.AddChild(BuildTopBar());

        var body = new HBoxContainer();
        body.AddThemeConstantOverride("separation", 10);
        body.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        outer.AddChild(body);

        var board = new VBoxContainer();
        board.AddThemeConstantOverride("separation", 0);
        board.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        board.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        body.AddChild(board);

        board.AddChild(BuildCorpZone());
        board.AddChild(BuildFirewall());
        if (_game.S.Run != null) board.AddChild(BuildRunBanner());
        board.AddChild(BuildRunnerZone());
        board.AddChild(BuildHandArea());

        body.AddChild(BuildRail());
    }

    private Control BuildTopBar()
    {
        var panel = UiTheme.Panel(new Color(0.030f, 0.055f, 0.090f, 0.96f),
            new Color(UiTheme.Cyan, 0.18f), 12, 1, 10);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        panel.AddChild(UiTheme.Padded(row, 12, 7, 12, 7));

        row.AddChild(new LogoMark
        {
            CustomMinimumSize = new Vector2(34, 34),
            Accent = UiTheme.Cyan,
            Accent2 = UiTheme.Magenta
        });
        var title = new VBoxContainer();
        title.AddThemeConstantOverride("separation", 0);
        title.AddChild(UiTheme.Text("ANDROID: NETRUNNER", 13, UiTheme.Ink, true));
        title.AddChild(UiTheme.Overline(ModeLabel(), UiTheme.Cyan, 8));
        row.AddChild(title);
        row.AddChild(UiTheme.VDivider(new Color(UiTheme.Line, 0.8f), 26));

        var turnSide = _game.S.Player(_game.S.Current);
        var turnColor = _game.S.Current == Side.Runner ? UiTheme.Green : UiTheme.Orange;
        row.AddChild(UiTheme.IconBadge(_game.S.Current == Side.Runner ? "▲" : "◆", turnColor, 28, 13));
        var turnBox = new VBoxContainer();
        turnBox.AddThemeConstantOverride("separation", 0);
        row.AddChild(turnBox);
        turnBox.AddChild(UiTheme.Text("ХОД " + (_game.S.Current == Side.Runner ? "ХАКЕРА" : "КОРПОРАЦИИ"),
            11, turnColor, true));
        turnBox.AddChild(UiTheme.Text($"ход {_game.S.Turn} · {turnSide.Credits}¤ · {turnSide.Clicks}⏱",
            9, UiTheme.Dim));

        row.AddChild(UiTheme.HSpacer());
        row.AddChild(BuildClickPips(turnSide.Clicks, 4, turnColor));
        row.AddChild(UiTheme.Chip($"¤ {turnSide.Credits}", UiTheme.Gold, 10));
        row.AddChild(UiTheme.Chip($"◆ {_game.Runner.Score}/7 · {_game.Corp.Score}/6", UiTheme.Purple, 10));
        if (_aiBusy)
            row.AddChild(UiTheme.Chip("ИИ ДУМАЕТ…", UiTheme.Magenta, 9, true));
        else if (_game.S.Winner != null)
            row.AddChild(UiTheme.Chip("ИГРА ОКОНЧЕНА", UiTheme.Gold, 9, true));

        row.AddChild(UiTheme.MiniButton("ПРАВИЛА", ShowRulesModal, UiTheme.Cyan, true, "H / F1"));
        row.AddChild(UiTheme.MiniButton("ЖУРНАЛ", ShowLogModal, UiTheme.Cyan));
        row.AddChild(UiTheme.MiniButton("В МЕНЮ", ShowMenu, UiTheme.Dim));
        return panel;
    }

    private string ModeLabel()
    {
        if (_tutorial != null) return $"ОБУЧЕНИЕ · УРОК {_tutorial.Index + 1}/{_tutorial.Count}";
        return _mode == GameMode.Free
            ? "СВОБОДНАЯ ИГРА · " + (_humanSide == Side.Runner ? "ХАКЕР" : "КОРПОРАЦИЯ")
            : "ИГРА";
    }

    private static Control BuildClickPips(int value, int max, Color color)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 4);
        for (var i = 0; i < max; i++)
        {
            var pip = new PanelContainer
            {
                CustomMinimumSize = new Vector2(13, 13),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var style = new StyleBoxFlat
            {
                BgColor = i < value ? new Color(color, 0.85f) : new Color(1, 1, 1, 0.05f),
                BorderColor = i < value ? color : new Color(1, 1, 1, 0.12f)
            };
            style.SetCornerRadiusAll(6);
            style.SetBorderWidthAll(1);
            pip.AddThemeStyleboxOverride("panel", style);
            row.AddChild(pip);
        }
        return row;
    }

    private Control BuildCorpZone()
    {
        var panel = UiTheme.Panel(new Color(0.075f, 0.045f, 0.035f, 0.70f),
            new Color(UiTheme.Orange, 0.24f), 12, 1, 10);
        panel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        panel.SizeFlagsStretchRatio = 1.08f;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(UiTheme.Padded(box, 8, 5, 8, 6));

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        box.AddChild(header);
        header.AddChild(UiTheme.IconBadge("◆", UiTheme.Orange, 30, 14));
        var identity = new VBoxContainer();
        identity.AddThemeConstantOverride("separation", 0);
        header.AddChild(identity);
        identity.AddChild(UiTheme.Overline("КОРПОРАЦИЯ", UiTheme.Orange, 8));
        var name = UiTheme.Text(_game.Corp.Identity?.Data.DisplayName ?? "Корпорация", 12, UiTheme.Ink, true);
        name.TooltipText = name.Text;
        identity.AddChild(name);

        header.AddChild(BuildClickPips(_game.Corp.Clicks, 4, UiTheme.Orange));
        header.AddChild(UiTheme.Chip($"¤ {_game.Corp.Credits}", UiTheme.Gold, 10));
        header.AddChild(UiTheme.Chip($"◆ {_game.Corp.Score}/6", UiTheme.Purple, 10));
        header.AddChild(UiTheme.Chip($"РУКА {_game.Corp.Hand.Count}/{_game.Corp.MaxHandSize}", UiTheme.Cyan, 9));
        header.AddChild(UiTheme.Chip($"R&D {_game.Corp.Deck.Count}", UiTheme.Dim, 9));
        if (_game.Corp.Tags > 0) header.AddChild(UiTheme.Chip($"TAG {_game.Corp.Tags}", UiTheme.Red, 9));
        header.AddChild(UiTheme.HSpacer());

        var scoreBox = new VBoxContainer();
        scoreBox.AddThemeConstantOverride("separation", 2);
        scoreBox.CustomMinimumSize = new Vector2(130, 0);
        header.AddChild(scoreBox);
        scoreBox.AddChild(UiTheme.Text($"АГЕНДЫ {_game.Corp.Scored.Count} · {_game.Corp.Score}/6",
            8, UiTheme.Dim, true));
        scoreBox.AddChild(UiTheme.Bar(_game.Corp.Score, 6, UiTheme.Purple, 5));

        if (_choosingServerForInstall)
        {
            header.AddChild(UiTheme.Chip("ВЫБЕРИ СЕРВЕР", UiTheme.Gold, 9, true));
            header.AddChild(UiTheme.MiniButton("ОТМЕНА", CancelInstall, UiTheme.Dim));
        }

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        scroll.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(0, 0, 0, 0), null, 0, 0, 0));
        box.AddChild(scroll);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        row.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(row);

        foreach (var server in _game.Corp.Servers)
            row.AddChild(BuildServerColumn(server));

        if (_choosingServerForInstall && SelectedCard() is { Data.IsIce: false })
            row.AddChild(BuildNewRemoteColumn());

        if (_game.Corp.Servers.Count(s => s.IsRemote) == 0 && !_choosingServerForInstall)
        {
            var hint = UiTheme.Panel(new Color(0.05f, 0.07f, 0.10f, 0.45f),
                new Color(UiTheme.Orange, 0.12f), 10, 1, 0);
            hint.CustomMinimumSize = new Vector2(148, 0);
            var hintBox = new VBoxContainer();
            hintBox.Alignment = BoxContainer.AlignmentMode.Center;
            hint.AddChild(UiTheme.Padded(hintBox, 10, 10, 10, 10));
            hintBox.AddChild(UiTheme.Text("УДАЛЁННЫХ\nСЕРВЕРОВ НЕТ", 9, UiTheme.Dim, true, HorizontalAlignment.Center));
            hintBox.AddChild(UiTheme.Text("Корпорация может\nустановить агенду.", 8, UiTheme.Dim, false, HorizontalAlignment.Center));
            row.AddChild(hint);
        }

        row.AddChild(BuildCorpSidePanel());
        return panel;
    }

    private Control BuildCorpSidePanel()
    {
        var panel = UiTheme.Panel(new Color(0.030f, 0.045f, 0.070f, 0.42f),
            new Color(UiTheme.Orange, 0.10f), 10, 1, 0);
        panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        panel.CustomMinimumSize = new Vector2(230, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        panel.AddChild(UiTheme.Padded(box, 12, 9, 12, 9));

        box.AddChild(UiTheme.Overline("СЕРВЕРНАЯ СЕТЬ", new Color(UiTheme.Orange, 0.7f)));
        var iceCount = _game.Corp.Servers.Sum(s => s.Ice.Count);
        var rootCount = _game.Corp.Servers.Sum(s => s.Root.Count);
        var remoteCount = _game.Corp.Servers.Count(s => s.IsRemote);
        var stats = new HBoxContainer();
        stats.AddThemeConstantOverride("separation", 6);
        box.AddChild(stats);
        stats.AddChild(UiTheme.Chip($"ЛЁД {iceCount}", UiTheme.Cyan, 8));
        stats.AddChild(UiTheme.Chip($"КАРТ {rootCount}", UiTheme.Orange, 8));
        stats.AddChild(UiTheme.Chip($"REMOTE {remoteCount}", UiTheme.Purple, 8));
        box.AddChild(UiTheme.Spacer(2));
        box.AddChild(UiTheme.HDivider(new Color(UiTheme.Orange, 0.14f)));
        box.AddChild(UiTheme.Text(_humanSide == Side.Runner ? "КАК ВЗЛОМАТЬ" : "КАК ЗАЩИЩАТЬСЯ",
            9, _humanSide == Side.Runner ? UiTheme.Green : UiTheme.Orange, true));
        box.AddChild(UiTheme.Wrapped(_humanSide == Side.Runner
            ? "Выбери сервер и нажми «Взлом». На подходе корпорация решает, активировать ли лёд. " +
              "На встрече усиливай взломщика и ломай подпрограммы."
            : "Ставь лёд на HQ и R&D. Агенды и активы устанавливай в удалённые серверы, " +
              "затем продвигай их кликами и кредитами.", 9, UiTheme.Dim));
        box.AddChild(UiTheme.HSpacer(1));
        if (_humanSide == Side.Runner)
            box.AddChild(UiTheme.Text("СОВЕТ: агенда в сервере помечена золотом.", 8, UiTheme.Gold));
        else
            box.AddChild(UiTheme.Text("СОВЕТ: не оставляй центральные серверы без льда.", 8, UiTheme.Gold));
        return panel;
    }

    private Control BuildServerColumn(Server server)
    {
        var remote = server.IsRemote;
        var headerColor = remote ? UiTheme.Orange : UiTheme.Cyan;
        var validTarget = _choosingServerForInstall && SelectedCard() is { } target &&
                          IsValidInstallTarget(server, target);
        var border = _choosingServerForInstall
            ? new Color(validTarget ? UiTheme.Green : UiTheme.Red, validTarget ? 0.75f : 0.35f)
            : new Color(headerColor, 0.24f);
        var panel = UiTheme.Panel(new Color(0.028f, 0.050f, 0.080f, 0.78f), border, 10, 1, 4);
        panel.CustomMinimumSize = new Vector2(150, 0);
        panel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 3);
        panel.AddChild(UiTheme.Padded(box, 5, 4, 5, 5));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 4);
        box.AddChild(head);
        var headText = UiTheme.Text(ServerDisplayName(server), 8, headerColor, true);
        headText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        headText.ClipText = true;
        head.AddChild(headText);
        var rootCount = server.Ice.Count + server.Root.Count;
        if (rootCount > 0) head.AddChild(UiTheme.Text(rootCount.ToString(), 8, UiTheme.Dim, true));

        var iceCards = server.Ice.AsEnumerable().Reverse()
            .Select(c => (Control)BuildServerCard(c, 68, 86)).ToList();
        if (iceCards.Count > 0)
        {
            box.AddChild(UiTheme.Text("ЛЁД", 7, new Color(UiTheme.Cyan, 0.7f), true));
            var stack = new CardStack();
            stack.Configure(iceCards, 68, 86, 28, false);
            box.AddChild(stack);
        }
        else
        {
            box.AddChild(EmptyLane("НЕТ ЛЬДА", UiTheme.Cyan, 48));
        }

        var rootCards = server.Root.Select(c => (Control)BuildServerCard(c, 68, 86)).ToList();
        if (rootCards.Count > 0)
        {
            box.AddChild(UiTheme.Text("СЕРВЕР", 7, new Color(UiTheme.Orange, 0.7f), true));
            var stack = new CardStack();
            stack.Configure(rootCards, 68, 86, 30, true);
            box.AddChild(stack);
        }
        else
        {
            box.AddChild(EmptyLane("ПУСТО", UiTheme.Orange, 40));
        }

        box.AddChild(UiTheme.HSpacer(1));
        if (!_choosingServerForInstall && _humanSide == Side.Runner && MyTurn && _game.S.Run == null)
        {
            box.AddChild(UiTheme.MiniButton("ВЗЛОМ", () => StartRun(server.Name),
                server.Root.Any(c => c.Data.IsAgenda && IsVisibleToHuman(c)) ? UiTheme.Gold : UiTheme.Cyan));
        }
        else if (_choosingServerForInstall)
        {
            box.AddChild(UiTheme.Text(validTarget ? "УСТАНОВИТЬ СЮДА" : "НЕЛЬЗЯ",
                7, validTarget ? UiTheme.Green : UiTheme.Red, true, HorizontalAlignment.Center));
        }

        if (_choosingServerForInstall)
        {
            var overlay = new ColorRect
            {
                Color = new Color(validTarget ? UiTheme.Green : UiTheme.Red, validTarget ? 0.10f : 0.06f),
                MouseFilter = Control.MouseFilterEnum.Stop,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                TooltipText = validTarget ? "Установить в " + ServerDisplayName(server) : "Сюда нельзя установить эту карту"
            };
            overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            panel.AddChild(overlay);
            overlay.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    TryInstallToServer(server.Name);
            };
        }

        return panel;
    }

    private Control BuildServerCard(CardInstance card, float width, float height)
    {
        var faceDown = !IsVisibleToHuman(card);
        var widget = CardWidget.Build(card, faceDown, card.Uid == _selectedUid, width, height);
        if (!_choosingServerForInstall)
        {
            widget.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    SelectCard(card.Uid);
            };
        }
        return widget;
    }

    private static Control EmptyLane(string text, Color color, float height)
    {
        var lane = UiTheme.Panel(new Color(1, 1, 1, 0.018f), new Color(color, 0.12f), 7, 1, 0);
        lane.CustomMinimumSize = new Vector2(0, height);
        var center = new CenterContainer();
        lane.AddChild(center);
        center.AddChild(UiTheme.Text(text, 8, new Color(color, 0.55f), true));
        return lane;
    }

    private Control BuildNewRemoteColumn()
    {
        var panel = UiTheme.Panel(new Color(UiTheme.Green, 0.06f), new Color(UiTheme.Green, 0.55f), 10, 1, 6);
        panel.CustomMinimumSize = new Vector2(150, 0);
        panel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        panel.MouseFilter = Control.MouseFilterEnum.Stop;
        panel.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        panel.TooltipText = "Создать новый удалённый сервер";

        var center = new CenterContainer();
        panel.AddChild(center);
        var box = new VBoxContainer();
        box.Alignment = BoxContainer.AlignmentMode.Center;
        center.AddChild(box);
        box.AddChild(UiTheme.Text("+ НОВЫЙ", 13, UiTheme.Green, true, HorizontalAlignment.Center));
        box.AddChild(UiTheme.Text("УДАЛЁННЫЙ\nСЕРВЕР", 9, UiTheme.Green, true, HorizontalAlignment.Center));
        box.AddChild(UiTheme.Spacer(5));
        box.AddChild(UiTheme.Text("установить карту", 8, UiTheme.Dim, false, HorizontalAlignment.Center));

        panel.GuiInput += ev =>
        {
            if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                TryInstallNewRemote();
        };
        return panel;
    }

    private Control BuildFirewall()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.CustomMinimumSize = new Vector2(0, 22);
        var line = UiTheme.HDivider(new Color(UiTheme.Cyan, 0.16f));
        line.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(line);
        var center = new HBoxContainer();
        center.AddThemeConstantOverride("separation", 5);
        center.AddChild(UiTheme.Text("◆", 8, new Color(UiTheme.Cyan, 0.65f), true));
        center.AddChild(UiTheme.Text("ФАЕРВОЛ", 8, new Color(UiTheme.Cyan, 0.65f), true));
        center.AddChild(UiTheme.Text("◆", 8, new Color(UiTheme.Cyan, 0.65f), true));
        row.AddChild(center);
        line = UiTheme.HDivider(new Color(UiTheme.Cyan, 0.16f));
        line.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(line);
        return row;
    }

    private Control BuildRunBanner()
    {
        var run = _game.S.Run;
        var serverName = run?.Server.Name;
        var ice = run?.IceCard;
        var panel = UiTheme.Panel(new Color(0.06f, 0.035f, 0.08f, 0.85f),
            new Color(UiTheme.Magenta, 0.40f), 8, 1, 6);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(UiTheme.Padded(row, 10, 3, 10, 3));
        row.AddChild(UiTheme.IconBadge("▲", UiTheme.Magenta, 22, 11));
        row.AddChild(UiTheme.Text("ВЗЛОМ", 9, UiTheme.Magenta, true));
        if (serverName != null)
        {
            var server = _game.Corp.Servers.FirstOrDefault(s => s.Name == serverName);
            if (server != null) row.AddChild(UiTheme.Text(ServerDisplayName(server), 10, UiTheme.Ink, true));
        }
        row.AddChild(UiTheme.Text("·", 9, UiTheme.Dim));
        row.AddChild(UiTheme.Text(RunStageLabel(run!.Stage), 9, UiTheme.Cyan, true));
        if (ice != null)
        {
            row.AddChild(UiTheme.Text("·", 9, UiTheme.Dim));
            row.AddChild(UiTheme.Text(IsVisibleToHuman(ice) ? ice.Data.DisplayName : "скрытый лёд",
                9, UiTheme.Muted));
            if (run.Stage == RunStage.Encounter)
            {
                row.AddChild(UiTheme.Chip($"СИЛА {ice.Data.Strength + ice.Advancements}", UiTheme.Cyan, 8));
                row.AddChild(UiTheme.Chip($"СЛОМАНО {run.Broken}/{_game.SubroutineCount(ice)}", UiTheme.Magenta, 8));
            }
        }
        row.AddChild(UiTheme.HSpacer());
        if (_game.S.Current == Side.Runner)
            row.AddChild(UiTheme.Chip("ТВОЙ ВЗЛОМ", UiTheme.Green, 8, true));
        return panel;
    }

    private static string RunStageLabel(RunStage stage) => stage switch
    {
        RunStage.Approach => "ПОДХОД",
        RunStage.Encounter => "ВСТРЕЧА",
        RunStage.Access => "ДОСТУП",
        RunStage.Finished => "ЗАВЕРШЁН",
        _ => "—"
    };

    private Control BuildRunnerZone()
    {
        var panel = UiTheme.Panel(new Color(0.035f, 0.070f, 0.060f, 0.68f),
            new Color(UiTheme.Green, 0.24f), 12, 1, 10);
        panel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(UiTheme.Padded(box, 8, 5, 8, 6));

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        box.AddChild(header);
        header.AddChild(UiTheme.IconBadge("▲", UiTheme.Green, 30, 14));
        var identity = new VBoxContainer();
        identity.AddThemeConstantOverride("separation", 0);
        header.AddChild(identity);
        identity.AddChild(UiTheme.Overline("ХАКЕР", UiTheme.Green, 8));
        var name = UiTheme.Text(_game.Runner.Identity?.Data.DisplayName ?? "Хакер", 12, UiTheme.Ink, true);
        name.TooltipText = name.Text;
        identity.AddChild(name);

        header.AddChild(UiTheme.Chip($"¤ {_game.Runner.Credits}", UiTheme.Gold, 10));
        header.AddChild(UiTheme.Chip($"⏱ {_game.Runner.Clicks}", UiTheme.Green, 10));
        header.AddChild(UiTheme.Chip($"◆ {_game.Runner.Score}/7", UiTheme.Purple, 10));
        header.AddChild(UiTheme.Chip($"MU {_game.Runner.MemoryUsed}/{_game.Runner.MemoryLimit}", UiTheme.Cyan, 9));
        header.AddChild(UiTheme.Chip($"LINK {_game.Runner.Link}", UiTheme.Cyan, 9));
        if (_game.Runner.Tags > 0)
            header.AddChild(UiTheme.Chip($"TAG {_game.Runner.Tags}", UiTheme.Red, 9));
        header.AddChild(UiTheme.Chip($"РУКА {_game.Runner.Hand.Count}", UiTheme.Dim, 9));
        header.AddChild(UiTheme.HSpacer());

        var scoreBox = new VBoxContainer();
        scoreBox.AddThemeConstantOverride("separation", 2);
        scoreBox.CustomMinimumSize = new Vector2(130, 0);
        header.AddChild(scoreBox);
        scoreBox.AddChild(UiTheme.Text($"УКРАДЕНО {_game.Runner.Scored.Count} · {_game.Runner.Score}/7",
            8, UiTheme.Dim, true));
        scoreBox.AddChild(UiTheme.Bar(_game.Runner.Score, 7, UiTheme.Green, 5));

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(0, 98)
        };
        scroll.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(0, 0, 0, 0), null, 0, 0, 0));
        box.AddChild(scroll);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        scroll.AddChild(row);

        if (_game.Runner.Installed.Count == 0)
        {
            row.AddChild(RigSlot("ПРОГРАММЫ", "взломщики · MU", UiTheme.Green));
            row.AddChild(RigSlot("ЖЕЛЕЗО", "чипы и модули", new Color("#4d9dff")));
            row.AddChild(RigSlot("РЕСУРСЫ", "контакты и доход", UiTheme.Cyan));
        }
        foreach (var card in _game.Runner.Installed)
        {
            var widget = CardWidget.Build(card, false, card.Uid == _selectedUid, 74, 92);
            widget.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            widget.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            widget.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    SelectCard(card.Uid);
            };
            row.AddChild(widget);
        }

        if (_game.Runner.Scored.Count > 0)
        {
            row.AddChild(UiTheme.VDivider(new Color(UiTheme.Green, 0.20f), 76));
            var stolen = new VBoxContainer();
            stolen.AddThemeConstantOverride("separation", 2);
            stolen.AddChild(UiTheme.Text("УКРАДЕНО", 8, UiTheme.Dim, true));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 4);
            flow.AddThemeConstantOverride("v_separation", 4);
            foreach (var agenda in _game.Runner.Scored)
                flow.AddChild(UiTheme.Chip(agenda.Data.DisplayName, UiTheme.Purple, 8));
            stolen.AddChild(flow);
            row.AddChild(stolen);
        }

        return panel;
    }

    private Control BuildHandArea()
    {
        var holder = new VBoxContainer();
        holder.AddThemeConstantOverride("separation", 0);
        holder.CustomMinimumSize = new Vector2(0, 192);
        holder.SizeFlagsVertical = Control.SizeFlags.Fill;

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        holder.AddChild(header);
        header.AddChild(UiTheme.Text("РУКА", 9, UiTheme.Dim, true));
        header.AddChild(UiTheme.Text($"{HumanHand.Count}/{_game.S.Player(_humanSide).MaxHandSize}",
            9, UiTheme.Ink, true));
        header.AddChild(UiTheme.Text("·", 9, UiTheme.Dim));
        header.AddChild(UiTheme.Text("клик по карте — выбрать", 8, UiTheme.Dim));
        header.AddChild(UiTheme.HSpacer());
        if (HumanHand.Count > _game.S.Player(_humanSide).MaxHandSize)
            header.AddChild(UiTheme.Chip("ПЕРЕЛИМИТ РУКИ", UiTheme.Red, 8, true));
        header.AddChild(UiTheme.Text("1 — кредит · 2 — добор · E — конец хода", 8, UiTheme.Dim));

        var fan = new FanLayout
        {
            CardWidth = 126,
            CardHeight = 158,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 166)
        };
        holder.AddChild(fan);

        Control? selectedWidget = null;
        foreach (var card in HumanHand)
        {
            var widget = CardWidget.Build(card, false, card.Uid == _selectedUid, 126, 158);
            widget.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                    SelectCard(card.Uid);
            };
            widget.MouseEntered += () => fan.SetHover(widget, true);
            widget.MouseExited += () => fan.SetHover(widget, false);
            fan.AddCard(widget);
            if (card.Uid == _selectedUid) selectedWidget = widget;
        }
        fan.Layout();
        fan.SetSelected(selectedWidget);
        return holder;
    }

    private Control BuildRail()
    {
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(258, 0),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        scroll.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(0, 0, 0, 0), null, 0, 0, 0));

        var rail = new VBoxContainer();
        rail.AddThemeConstantOverride("separation", 8);
        rail.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(rail);

        if (_tutorial != null) rail.AddChild(BuildTutorialPanel());
        if (_game.S.Run != null) rail.AddChild(BuildRunPanel());
        if (SelectedCard() != null) rail.AddChild(BuildInspectorPanel());
        rail.AddChild(BuildBaseActionsPanel());
        if (SelectedCard() == null) rail.AddChild(BuildInspectorHint());
        rail.AddChild(BuildLogPeek());
        return scroll;
    }

    private Control BuildInspectorHint()
    {
        var panel = UiTheme.Panel(new Color(0.030f, 0.050f, 0.080f, 0.62f),
            new Color(UiTheme.Cyan, 0.14f), 10, 1, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 3);
        panel.AddChild(UiTheme.Padded(box, 10, 6, 10, 8));
        box.AddChild(UiTheme.Overline("ИНСПЕКТОР", UiTheme.Dim));
        box.AddChild(UiTheme.Text("Ничего не выбрано", 10, UiTheme.Muted, true));
        box.AddChild(UiTheme.Wrapped("Кликни по карте в руке, риге или сервере — " +
            "здесь появятся её свойства и доступные действия.", 8, UiTheme.Dim));
        return panel;
    }

    private Control BuildTutorialPanel()
    {
        var step = _tutorial!.Current;
        var panel = UiTheme.Glass(UiTheme.Gold, new Color(UiTheme.Gold, 0.42f), 12);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(UiTheme.Padded(box, 11, 8, 11, 9));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 6);
        box.AddChild(head);
        head.AddChild(UiTheme.Overline("ОБУЧЕНИЕ", UiTheme.Gold));
        head.AddChild(UiTheme.HSpacer());
        head.AddChild(UiTheme.Chip($"{_tutorial.Index + 1}/{_tutorial.Count}", UiTheme.Gold, 8, true));
        box.AddChild(UiTheme.Text(step.Title, 12, UiTheme.Ink, true));
        box.AddChild(UiTheme.Wrapped(step.Task, 10, new Color(UiTheme.Ink, 0.92f)));
        box.AddChild(UiTheme.Pips(_tutorial.Index, _tutorial.Count, UiTheme.Gold, 7, 4));
        box.AddChild(UiTheme.HDivider(new Color(UiTheme.Gold, 0.20f)));
        box.AddChild(UiTheme.Text("ПОДСКАЗКА", 8, UiTheme.Dim, true));
        box.AddChild(UiTheme.Wrapped(step.Hint, 9, UiTheme.Muted));
        return panel;
    }

    private Control BuildRunPanel()
    {
        var run = _game.S.Run!;
        var runServer = _game.Corp.Servers.FirstOrDefault(s => s.Name == run.Server.Name);
        var panel = UiTheme.Glass(UiTheme.Magenta, new Color(UiTheme.Magenta, 0.42f), 12);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        panel.AddChild(UiTheme.Padded(box, 11, 8, 11, 9));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 6);
        box.AddChild(head);
        head.AddChild(UiTheme.Overline("ВЗЛОМ", UiTheme.Magenta));
        head.AddChild(UiTheme.HSpacer());
        head.AddChild(UiTheme.Chip(RunStageLabel(run.Stage), UiTheme.Cyan, 8, true));
        box.AddChild(UiTheme.Text("Сервер: " + (runServer != null
            ? ServerDisplayName(runServer)
            : run.Server.Name), 11, UiTheme.Ink, true));

        var ice = run.IceCard;
        if (ice != null)
        {
            var visible = IsVisibleToHuman(ice);
            box.AddChild(UiTheme.Text(visible ? ice.Data.DisplayName : "Скрытый лёд", 11,
                visible ? UiTheme.Ink : UiTheme.Dim, true));
            if (visible)
            {
                var chips = new HFlowContainer();
                chips.AddThemeConstantOverride("h_separation", 4);
                chips.AddThemeConstantOverride("v_separation", 4);
                chips.AddChild(UiTheme.Chip($"СИЛА {ice.Data.Strength + ice.Advancements}", UiTheme.Cyan, 8));
                chips.AddChild(UiTheme.Chip($"◆ {_game.SubroutineCount(ice)}", UiTheme.Magenta, 8));
                chips.AddChild(UiTheme.Chip(UiTheme.TypeLabel(ice.Data.Type), UiTheme.Cyan, 8));
                if (run.Stage == RunStage.Encounter)
                    chips.AddChild(UiTheme.Chip($"СЛОМАНО {run.Broken}/{_game.SubroutineCount(ice)}",
                        run.Broken >= _game.SubroutineCount(ice) ? UiTheme.Green : UiTheme.Orange, 8));
                box.AddChild(chips);
            }
        }

        if (run.Stage == RunStage.Approach)
        {
            if (_humanSide == Side.Corp && ice != null && !ice.Rezzed)
            {
                var canRez = _game.Corp.Credits >= ice.Data.Cost;
                box.AddChild(UiTheme.Text("Активировать лёд, чтобы остановить хакера?", 9, UiTheme.Muted));
                box.AddChild(RailButton($"АКТИВИРОВАТЬ · {ice.Data.Cost}¤", () => RezIce(true),
                    canRez, UiTheme.Orange, canRez ? "" : "Недостаточно кредитов."));
                box.AddChild(RailButton("НЕ АКТИВИРОВАТЬ", () => RezIce(false), true, UiTheme.Dim));
            }
            else if (_humanSide == Side.Runner)
            {
                box.AddChild(UiTheme.Text(ice == null
                    ? "Льда нет. Продолжай — откроется доступ."
                    : "Подход к льду. Корпорация решает, активировать ли его.", 9, UiTheme.Muted));
                box.AddChild(RailButton("ПРОДОЛЖИТЬ ПОДХОД", ContinueApproach, true, UiTheme.Cyan));
                box.AddChild(RailButton("СБЕЖАТЬ", JackOut, true, UiTheme.Dim));
            }
        }
        else if (run.Stage == RunStage.Encounter && _humanSide == Side.Runner)
        {
            var abilities = _game.BreakerAbilities();
            box.AddChild(UiTheme.Text($"Сила взломщика: {run.Boost} · сила льда: {ice?.Data.Strength + (ice?.Advancements ?? 0)}",
                9, UiTheme.Muted));
            foreach (var ability in abilities)
            {
                var applicable = ability.IsBoost || ability.IceType == "ice" ||
                                 (ice != null && ability.IceType == _game.IceType(ice));
                var notBroken = ability.IsBoost || ice == null || run.Broken < _game.SubroutineCount(ice);
                var enabled = applicable && notBroken && _game.Runner.Credits >= ability.Cost;
                var reason = !applicable ? "Этот взломщик не подходит к данному льду."
                    : !notBroken ? "Все подпрограммы уже сломаны."
                    : _game.Runner.Credits < ability.Cost ? "Недостаточно кредитов." : "";
                box.AddChild(RailButton(ability.Label.ToUpperInvariant(), () => UseBreakerAbility(ability),
                    enabled, ability.IsBoost ? UiTheme.Cyan : UiTheme.Magenta, reason));
            }
            if (abilities.Count == 0)
                box.AddChild(UiTheme.Wrapped("Нет установленных взломщиков. Подпрограммы сработают.", 9, UiTheme.Red));
            box.AddChild(RailButton("ПРОДОЛЖИТЬ", ContinueRun, true, UiTheme.Cyan));
        }
        else if (_humanSide != Side.Runner)
        {
            box.AddChild(UiTheme.Wrapped("Хакер проходит взлом. Решение за ним.", 9, UiTheme.Dim));
        }
        return panel;
    }

    private Control BuildInspectorPanel()
    {
        var card = SelectedCard()!;
        var panel = UiTheme.Glass(UiTheme.Cyan, new Color(UiTheme.Cyan, 0.26f), 12);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        panel.AddChild(UiTheme.Padded(box, 11, 8, 11, 9));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 6);
        box.AddChild(head);
        head.AddChild(UiTheme.Overline("ИНСПЕКТОР", UiTheme.Cyan));
        head.AddChild(UiTheme.HSpacer());
        head.AddChild(UiTheme.MiniButton("×", () => SelectCard(card.Uid), UiTheme.Dim, true, "Снять выбор"));

        var visible = IsVisibleToHuman(card);
        var previewCenter = new CenterContainer();
        box.AddChild(previewCenter);
        previewCenter.AddChild(CardWidget.Build(card, !visible, false, 172, 216, true));

        var title = UiTheme.Text(visible ? card.Data.DisplayName : "Скрытая карта",
            12, visible ? UiTheme.Ink : UiTheme.Dim, true, HorizontalAlignment.Center);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(title);

        var chips = new HFlowContainer();
        chips.AddThemeConstantOverride("h_separation", 4);
        chips.AddThemeConstantOverride("v_separation", 4);
        box.AddChild(chips);
        if (visible)
        {
            chips.AddChild(UiTheme.Chip(UiTheme.TypeLabel(card.Data.Type), UiTheme.TypeColor(card.Data), 8));
            chips.AddChild(UiTheme.Chip(UiTheme.FactionName(card.Data.Faction),
                UiTheme.FactionColor(card.Data), 8));
            if (card.Data.Type == "ICE")
                chips.AddChild(UiTheme.Chip("СИЛА " + card.Data.Strength, UiTheme.Cyan, 8));
            if (card.Data.IsAgenda)
                chips.AddChild(UiTheme.Chip(card.Data.AgendaPoints + " AP", UiTheme.Purple, 8));
            if (card.Data.Type == "Program")
                chips.AddChild(UiTheme.Chip("MU " + card.Data.MemoryUnits, UiTheme.Green, 8));
        }
        chips.AddChild(UiTheme.Chip(CardLocation(card), UiTheme.Dim, 8));
        if (card.Advancements > 0)
            chips.AddChild(UiTheme.Chip("◆ " + card.Advancements, UiTheme.Purple, 8, true));
        if (card.Rezzed)
            chips.AddChild(UiTheme.Chip("АКТИВИРОВАНА", UiTheme.Green, 8, true));

        var actions = new VBoxContainer();
        actions.AddThemeConstantOverride("separation", 4);
        box.AddChild(actions);
        AddCardActions(actions, card);
        return panel;
    }

    private void AddCardActions(VBoxContainer actions, CardInstance card)
    {
        var visible = IsVisibleToHuman(card);
        if (!visible)
        {
            actions.AddChild(UiTheme.Wrapped("Содержимое скрыто. Корпорация может активировать карту во время взлома.",
                9, UiTheme.Dim));
            return;
        }

        var player = _game.S.Player(_humanSide);
        var inHand = HumanHand.Contains(card);
        var type = card.Data.Type;
        var installable = _humanSide == Side.Runner
            ? type is "Program" or "Hardware" or "Resource"
            : type is "Agenda" or "Asset" or "Upgrade" or "ICE";

        if (inHand)
        {
            if (type is "Event" or "Operation")
            {
                var canPlay = MyTurn && player.Clicks > 0 && player.Credits >= card.Data.Cost;
                actions.AddChild(RailButton($"СЫГРАТЬ · {card.Data.Cost}¤", PlaySelected, canPlay,
                    UiTheme.Gold, PlayReason(card.Data.Cost, player)));
            }
            else if (installable)
            {
                var canInstall = MyTurn && player.Clicks > 0 && player.Credits >= card.Data.Cost;
                if (_humanSide == Side.Runner &&
                    _game.Runner.MemoryUsed + card.Data.MemoryUnits > _game.Runner.MemoryLimit)
                    canInstall = false;
                actions.AddChild(RailButton(
                    $"УСТАНОВИТЬ · {card.Data.Cost}¤", InstallSelected, canInstall,
                    UiTheme.Green, InstallReason(card, player)));
                if (_choosingServerForInstall)
                    actions.AddChild(RailButton("ОТМЕНА УСТАНОВКИ", CancelInstall, true, UiTheme.Dim));
            }
            else
            {
                actions.AddChild(UiTheme.Wrapped("Эта карта не разыгрывается из руки.", 9, UiTheme.Dim));
            }
            return;
        }

        if (_game.Runner.Installed.Contains(card))
        {
            if (card.Data.Code is "01044" or "01053")
            {
                actions.AddChild(RailButton("СПОСОБНОСТЬ · 1 КЛИК", UseAbilitySelected,
                    MyTurn && player.Clicks > 0, UiTheme.Green,
                    MyTurn ? "" : "Сейчас не ваш ход."));
            }
            else
            {
                actions.AddChild(UiTheme.Wrapped("Карта в риге. Её способности срабатывают автоматически.",
                    9, UiTheme.Dim));
            }
            return;
        }

        var inServer = _game.Corp.Servers.Any(s => s.Ice.Contains(card) || s.Root.Contains(card));
        if (inServer && _humanSide == Side.Corp)
        {
            if (_game.CanAdvance(card) && _game.Corp.Servers.Any(s => s.IsRemote && s.Root.Contains(card)))
            {
                actions.AddChild(RailButton("ПРОДВИНУТЬ · 1¤", AdvanceSelected,
                    MyTurn && player.Clicks > 0 && player.Credits >= 1, UiTheme.Purple,
                    AdvanceReason(player)));
            }
            if (!card.Rezzed)
            {
                actions.AddChild(RailButton($"АКТИВИРОВАТЬ · {card.Data.Cost}¤", RezSelected,
                    MyTurn && player.Clicks > 0 && player.Credits >= card.Data.Cost, UiTheme.Orange,
                    RezReason(card, player)));
            }
            if (card.Data.Code == "01108" && card.Rezzed)
            {
                actions.AddChild(RailButton("СПОСОБНОСТЬ · 1 КЛИК", UseAbilitySelected,
                    MyTurn && player.Clicks > 0, UiTheme.Gold,
                    MyTurn ? "" : "Сейчас не ваш ход."));
            }
            return;
        }

        if (_game.Corp.Scored.Contains(card) || _game.Runner.Scored.Contains(card))
            actions.AddChild(UiTheme.Text("Засчитанная агенда: " + card.Data.AgendaPoints + " очка.",
                9, UiTheme.Purple));
        else if (_game.Corp.Discard.Contains(card) || _game.Runner.Discard.Contains(card))
            actions.AddChild(UiTheme.Text("Карта в сбросе.", 9, UiTheme.Dim));
        else if (card.Data.IsIdentity)
            actions.AddChild(UiTheme.Wrapped(UiTheme.Plain(card.Data.TextRu), 9, UiTheme.Muted));
    }

    private string PlayReason(int cost, PlayerState player)
    {
        if (!MyTurn) return "Сейчас не ваш ход.";
        if (player.Clicks <= 0) return "Нет кликов.";
        if (player.Credits < cost) return "Недостаточно кредитов.";
        return "";
    }

    private string InstallReason(CardInstance card, PlayerState player)
    {
        if (!MyTurn) return "Сейчас не ваш ход.";
        if (player.Clicks <= 0) return "Нет кликов.";
        if (player.Credits < card.Data.Cost) return "Недостаточно кредитов.";
        if (_humanSide == Side.Runner &&
            _game.Runner.MemoryUsed + card.Data.MemoryUnits > _game.Runner.MemoryLimit)
            return "Недостаточно памяти (MU).";
        return "";
    }

    private string AdvanceReason(PlayerState player)
    {
        if (!MyTurn) return "Сейчас не ваш ход.";
        if (player.Clicks <= 0) return "Нет кликов.";
        if (player.Credits < 1) return "Нужен 1 кредит.";
        return "";
    }

    private string RezReason(CardInstance card, PlayerState player)
    {
        if (!MyTurn) return "Сейчас не ваш ход.";
        if (player.Clicks <= 0) return "Нет кликов.";
        if (player.Credits < card.Data.Cost) return "Недостаточно кредитов.";
        return "";
    }

    private Control BuildBaseActionsPanel()
    {
        var panel = UiTheme.Glass(UiTheme.Cyan, new Color(UiTheme.Cyan, 0.20f), 12);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        panel.AddChild(UiTheme.Padded(box, 11, 8, 11, 9));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 6);
        box.AddChild(head);
        head.AddChild(UiTheme.Overline("ДЕЙСТВИЯ", UiTheme.Cyan));
        head.AddChild(UiTheme.HSpacer());
        head.AddChild(UiTheme.Chip($"⏱ {_game.S.Player(_humanSide).Clicks}", UiTheme.Cyan, 8, true));

        var reason = MyTurn ? "" : "Сейчас не твой ход.";
        box.AddChild(UiTheme.ActionButton("¤", "КРЕДИТ", "+1 кредит · 1 клик", UiTheme.Gold,
            () => Action(() => _game.GainCredit(_humanSide)), MyTurn, reason));
        box.AddChild(UiTheme.ActionButton("+", "ДОБОР", "взять карту · 1 клик", UiTheme.Cyan,
            () => Action(() => _game.Draw(_humanSide)), MyTurn, reason));
        box.AddChild(UiTheme.ActionButton("■", "КОНЕЦ ХОДА", "передать ход · бесплатно", UiTheme.Magenta,
            EndTurn, MyTurn, reason));

        if (MyTurn && _humanSide == Side.Corp && !_choosingServerForInstall)
            box.AddChild(UiTheme.Text("Выбери карту в руке и нажми «Установить».",
                8, UiTheme.Dim));
        if (MyTurn && _humanSide == Side.Runner && _game.S.Run == null)
            box.AddChild(UiTheme.Text("Выбери сервер и нажми «Взлом» на его панели.",
                8, UiTheme.Dim));
        return panel;
    }

    private Control BuildLogPeek()
    {
        var panel = UiTheme.Panel(new Color(0.025f, 0.045f, 0.070f, 0.82f),
            new Color(UiTheme.Line, 0.55f), 10, 1, 4);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 3);
        panel.AddChild(UiTheme.Padded(box, 10, 6, 10, 8));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 6);
        box.AddChild(head);
        head.AddChild(UiTheme.Overline("ЖУРНАЛ", UiTheme.Dim));
        head.AddChild(UiTheme.HSpacer());
        head.AddChild(UiTheme.MiniButton("ВСЁ", ShowLogModal, UiTheme.Dim));

        var lines = _game.S.Log.Skip(Math.Max(0, _game.S.Log.Count - 6)).ToList();
        if (lines.Count == 0)
            box.AddChild(UiTheme.Text("Событий пока нет.", 8, UiTheme.Dim));
        foreach (var line in lines)
        {
            var color = line.StartsWith("!") ? UiTheme.Red
                : line.StartsWith("===") ? UiTheme.Gold
                : line.Contains("Хакер") ? new Color(UiTheme.Green, 0.85f)
                : line.Contains("Корпорация") ? new Color(UiTheme.Orange, 0.85f)
                : UiTheme.Muted;
            var text = line.Length > 96 ? line[..93] + "…" : line;
            box.AddChild(UiTheme.Wrapped(text, 8, color));
        }
        return panel;
    }

    // ---------------------------------------------------------------- helpers

    private static Button RailButton(string text, Action action, bool enabled, Color tint,
        string disabledReason = "")
    {
        var button = UiTheme.Button(text, action, new Color(tint, 0.20f), 10);
        button.CustomMinimumSize = new Vector2(0, 33);
        button.Disabled = !enabled;
        if (!string.IsNullOrWhiteSpace(disabledReason)) button.TooltipText = disabledReason;
        return button;
    }

    private static Control RigSlot(string title, string hint, Color color)
    {
        var panel = UiTheme.Panel(new Color(1, 1, 1, 0.016f), new Color(color, 0.13f), 8, 1, 0);
        panel.CustomMinimumSize = new Vector2(176, 66);
        panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var box = new VBoxContainer();
        box.Alignment = BoxContainer.AlignmentMode.Center;
        panel.AddChild(UiTheme.Padded(box, 12, 7, 12, 7));
        box.AddChild(UiTheme.Text(title, 9, new Color(color, 0.75f), true));
        box.AddChild(UiTheme.Text(hint, 8, UiTheme.Dim));
        return panel;
    }

    private static string ServerDisplayName(Server server) => server.Name switch
    {
        "HQ" => "HQ · ШТАБ",
        "R&D" => "R&D · НИОКР",
        "Archives" => "АРХИВ",
        _ => "REMOTE " + server.Name.Replace("Remote ", "", StringComparison.Ordinal)
    };

    private Control BuildRulesContent()
    {
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 7);
        content.AddChild(UiTheme.Text("ЦЕЛЬ", 12, UiTheme.Cyan, true));
        content.AddChild(UiTheme.Rich(
            "Хакер крадёт агенды из серверов корпорации и набирает [b]7 очков[/b]. " +
            "Корпорация засчитывает свои агенды и набирает [b]6 очков[/b].", 11, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider());
        content.AddChild(UiTheme.Text("ХОД И КЛИКИ", 12, UiTheme.Cyan, true));
        content.AddChild(UiTheme.Rich(
            "У каждого игрока [b]4 клика[/b] за ход.\n" +
            "• [b]Кредит[/b] — 1 клик, +1 ¤.\n" +
            "• [b]Добор[/b] — 1 клик, взять карту.\n" +
            "• [b]Установка[/b] — 1 клик, стоимость карты в ¤.\n" +
            "• [b]Взлом[/b] — 1 клик.\n" +
            "• [b]Способность[/b] — 1 клик, если указано на карте.\n" +
            "• Конец хода — бесплатно, но лишние карты сбрасываются до лимита руки.", 11, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider());
        content.AddChild(UiTheme.Text("ВЗЛОМ", 12, UiTheme.Cyan, true));
        content.AddChild(UiTheme.Rich(
            "[b]Подход → Встреча → Доступ.[/b]\n" +
            "Хакер идёт от внешнего льда к внутреннему. Корпорация решает, активировать ли лёд.\n" +
            "На встрече хакер усиливает взломщика и ломает подпрограммы. Если подпрограммы не сломаны, " +
            "они срабатывают. После льда хакер получает доступ к серверу.", 11, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider());
        content.AddChild(UiTheme.Text("ЛЁД И ВЗЛОМЩИКИ", 12, UiTheme.Cyan, true));
        content.AddChild(UiTheme.Rich(
            "У льда есть [b]сила[/b] и тип: barrier, code gate, sentry. Взломщик ломает подпрограммы, " +
            "если его сила не ниже силы льда. Кнопка «Усилить» повышает силу взломщика на встрече.\n" +
            "Неподходящий взломщик не может сломать лёд другого типа.", 11, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider());
        content.AddChild(UiTheme.Text("АГЕНДЫ", 12, UiTheme.Cyan, true));
        content.AddChild(UiTheme.Rich(
            "Корпорация устанавливает агенду в удалённый сервер и тратит клики на [b]продвижение[/b] (1 ¤ + 1 клик). " +
            "Когда маркеров достаточно, агенда засчитывается. Хакер крадёт агенду при доступе к серверу.", 11, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider());
        content.AddChild(UiTheme.Text("УРОН, ТЭГИ, ПАМЯТЬ", 12, UiTheme.Cyan, true));
        content.AddChild(UiTheme.Rich(
            "Урон сбрасывает карты из руки. Если урон превышает руку — хакер погибает (flatline).\n" +
            "Тэги позволяют корпорации играть карательные операции.\n" +
            "Программы занимают [b]MU[/b]; лимит памяти виден в риге.", 11, UiTheme.Muted));
        content.AddChild(UiTheme.HDivider());
        content.AddChild(UiTheme.Text("ОБОЗНАЧЕНИЯ", 12, UiTheme.Cyan, true));
        var tokens = new HFlowContainer();
        tokens.AddThemeConstantOverride("h_separation", 6);
        tokens.AddThemeConstantOverride("v_separation", 6);
        tokens.AddChild(UiTheme.Chip("¤ кредит", UiTheme.Gold, 9));
        tokens.AddChild(UiTheme.Chip("⏱ клик", UiTheme.Cyan, 9));
        tokens.AddChild(UiTheme.Chip("◆ подпрограмма", UiTheme.Magenta, 9));
        tokens.AddChild(UiTheme.Chip("🗑 утилизация", UiTheme.Orange, 9));
        tokens.AddChild(UiTheme.Chip("MU память", UiTheme.Green, 9));
        tokens.AddChild(UiTheme.Chip("AP очки агенды", UiTheme.Purple, 9));
        content.AddChild(tokens);
        return content;
    }

    private Control BuildLogContent()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        box.AddChild(UiTheme.Text($"Событий: {_game.S.Log.Count} · ход {_game.S.Turn}", 9, UiTheme.Dim));

        var rich = new RichTextLabel
        {
            BbcodeEnabled = true,
            ScrollActive = true,
            FitContent = false,
            ScrollFollowing = true,
            SelectionEnabled = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        rich.AddThemeFontOverride("normal_font", UiTheme.Font);
        rich.AddThemeFontOverride("bold_font", UiTheme.FontBold);
        rich.AddThemeFontSizeOverride("normal_font_size", 11);
        rich.AddThemeFontSizeOverride("bold_font_size", 11);
        rich.AddThemeColorOverride("default_color", UiTheme.Muted);
        var sb = new StringBuilder();
        foreach (var line in _game.S.Log.Skip(Math.Max(0, _game.S.Log.Count - 160)))
        {
            var color = line.StartsWith("!") ? "#ff5d73"
                : line.StartsWith("===") ? "#ffd166"
                : line.Contains("Хакер") ? "#9fe8c9"
                : line.Contains("Корпорация") ? "#ffb48a"
                : "#8aa4c0";
            sb.Append("[color=").Append(color).Append(']').Append(UiTheme.Esc(line)).Append("[/color]\n");
        }
        rich.Text = sb.Length == 0 ? "Журнал пуст." : sb.ToString();
        box.AddChild(rich);
        return box;
    }
}
