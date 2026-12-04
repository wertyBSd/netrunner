# Android: Netrunner — Godot (чистый GDScript)

«Android: Netrunner» — фанатская карточная игра в стиле Hearthstone: понятный playmat и
процедурная графика. Проект в `game/new-game-project`, **Godot 4.7.2, чистый GDScript**
(без C# / .NET, импортируется на другие устройства и в web). Все карты на русском.

Данные карт генерируются из корневых `cards.json` + `cards/*.yaml` скриптом `build_game_data.py`.

## Режимы

- **Обучение** — 6 шагов: кредиты, установка, взлом, агенды, продвижение, кража.
- **Сюжет** — заглушка кампании с разблокировкой карт.
- **Свободная игра** — против AI за Хакера или Корпорацию; Kate "Mac" McCaffrey + Weyland Consortium, 45+45 карт.

## Playmat

- Верх: серверы корпорации (HQ, R&D, Archives, Remote N), левый левый ICE-лейн, root.
- Разделитель «firewall», зона хакера (риг), рука веером (FanLayout), правая панель действий (action rail).
- Run-панель: подход → встреча → доступ; взломщики, трейсы, тэги.

## UI-скрипты

- `scripts/Background.gd` — `NeonBackground` (`pulse`, `burst`).
- `scripts/UiTheme.gd` — палитра/стили (`box`, `panel`, `glass`, `action_button`, `chip`, `pips`, `bar`, `mini_button`, `ghost`, `rich`, `tokens`, `plain`, `esc`).
- `scripts/CardArt.gd`, `CardWidget.gd`, `CardStack.gd`, `FanLayout.gd`, `LogoMark.gd`.

## Правила

- 4 клика в ход; хакер +1 кредит и добор; лимит руки 5; MU для программ; influence.
- HQ, R&D, Archives, удалённые серверы; ICE, трейсы, тэги, net/meat damage, flatline.
- Победа: хакер 7, корпорация 6. Скрытая информация корпорации не раскрывается хакеру.

## Движок

- Ядро: `GameEngine`, `CardEffects`, `AiController`, `Tutorial`, `Progress`, `CardDb`, `CoreDecks`.
- UI: `Main`, `UiTheme`, `CardWidget`, `CardArt`, `CardStack`, `FanLayout`, `Background`.
- Smoke-тест: `selftest.flag` + `Godot_console.exe --headless --path game/new-game-project --quit-after 180`.
- Данные: `python build_game_data.py` → `data/cards.json`.
- Никакого C#/.NET: `project.godot` без `[dotnet]`, без `Netrunner.csproj`.
