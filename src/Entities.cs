using System;
using System.Collections.Generic;
using System.Drawing;

namespace DigDug
{
    public class Player
    {
        public float X; // Tile units (center of tile c is c + 0.5f)
        public float Y;
        public Direction Facing = Direction.Right;
        public Direction MovingDir = Direction.None;
        public bool IsDigging;
        public float AnimTimer;
        public float DeathTimer;
        public bool FlattenedByRock;
        public float StepSfxTimer;

        public int TileX { get { return ClampTile((int)Math.Floor(X), GameConfig.Cols); } }
        public int TileY { get { return ClampTile((int)Math.Floor(Y), GameConfig.Rows); } }

        private static int ClampTile(int v, int max)
        {
            if (v < 0) return 0;
            if (v >= max) return max - 1;
            return v;
        }
    }

    public class Harpoon
    {
        public bool Active;
        public float StartX;
        public float StartY;
        public float TipX;
        public float TipY;
        public Direction Dir;
        public bool Extending;
        public float Length;
        public float DirtPenetration;
        public Enemy HookedEnemy;
        public float PumpCooldown;
        public float HoldPumpTimer;
    }

    public class FireBreath
    {
        public Enemy Owner;
        public float OriginX;
        public float OriginY;
        public Direction Dir;
        public float Length;
        public float MaxLength;
        public float Timer;
        public float Duration;
    }

    public class Enemy
    {
        public int Id;
        public EnemyType Type;
        public EnemyState State = EnemyState.Normal;
        public float X;
        public float Y;
        public Direction Dir = Direction.Left;
        public Direction FacingHoriz = Direction.Left;

        public int Inflation;        // 0..4
        public float DeflateTimer;
        public float AnimTimer;
        public float GhostCooldown;
        public float GhostTimer;
        public float GhostDistance;
        public float FireCooldown;
        public float FireTelegraphTimer;
        public bool IsFiring;
        public float StuckTimer;
        public bool Escaped;
        public Rock CrushingRock;
        public bool LastPumpHorizontal;

        public int TileX { get { return ClampTile((int)Math.Floor(X), GameConfig.Cols); } }
        public int TileY { get { return ClampTile((int)Math.Floor(Y), GameConfig.Rows); } }

        private static int ClampTile(int v, int max)
        {
            if (v < 0) return 0;
            if (v >= max) return max - 1;
            return v;
        }
    }

    public class Rock
    {
        public int Id;
        public float X;
        public float Y;
        public float StartY;
        public RockState State = RockState.Idle;
        public float StateTimer;
        public float UnderDugTimer;
        public float ShatterTimer;
        public readonly List<Enemy> CrushedEnemies = new List<Enemy>();

        public int TileX { get { return ClampTile((int)Math.Floor(X), GameConfig.Cols); } }
        public int TileY { get { return ClampTile((int)Math.Floor(Y), GameConfig.Rows); } }

        private static int ClampTile(int v, int max)
        {
            if (v < 0) return 0;
            if (v >= max) return max - 1;
            return v;
        }
    }

    public class BonusItem
    {
        public bool Active;
        public float X;
        public float Y;
        public int Round;
        public int Points;
        public string Name;
        public float Timer;
    }

    public class FloatingText
    {
        public float X; // Tile units
        public float Y;
        public string Text;
        public Color Color;
        public float Timer;
        public float Duration;
    }

    public class Particle
    {
        public float X; // Tile units
        public float Y;
        public float Vx;
        public float Vy;
        public float Size;
        public Color Color;
        public float Timer;
        public float Duration;
        public float Gravity;
    }

    public class InputState
    {
        public bool Up;
        public bool Down;
        public bool Left;
        public bool Right;
        public bool PumpHeld;
        public bool PumpJustPressed;
        public Direction LastDirPressed = Direction.None;

        public void ConsumeEdgeInputs()
        {
            PumpJustPressed = false;
        }
    }
}
