- CRLF is ok in this project

## Game data notes

- Stats follow `Tarmin-Cheat-Sheet-by-llabnip.pdf`; `tarmin.faq.txt` fills in what it does not cover
- `data/game_info.json` weapons may set `"icon"` to use another icon than their name
- `armor` and `rings` entries are `[war, spiritual]` pairs per colour, loaded into `Stat1` / `Stat2`
- Armor and rings are worn in `ArmorSlot`s (helmet, breastplate, hauberk, gloves by item name; both ring sizes share `Ring`). A pickup replaces the worn piece only if it is better: war rating for armor, spiritual rating for rings
- Shields are `ItemType.Shield`, held like weapons, and protect only in the left hand
- `PlayerData.WarArmor` / `MindArmor` are worked out from worn pieces and the left-hand shield, never stored; 2–3 armor pieces add +1 spiritual, 4 or more add +2
