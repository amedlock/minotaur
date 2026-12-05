#region

using System;
using System.Collections.Generic;
using Godot;

#endregion

namespace minotaur.Source.model;

public partial class GameModel : Node
{
  public GameDb GameDb { get; private set; }

  internal LevelRandomizer Randomizer;

  // current dungeon level, the first level is depth 1
  public int Depth = 1;
  public int Skill = 1;

  // the player has moved or turned
  public event Action PlayerMoved;

  // the grid has been rebuilt for a level
  public event Action LevelChanged;

  // the item in a cell has changed during play
  public event Action<Vector2I> ItemChanged;

  // the enemy in a cell has been removed during play
  public event Action<Vector2I> EnemyKilled;

  // player location
  private Vector2I _playerCoord;
  private Direction _facing = Direction.East;

  public int PlayerX => _playerCoord.X;
  public int PlayerY => _playerCoord.Y;

  public Direction Facing
  {
    get => _facing;
    set
    {
      if (_facing == value) return;
      _facing = value;
      PlayerMoved?.Invoke();
    }
  }

  public LevelInfo CurrentLevel => LevelAt(Depth);

  public MazeCell CurrentCell => Grid.Cell(PlayerX, PlayerY);

  public MazeCell CellAhead => Grid.Cell(PlayerCoord, Facing);

  public MazeCell CellBehind => Grid.Cell(PlayerCoord, Facing.Opposite());

  public List<LevelInfo> Levels = new();

  public DungeonGrid Grid { get; private set; }

  public PlayerData PlayerData { get; private set; }

  // which screen is up
  public GameMode GameMode { get; set; } = GameMode.Menu;

  // what the player is doing while in the dungeon
  public PlayerState PlayerState { get; set; }

  public bool OverExit => ItemAtFeet is { Use: "exit" };

  public ItemInfo ItemAtFeet
  {
    get => CurrentCell.ItemInfo;
    set => SetItem(PlayerCoord, value);
  }

  public Vector2I PlayerCoord
  {
    get => _playerCoord;
    set
    {
      if (_playerCoord == value) return;
      _playerCoord = value;
      PlayerMoved?.Invoke();
    }
  }

  public void SetItem(Vector2I coord, ItemInfo item)
  {
    var cell = Grid.Cell(coord);
    if (cell == null || cell.ItemInfo == item) return;
    cell.ItemInfo = item;
    ItemChanged?.Invoke(coord);
  }

  // the minotaur leaves the treasure behind
  public void KillEnemy(MazeCell cell)
  {
    if (cell?.Enemy == null) return;
    var info = cell.Enemy.Info;
    cell.Enemy = null;
    EnemyKilled?.Invoke(cell.Coord);
    if (info == GameDb.Minotaur) SetItem(cell.Coord, GameDb.FindItem("treasure"));
  }

  // Levels is indexed from 0, depth starts at 1
  private LevelInfo LevelAt(int depth)
  {
    return depth >= 1 && depth <= Levels.Count ? Levels[depth - 1] : null;
  }

  public override void _Ready()
  {
    PlayerData = new PlayerData();
    GameDb = new GameDb();
    Grid = new DungeonGrid(GridGeometry.GridWidth, GridGeometry.GridHeight);
    Randomizer = new LevelRandomizer(Grid, GameDb);
  }


  // generate levelInfo for the dungeon using the skill and seed
  public void Init(int skill, uint seed)
  {
    var rng = new RandomNumberGenerator();
    rng.Seed = seed;

    Levels.Clear();
    foreach (int index in GD.Range(100))
    {
      var levelType = rng.RandWeighted([40f, 40f, 20f]) switch
      {
        0 => LevelType.War,
        1 => LevelType.Magic,
        _ => LevelType.Both
      };
      uint seedNum = rng.Randi();
      var levelInfo = new LevelInfo(skill, index + 1, seedNum, levelType);
      Levels.Add(levelInfo);
    }

    Skill = skill;
    _facing = Direction.East;
    PlayerData.Gold = 0;
    PlayerData.WarExp = 0;
    PlayerData.MagicExp = 0;
    PlayerData.Food = 10 - skill;
    PlayerData.Arrows = 9 - skill;
    PlayerData.Resurrected = false;
    PlayerData.ClearSlots();

    PlayerData.RightHand = GameDb.FindItem("bow");
    PlayerData.LeftHand = null;
    switch (skill)
    {
      case 1:
        PlayerData.Health = 18;
        PlayerData.Mind = 9;
        PlayerData.LeftHand = GameDb.FindItem("small_shield");
        break;
      case 2:
        PlayerData.Health = 16;
        PlayerData.Mind = 8;
        break;
      case 3:
        PlayerData.Health = 14;
        PlayerData.Mind = 7;
        break;
      case 4:
        PlayerData.Health = 12;
        PlayerData.Mind = 6;
        break;
      default:
        throw new Exception("Invalid skill: " + skill);
    }

    PlayerData.MindMax = PlayerData.Mind;
    PlayerData.HealthMax = PlayerData.Health;
  }

