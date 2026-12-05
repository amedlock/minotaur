#region

using System;
using System.Collections.Generic;
using Godot;
using minotaur.Source.control;
using minotaur.Source.model;

#endregion

namespace minotaur.Source.views;

public partial class Hud : Node2D
{
  private readonly Dictionary<int, PackSlot> _packSlots = new();
  private Sprite2D _hauberkSprite;
  private Sprite2D _glovesSprite;
  private Sprite2D _ringSprite;
  private Sprite2D _keySprite;
  private Label _armorDisplay;
  private Label _arrowsDisplay;
  private Sprite2D _atFeetSprite;
  private Sprite2D _breastPlateSprite;
  private Label _damageDisplay;

  private Label _foodDisplay;
  private Label _goldDisplay;


  private Sprite2D _helmetSprite;
  private Label _hpDisplay;
  private Sprite2D _leftHandSprite;
  private Label _levelDisplay;
  private Label _mindDisplay;

  [Export] private GameModel _gameModel;

  [Export] private PlayerController _controller;

  private Sprite2D _rightHandSprite;

  public Sprite2D Compass;


  public override void _Ready()
  {
    Compass = (Sprite2D)FindChild("Compass");
    _hpDisplay = (Label)FindChild("HPDisplay");
    _mindDisplay = (Label)FindChild("MindDisplay");
    _armorDisplay = (Label)FindChild("ArmorDisplay");
    _damageDisplay = (Label)FindChild("DamageDisplay");
    _goldDisplay = (Label)FindChild("GoldDisplay");
    _foodDisplay = (Label)FindChild("FoodDisplay");
    _levelDisplay = (Label)FindChild("LevelDisplay");
    _arrowsDisplay = (Label)FindChild("ArrowsDisplay");
    _leftHandSprite = GetNode<Sprite2D>("Hands/background/Left/Sprite2D");
    _atFeetSprite = GetNode<Sprite2D>("Hands/background/Feet/Sprite2D");
    _rightHandSprite = GetNode<Sprite2D>("Hands/background/Right/Sprite2D");

    _helmetSprite = GetNode<Sprite2D>("ArmorItems/HelmetSprite");
    _breastPlateSprite = GetNode<Sprite2D>("ArmorItems/BreastplateSprite");
    _hauberkSprite = GetNode<Sprite2D>("ArmorItems/HauberkSprite");
    _glovesSprite = GetNode<Sprite2D>("ArmorItems/GlovesSprite");
    _ringSprite = GetNode<Sprite2D>("ArmorItems/RingSprite");
    _keySprite = GetNode<Sprite2D>("ArmorItems/KeySprite");

    foreach (var node in GetNode("Pack").GetChildren())
    {
      if (node is PackSlot packSlot)
      {
        _packSlots[packSlot.SlotNumber] = packSlot;
      }
    }

    var hands = GetNode("Hands/background");
    hands.GetNode<Area2D>("Left").InputEvent += ClickedLeft;
    hands.GetNode<Area2D>("Feet").InputEvent += ClickedFeet;
    hands.GetNode<Area2D>("Right").InputEvent += ClickedRight;
  }

  private PlayerData PlayerData => _gameModel.PlayerData;

  public void UpdateStats()
  {
    _levelDisplay.Text = $"Level: {_gameModel.CurrentLevel.Depth}";
    _arrowsDisplay.Text = $"Arrows: {PlayerData.Arrows}";
    _foodDisplay.Text = $"Food: {PlayerData.Food}";
    _goldDisplay.Text = $"{PlayerData.Gold}";
    _hpDisplay.Text = $"{PlayerData.Health}/{PlayerData.HealthMax}";
    _mindDisplay.Text = $"{PlayerData.Mind}/{PlayerData.MindMax}";
    UpdateDamage();
  }

  public void UpdateDamage()
  {
    _armorDisplay.Text = $"{PlayerData.WarArmor}/{PlayerData.MindArmor}";
    _damageDisplay.Text = $"{PlayerData.WarDamage}/{PlayerData.MindDamage}";
  }

  private void Assign(Sprite2D sprite, ItemInfo item)
  {
    if (item == null)
    {
      sprite.Visible = false;
    }
    else
    {
      sprite.RegionEnabled = true;
      sprite.Visible = true;
      sprite.RegionRect = item.Image;
      sprite.Modulate = item.Color;
    }
  }

  public void UpdatePack()
  {
    Assign(_leftHandSprite, PlayerData.LeftHand);
    Assign(_rightHandSprite, PlayerData.RightHand);
    Assign(_atFeetSprite, _gameModel.ItemAtFeet);
    Assign(_helmetSprite, PlayerData.GetArmor(ArmorSlot.Helmet));
    Assign(_breastPlateSprite, PlayerData.GetArmor(ArmorSlot.Breastplate));
    Assign(_hauberkSprite, PlayerData.GetArmor(ArmorSlot.Hauberk));
    Assign(_glovesSprite, PlayerData.GetArmor(ArmorSlot.Gloves));
    Assign(_ringSprite, PlayerData.GetArmor(ArmorSlot.Ring));
    Assign(_keySprite, PlayerData.Key);
    foreach (var slot in _packSlots.Values)
    {
      slot.Item = PlayerData.GetSlot(slot.SlotNumber);
    }

    UpdateDamage();
  }


  public void UpdateAll()
  {
    UpdatePack();
    UpdateStats();
  }

  // Event handlers

  // this needs to delegate to a controller
  public void PackSlotClicked(int slot, InputEvent inputEvent)
  {
    if (inputEvent is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
    {
      _controller.ClickSlot(slot, false);
    }
    else if (inputEvent is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } rightClick)
    {
      _controller.ClickSlot(slot, true);
    }
  }


  public void ClickedFeet(Node _viewport, InputEvent @event, long _shape_index)
  {
    if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
    {
      _controller.ClickFeet();
    }
  }

  // Alternate attack method, press F otherwise
  public void ClickedRight(Node _viewport, InputEvent @event, long _shape_idx)
  {
    if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
    {
      _controller.ClickRightHand();
    }
    else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
    {
      _controller.SwapHands();
    }
  }


  public void ClickedLeft(Node _viewport, InputEvent @event, long _shape_idx)
  {
    if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
    {
      _controller.SwapWithFeet();
    }
    else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
    {
      // Alternate attack method?
    }
  }
}