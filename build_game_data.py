#!/usr/bin/env python3
"""Build card data for the Godot game from cards.json + cards/*.yaml translations.

Usage: python build_game_data.py
Output: game/new-game-project/data/cards.json
"""

import json
import pathlib
import re
import yaml

ROOT = pathlib.Path(__file__).resolve().parent
OUTPUT = ROOT / "game" / "new-game-project" / "data" / "cards.json"

# The YAML cards use the same (number, title) pair as cards.json.
SET_PRIORITY = {"core": 0, "hap": 1, "cac": 2}


def clean_text(text):
    if not text or text == "нет":
        return ""
    text = text.replace("\r\n", "\n").replace("\r", "\n").strip()
    text = re.sub(r"<br\s*/?>", "\n", text, flags=re.I)
    text = re.sub(r"<sup>(.*?)</sup>", r"\1", text, flags=re.I)
    text = re.sub(r"<[^>]+>", "", text)
    return re.sub(r"\n{3,}", "\n\n", text)


def main():
    source = json.loads((ROOT / "cards.json").read_text(encoding="utf-8"))
    by_key = {}
    for card in source:
        if card.get("cyclenumber", 0) < 1:
            continue
        by_key.setdefault((card["number"], card["title"]), []).append(card)

    result = []
    for path in sorted((ROOT / "cards").rglob("*.yaml")):
        translated = yaml.safe_load(path.read_text(encoding="utf-8"))
        key = (int(path.name[:3]), translated["title"])
        variants = by_key.get(key)
        if not variants:
            print("No English card for", path.name)
            continue
        # Prefer the base set for duplicates/reprints.
        card = min(variants, key=lambda c: SET_PRIORITY.get(c["set_code"], 3))
        title_ru = translated.get("title_ru") or ""
        if title_ru == "нет" or not title_ru.strip():
            title_ru = card["title"]

        result.append({
            "code": card["code"],
            "title": card["title"],
            "title_ru": title_ru.strip(),
            "text_ru": clean_text(translated.get("text_ru", "")),
            "text_en": clean_text(card.get("text", "")),
            "side": card["side"],
            "faction": card["faction"],
            "type": card["type"],
            "subtype": card.get("subtype", ""),
            "cost": card.get("cost", 0),
            "strength": card.get("strength", 0),
            "trash": card.get("trash", -1),
            "agenda_points": card.get("agendapoints", 0),
            "advancement_cost": card.get("advancementcost", 0),
            "memory_units": card.get("memoryunits", 0),
            "influence": card.get("factioncost", 0),
            "uniqueness": bool(card.get("uniqueness", False)),
            "base_link": card.get("baselink", 0),
            "influence_limit": card.get("influencelimit", 0),
            "minimum_deck_size": card.get("minimumdecksize", 0),
            "quantity": card.get("quantity", 1),
            "set_code": card["set_code"],
            "set_name": card["setname"],
            "number": card["number"],
            "progress": translated.get("progress", 0),
        })

    result.sort(key=lambda c: (c["code"], c["title"]))
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(
        json.dumps(result, ensure_ascii=False, indent=1), encoding="utf-8"
    )
    print(f"Wrote {len(result)} cards to {OUTPUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
