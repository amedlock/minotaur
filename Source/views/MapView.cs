#region

using Godot;
using Godot.Collections;
using minotaur.Source.model;

#endregion

namespace minotaur.Source.views;

public partial class MapView : Node2D
{
  private static readonly Rect2 EmptyTile = MapTile(3, 0);
  private static readonly Rect2 ArrowTile = MapTile(3, 2);
  private static readonly Rect2 TombstoneTile = MapTile(1, 3);

  // joins the walls of the cells above and to the right at an open cell's top-right corner
  private static readonly Rect2 CornerTile = MapTile(2, 2);

  // a cell draws only its north (top) and east (right) side, keyed (north, east)
  private static readonly System.Collections.Generic.Dictionary<(WallType, WallType), Rect2> WallTiles = new()
  {
    [(WallType.Empty, WallType.Empty)] = EmptyTile,
    [(WallType.Empty, WallType.Door)] = MapTile(2, 1),
    [(WallType.Empty, WallType.Wall)] = MapTile(2, 0),
    [(WallType.Wall, WallType.Empty)] = MapTile(0, 0),
    [(WallType.Wall, WallType.Wall)] = MapTile(1, 0),
    [(WallType.Wall, WallType.Door)] = MapTile(1, 2),
    [(WallType.Door, WallType.Empty)] = MapTile(0, 1),
    [(WallType.Door, WallType.Wall)] = MapTile(0, 2),
    [(WallType.Door, WallType.Door)] = MapTile(1, 1)
  };

  [Export] private GameModel _gameModel;

  private PlayerData _playerData;

  private PackedScene _gateIcon;

  private Dictionary<int, Sprite2D> _lookup = new();
  private PackedScene _mapCellPrefab;
  private Sprite2D _marker;
  private Node2D _other;
  private Node2D _walls;


  private DungeonGrid grid => _gameModel.Grid;

  private static Rect2 MapTile(int x, int y)
  {
    return new Rect2(x * 16, y * 16, 16, 16);
  }

  // converts grid coord to map position
  private static Vector2I TilePosition(int x, int y)
  {
    var xc = (int)(39.5f + x * 16);
    var yc = (int)(215.5f - y * 16);
    return new Vector2I(xc, yc);
  }

  private static int _index(int x, int y)
  {
    return x + y * 100;
  }


  public override void _Ready()
  {
    _playerData = _gameModel.PlayerData;
    _walls = GetNode("Walls") as Node2D;
    _other = GetNode("Other") as Node2D;
    _marker = GetNode("marker") as Sprite2D;
    _mapCellPrefab = ResourceLoader.Load<PackedScene>("res://data/map/map_cell.tscn");
    _gateIcon = ResourceLoader.Load<PackedScene>("res://data/map/gate_icon.tscn");

    foreach (var y in GD.Range(grid.Height))
    {
      foreach (var x in GD.Range(grid.Width))
      {
        var col = _mapCellPrefab.Instantiate() as Sprite2D;
        AddChild(col);
        col.Position = TilePosition(x, y);
        col.RegionRect = EmptyTile;
        col.ZIndex = 2;
        col.Name = $"map_{x}_{y}";
        _lookup[_index(x, y)] = col;
      }
    }
  }


  public override void _Process(double delta)
  {
    var loc = _gameModel.PlayerCoord;
    _marker.Visible = true;
    _marker.Position = TilePosition(loc.X, loc.Y);
    if (_playerData.IsDead)
    {
      _marker.Modulate = Colors.Gray;
      _marker.RegionRect = TombstoneTile;
      _marker.RotationDegrees = 0;
    }
    else
    {
      _marker.Modulate = Colors.Black;
      _marker.RegionRect = ArrowTile;
      _marker.RotationDegrees = Mathf.PosMod(360 - _gameModel.Facing.Degrees(), 360);
    }
  }


  public void ClearAll()
  {
    foreach (var n in _other.GetChildren())
    {
      _other.RemoveChild(n);
      n.QueueFree();
    }

    foreach (var n in _walls.GetChildren())
    {
      _walls.RemoveChild(n);
      n.QueueFree();
    }
  }

  // rebuilds the map layout, only called when level layout changes
  public void UpdateMap(LevelInfo levelInfo)
  {
    ClearAll();
    var label = (Label)FindChild("Label");
    label.Text = $"Level: {levelInfo.Depth}";

    foreach (var y in GD.Range(_gameModel.Grid.Height))
    {
      foreach (var x in GD.Range(_gameModel.Grid.Width))
      {
        var cell = grid.Cell(x, y);
        var spr = _lookup[_index(x, y)];
        spr.RegionRect = WallTiles[(cell.North, cell.East)];
        if (NeedsCorner(cell)) AddIcon(CornerTile, Colors.White, x, y);
        if (cell.Gate != GateType.None) AddGate(cell.Gate, x, y);
      }
    }
  }

  // an open corner where the cell above has an east side and the cell to the right a north side
  private bool NeedsCorner(MazeCell cell)
  {
    if (cell.North != WallType.Empty || cell.East != WallType.Empty) return false;
    var above = grid.Cell(cell.X, cell.Y + 1);
    var right = grid.Cell(cell.X + 1, cell.Y);
    return above is { East: not WallType.Empty } && right is { North: not WallType.Empty };
  }

  public void AddGate(GateType gate, int x, int y)
  {
    var color = gate switch
    {
      GateType.War => Colors.DarkGreen,
      GateType.Magic => Colors.DarkBlue,
      _ => Colors.Tan
    };
    AddIcon(null, color, x, y);
  }

  // a sprite over the cell from the map sheet, tile null keeps the prefab's (the gate)
  private void AddIcon(Rect2? tile, Color color, int x, int y)
  {
    var icon = (Sprite2D)_gateIcon.Instantiate();
    if (tile is { } rect) icon.RegionRect = rect;
    icon.Modulate = color;
    _other.AddChild(icon);
    icon.Position = TilePosition(x, y);
  }
}
