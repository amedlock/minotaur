#region

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

#endregion

namespace minotaur.Source.model;

// named PlayerData to avoid confusion with Player Node
public class PlayerData
{
  // a number shown on the HUD has changed
  public event Action StatsChanged;

  // a hand or pack slot has changed
  public event Action InventoryChanged;

  private int _arrows;
  private int _food;
  private int _gold;
  private int _health;
  private int _healthMax;
  private int _mind;
  private int _mindMax;

  public const int HealthCap = 199;
  public const int MindCap = 99;
  public const int WarArmorCap = 119;
  public const int MindArmorCap = 52;

  private ItemInfo _rightHand;
  private ItemInfo _key;

  public int Arrows
  {
    get => _arrows;
    set => SetStat(ref _arrows, value);
  }

  public int Food
  {
    get => _food;
    set => SetStat(ref _food, value);
  }

  public int Gold
  {
    get => _gold;
    set => SetStat(ref _gold, value);
  }

  public int Health
  {
    get => _health;
    set => SetStat(ref _health, value);
  }

  public int HealthMax
  {
    get => _healthMax;
    set => SetStat(ref _healthMax, Mathf.Min(value, HealthCap));
  }

  public int Mind
  {
    get => _mind;
    set => SetStat(ref _mind, value);
  }

  public int MindMax
  {
    get => _mindMax;
    set => SetStat(ref _mindMax, Mathf.Min(value, MindCap));
  }

  // every worn piece, the left-hand shield included, has a war (Stat1) and a spiritual (Stat2) rating
  public int WarArmor => Mathf.Min(Protection().Sum(i => i.Stat1), WarArmorCap);

  public int MindArmor => Mathf.Min(Protection().Sum(i => i.Stat2) + SynergyBonus(), MindArmorCap);

  private IEnumerable<ItemInfo> Protection()
  {
    return _armor.Where(i => i != null);
  }

  // wearing several armor pieces (not the ring) adds spiritual protection
  private int SynergyBonus()
  {
    var pieces = Protection().Count(i => i.Slot != ArmorSlot.Ring);
    return pieces switch
    {
      >= 4 => 2,
      >= 2 => 1,
      _ => 0
    };
  }

  // armor is better for war protection, a ring for spiritual
  private static int Rating(ItemInfo item) => item.Slot == ArmorSlot.Ring ? item.Stat2 : item.Stat1;

  public int WarExp;
  public int MagicExp;

  public bool Resurrected;

  public bool IsDead => Health <= 0 || Mind <= 0;

  // the left hand only holds a shield
  public ItemInfo LeftHand => GetArmor(ArmorSlot.Shield);

  public ItemInfo RightHand
  {
    get => _rightHand;
    set => SetItem(ref _rightHand, value);
  }

  public bool NeedsRest;

  // the best key found, opens locked containers of its colour and below
  public ItemInfo Key
  {
    get => _key;
    private set => SetItem(ref _key, value);
  }

  // damage rating of the weapon in the right hand
  public int WarDamage => RightHand is { IsWar: true } ? RightHand.Stat1 : 0;
  public int MindDamage => RightHand is { IsMagic: true } ? RightHand.Stat1 : 0;

  private List<ItemInfo> _slots = [null, null, null, null, null, null, null, null, null];

  // worn armor by ArmorSlot
  private readonly ItemInfo[] _armor = new ItemInfo[System.Enum.GetValues<ArmorSlot>().Length];

  private void SetStat(ref int field, int value)
  {
    if (field == value) return;
    field = value;
    StatsChanged?.Invoke();
  }

  private void SetItem(ref ItemInfo field, ItemInfo value)
  {
    if (field == value) return;
    field = value;
    InventoryChanged?.Invoke();
  }

  public void ClearSlots()
  {
    foreach (var n in GD.Range(_slots.Count))
    {
      _slots[n] = null;
    }

    System.Array.Clear(_armor);
    _key = null;

    InventoryChanged?.Invoke();
  }

  public ItemInfo SetSlot(int slotNum, ItemInfo item)
  {
    if (_slots[slotNum - 1] == item) return item;
    _slots[slotNum - 1] = item;
    InventoryChanged?.Invoke();
    return item;
  }

