using Godot;

namespace minotaur.Source.model;

// a living enemy in the maze, EnemyInfo holds the stats it was created from
// hpScale varies one enemy's HP from the others of its kind
public class EnemyState(EnemyInfo info, float hpScale = 1f)
{
  public readonly EnemyInfo Info = info;

  public int Health = Mathf.Max(Mathf.RoundToInt(info.WarHp * hpScale), 1);
  public int Mind = Mathf.Max(Mathf.RoundToInt(info.MindHp * hpScale), 1);

  public bool IsDead => Health <= 0 || Mind <= 0;

  // war weapons hurt health, magic weapons hurt mind, both cut by armor
  public void Damage(ItemInfo item)
  {
    if (item == null) return;
    var dmg = DamageFormula.Hit(item, Info.Armor);
    if (item.IsMagic)
      Mind = Mathf.Max(Mind - dmg, 0);
    else
      Health = Mathf.Max(Health - dmg, 0);
  }
}
