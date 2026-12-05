- CRLF is ok in this project

## Game data notes

- Stats follow `Tarmin-Cheat-Sheet-by-llabnip.pdf`; `tarmin.faq.txt` fills in what it does not cover
- `data/game_info.json` weapons may set `"icon"` to use another icon than their name
- `armor` and `rings` entries are `[war, spiritual]` pairs per colour, loaded into `Stat1` / `Stat2`
- Armor and rings are worn in `ArmorSlot`s (helmet, breastplate, hauberk, gloves by item name; both shield sizes share `Shield`, which is the left hand; both ring sizes share `Ring`). A pickup always leaves the floor and replaces the worn piece only if it is better: war rating for armor and shields, spiritual rating for rings
- Enemies list `war_weapon` and/or `magic_weapon` and `weapon_tiers` (weapon colour index for each of the three colour variants); mixed enemies pick by level type, at random on mixed levels. The minotaur is `enemies.special`, loaded as `GameDb.Minotaur`, and drops the treasure when killed
- One key slot (`PlayerData.Key`) keeps the best key (a lesser one is discarded); locked containers check it
- The left hand only holds a shield; pack slots swap with the right hand
- `PlayerData.WarArmor` / `MindArmor` are worked out from worn pieces, never stored; 2–3 pieces (not the ring) add +1 spiritual, 4 or more add +2
- Food pickups give `amount`..`amount_max` units; resting spends units at 5 war and 2 spiritual points each