  public ItemInfo GetSlot(int slotNum)
  {
    return _slots[slotNum - 1];
  }

  public ItemInfo GetArmor(ArmorSlot slot)
  {
    return _armor[(int)slot];
  }

  // wears the piece if it is better than the one in its slot, false if it was not
  public bool WearArmor(ItemInfo item)
  {
    if (item.Slot == ArmorSlot.None) return false;

    var worn = GetArmor(item.Slot);
    if (worn != null && Rating(worn) >= Rating(item)) return false;

    _armor[(int)item.Slot] = item;
    InventoryChanged?.Invoke();
    return true;
  }

  // keeps the key if it is better than the one held, false if it was not
  public bool TakeKey(ItemInfo key)
  {
    if (Key != null && Key.Stat1 >= key.Stat1) return false;
    Key = key;
    return true;
  }

  // a war gate halves mind and adds twice the loss to health, a magic gate halves health and adds
  // half the loss to mind. Only the maximum is raised, resting fills it
  public void ExchangeHp(GateType gate)
  {
    switch (gate)
    {
      case GateType.War:
      {
        int loss = MindMax / 2;
        MindMax -= loss;
        Mind = Mathf.Min(Mind, MindMax);
        HealthMax += loss * 2;
        return;
      }
      case GateType.Magic:
      {
        int loss = HealthMax / 2;
        HealthMax -= loss;
        Health = Mathf.Min(Health, HealthMax);
        MindMax += loss / 2;
        return;
      }
    }
  }

  // food restores this many war and spiritual points per unit when resting
  private const int FoodHealth = 5;
  private const int FoodMind = 2;

  // experience: each +1 to a max costs max / ExpCostDivisor (rounded up), a kill gives this share of its HP
  private const int ExpCostDivisor = 5;
  private const float KillExpShare = 0.25f;

  public bool IsHurt => Health < HealthMax || Mind < MindMax;

  // heals with food, then spends experience on max health and mind
  public void Rest()
  {
    Heal();
    while (HealthMax < HealthCap && WarExp >= ExpCost(HealthMax))
    {
      WarExp -= ExpCost(HealthMax);
      HealthMax += 1;
      Health += 1;
    }

    while (MindMax < MindCap && MagicExp >= ExpCost(MindMax))
    {
      MagicExp -= ExpCost(MindMax);
      MindMax += 1;
      Mind += 1;
    }
  }

  private static int ExpCost(int max) => Mathf.CeilToInt(max / (float)ExpCostDivisor);

  // spends the food needed to fill health and mind, up to the food held
  private void Heal()
  {
    int missingHealth = HealthMax - Health;
    int missingMind = MindMax - Mind;
    int needed = Mathf.Max(Mathf.CeilToInt(missingHealth / (float)FoodHealth),
      Mathf.CeilToInt(missingMind / (float)FoodMind));
    int units = Mathf.Min(needed, Food);
    if (units <= 0) return;

    Food -= units;
    Health += Mathf.Min(missingHealth, units * FoodHealth);
    Mind += Mathf.Min(missingMind, units * FoodMind);
  }

  // damage after armor; what is taken (not the overkill) becomes experience
  public void HurtHealth(int amount)
  {
    var taken = Mathf.Clamp(amount, 0, Health);
    Health -= taken;
    WarExp += taken;
  }

  public void HurtMind(int amount)
  {
    var taken = Mathf.Clamp(amount, 0, Mind);
    Mind -= taken;
    MagicExp += taken;
  }

  public void Killed(EnemyInfo enemy)
  {
    WarExp += Mathf.RoundToInt(enemy.WarHp * KillExpShare);
    MagicExp += Mathf.RoundToInt(enemy.MindHp * KillExpShare);
  }

  // use is what the special item gives, "arrows" or "food"
  public void AddSpecial(string use, int amount)
  {
    switch (use)
    {
      case "arrows":
        Arrows += amount;
        return;
      case "food":
        Food += amount;
        return;
    }
  }
}
