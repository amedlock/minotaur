using Godot;

namespace minotaur.Source.model;

// one damage rule for player and enemy hits: power * K / (K + armor)
// armor never blocks everything and each point counts for less as armor grows
public static class DamageFormula
{
  // about the armor cap / 2.4, so both armors top out near 30% taken
  public const float WarArmorConstant = 50f;
  public const float MindArmorConstant = 25f;

  // +/- share of the weapon rating on each hit
  public const float Spread = 0.10f;

  // a hit from weapon against armor of the weapon's kind, scale is the difficulty multiplier
  public static int Hit(ItemInfo weapon, int armor, float scale = 1f)
  {
    float k = weapon.IsMagic ? MindArmorConstant : WarArmorConstant;
    float power = weapon.Stat1 * scale * (float)GD.RandRange(1 - Spread, 1 + Spread);
    return Mathf.Max(Mathf.RoundToInt(power * k / (k + armor)), 1);
  }

  // enemy damage multiplier for skill 1..4, the manual's "vulnerability"
  public static float SkillScale(int skill) => skill switch
  {
    1 => 0.25f,
    2 => 0.5f,
    3 => 0.75f,
    _ => 1f
  };
}
