- CRLF is ok in this project

## Game data notes

- Stats follow `Tarmin-Cheat-Sheet-by-llabnip.pdf`; `tarmin.faq.txt` fills in what it does not cover
- `data/game_info.json` weapons may set `"icon"` to use another icon than their name, and `"min_level"` (default 1) for the depth of their first colour; each later colour comes 2 levels deeper
- `armor` and `rings` entries are `[war, spiritual]` pairs per colour, loaded into `Stat1` / `Stat2`; `armor_min_level` gives a piece's first depth by name (default 1, rings start at 2 and 3), each later colour 2 levels deeper
- Armor and rings are worn in `ArmorSlot`s (helmet, breastplate, hauberk, gloves by item name; both shield sizes share `Shield`, which is the left hand; both ring sizes share `Ring`). A pickup always leaves the floor and replaces the worn piece only if it is better: war rating for armor and shields, spiritual rating for rings
- Enemies list `war_weapon` and/or `magic_weapon` and `weapon_tiers` (weapon colour index for each of the three colour variants); mixed enemies pick by level type, at random on mixed levels. Each colour variant scales the JSON base HP ×1 / ×1.6 / ×2.5 and adds 0 / 3 / 6 armor (`GameDb.EnemyColorHp` / `EnemyColorArmor`), and each placed enemy varies ±15% HP. The minotaur is `enemies.special`, loaded as `GameDb.Minotaur`, and drops the treasure when killed; its `weapon_tiers` are per skill 1..4 (`GameDb.MinotaurTiers`)
- One key slot (`PlayerData.Key`) keeps the best key (a lesser one is discarded); locked containers (box, pack, chest: `"needs_key": true`) check it. The `keys` JSON values are the depth each colour first appears, for keys and for containers of that colour alike
- The left hand only holds a shield; pack slots swap with the right hand
- `PlayerData.WarArmor` / `MindArmor` are worked out from worn pieces, never stored; 2–3 pieces (not the ring) add +1 spiritual, 4 or more add +2
- Food pickups give `amount`..`amount_max` units; resting spends units at 5 war and 2 spiritual points each
- Experience: damage taken after armor (not overkill) plus 25% of a killed enemy's HP, war and mind kept apart; resting needs at least 1 food (none: no healing or growth); it heals with food, then each +1 max costs `ceil(max / 5)` exp, leftover kept (`PlayerData`)
- Damage is `DamageFormula.Hit`: weapon power * K / (K + armor), K = 50 for war weapons and 25 for magic, ±10% spread, at least 1; enemy hits are scaled by skill (×0.25 / 0.5 / 0.75 / 1, the manual's vulnerability)
