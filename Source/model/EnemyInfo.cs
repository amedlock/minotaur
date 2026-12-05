#region

using Godot;

#endregion

namespace minotaur.Source.model;

public class EnemyInfo
{
  public Rect2I ImageRect;
  public int WarHp;
  public int MindHp;
  public int Armor;
  public int MinDepth;
  public string Name;
  // weapons by name, a mixed enemy has both, the others one
  public string WarWeapon;
  public string MagicWeapon;

  // colour index into the weapon's tiers
  public int WeaponTier;
  public EnemyType Type;
  public int MaxDepth;
  public Color Color;
  public int Power;
}