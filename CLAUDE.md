- CRLF is ok in this project

## Game data notes

- `data/game_info.json` weapons may set `"icon"` to reuse another weapon's icon (e.g. `large_spear` uses `spear`)
- Armor items are worn in `ArmorSlot`s (helmet, breastplate, amulet, ring), picked by item name; a pickup replaces the worn piece only if its rating is higher
- Shields are `ItemType.Shield`, held like weapons, and add war armor only in the left hand
- `PlayerData.WarArmor` / `MindArmor` are worked out from worn armor and the left hand, never stored