  public void CreateLevel(int depth)
  {
    if (depth < 1 || depth > Levels.Count)
    {
      throw new ArgumentException("Invalid depth");
    }

    Depth = depth;
    var levelInfo = LevelAt(depth);
    Randomizer.BuildLevel(levelInfo);
    LevelChanged?.Invoke();
  }


  // the gate in the player's cell leads to another dungeon of the gate's type at the same depth
  public bool EnterGate()
  {
    var levelType = CurrentCell.Gate switch
    {
      GateType.War => LevelType.War,
      GateType.Magic => LevelType.Magic,
      GateType.Both => LevelType.Both,
      _ => LevelType.None
    };
    if (levelType == LevelType.None) return false;

    PlayerData.ExchangeHp(CurrentCell.Gate);
    LoadGateLevel(levelType);
    return true;
  }

  // replaces the current level with a new one of the given type, the player stays where they are
  public void LoadGateLevel(LevelType levelType)
  {
    // a new seed each time, so going through gates never returns to an earlier layout
    uint seed = CurrentLevel.SeedNumber * 1664525 + 1013904223;
    var levelInfo = new LevelInfo(Skill, Depth, seed, levelType) { UsedGate = true };
    Levels[Depth - 1] = levelInfo;
    Randomizer.BuildLevel(levelInfo);
    LevelChanged?.Invoke();
  }

  // vary amount by +/- percent
  private int VaryAmount(int amount, int percent)
  {
    float variance = amount * (percent / 100f);
    return Mathf.RoundToInt(amount - variance + (float)GD.RandRange(0, 2 * variance));
  }

  // TEMP: scales enemy damage down for playtesting until the stats rework,
  // the mirror of the x4 on player damage in EnemyState.Damage
  private const int EnemyDamageDivisor = 4;

  // armor blocks that percent of the damage
  private int ApplyArmor(int damage, int armor)
  {
    var prot = (int)(damage * armor / 100f);
    if (prot == 0) return damage;
    prot = VaryAmount(prot, 15);
    return Mathf.Max(damage - prot, 1);
  }


  public void DamagePlayer(ItemInfo item)
  {
    int maxDamage = Mathf.Max(item.Stat1 / EnemyDamageDivisor, 1);
    int damage = Skill switch
    {
      1 => VaryAmount(maxDamage, 5),
      2 => VaryAmount(maxDamage, 10),
      3 => VaryAmount(maxDamage, 15),
      _ => VaryAmount(maxDamage, 20)
    };
    int warAmount = ApplyArmor(damage, PlayerData.WarArmor);
    int mindAmount = ApplyArmor(damage, PlayerData.MindArmor);
    if (item.IsWar) PlayerData.Health = Mathf.Clamp(PlayerData.Health - warAmount, 0, PlayerData.HealthMax);

    if (item.IsMagic) PlayerData.Mind = Mathf.Clamp(PlayerData.Mind - mindAmount, 0, PlayerData.MindMax);
  }

  public void NextLevel()
  {
    if (Depth >= Levels.Count)
    {
      return;
    }

    Depth++;
    Randomizer.BuildLevel(LevelAt(Depth));
    _playerCoord = Vector2I.Zero;
    _facing = Direction.East;
    LevelChanged?.Invoke();
  }

  public ItemInfo ChooseTreasure(ItemInfo container)
  {
    return GameDb.FindItem("coins");
  }

  // the weapon for the enemy's next shot: a mixed enemy uses the one that suits the level,
  // and picks at random on a mixed level
  public ItemInfo FindWeapon(EnemyInfo enemyInfo)
  {
    var useWar = CurrentLevel.LevelType switch
    {
      LevelType.War => true,
      LevelType.Magic => false,
      _ => GD.Randi() % 2 == 0
    };
    var name = useWar ? enemyInfo.WarWeapon ?? enemyInfo.MagicWeapon : enemyInfo.MagicWeapon ?? enemyInfo.WarWeapon;
    return GameDb.FindWeapon(name, enemyInfo.WeaponTier);
  }

  // food restores this many points each, fewer on harder skills
  private float PointsPerFood => Skill switch
  {
    1 or 2 => 2f,
    3 => 1f,
    _ => 0.5f
  };

  // heals missing health then mind, spending whole food units; false if nothing could be healed
  public bool Rest()
  {
    var p = PlayerData;
    int missing = p.HealthMax - p.Health + p.MindMax - p.Mind;
    int healed = Mathf.Min(missing, Mathf.FloorToInt(p.Food * PointsPerFood));
    if (healed <= 0) return false;

    p.Food -= Mathf.CeilToInt(healed / PointsPerFood);
    int toHealth = Mathf.Min(healed, p.HealthMax - p.Health);
    p.Health += toHealth;
    p.Mind += healed - toHealth;
    return true;
  }
}