using System;
using System.Drawing;

namespace DigDug
{
    public enum Direction
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4
    }

    public enum GameState
    {
        Title,
        StageIntro,
        Playing,
        Paused,
        PlayerDying,
        StageClear,
        GameOver
    }

    public enum EnemyType
    {
        Pooka,
        Fygar
    }

    public enum EnemyState
    {
        Normal,
        Ghost,
        Inflated,
        Fleeing,
        Crushed,
        Dead
    }

    public enum RockState
    {
        Idle,
        Wobbling,
        Falling,
        Shattering,
        Gone
    }

    public static class GameConfig
    {
        public const int Cols = 14;
        public const int Rows = 16;
        public const int SkyRows = 2;
        public const int TileSize = 40;
        public const int SubDiv = 4; // 4x4 sub-cells per tile for smooth dirt carving

        public const int TopHudHeight = 52;
        public const int BottomHudHeight = 44;

        public const int PlayWidth = Cols * TileSize;   // 560
        public const int PlayHeight = Rows * TileSize;  // 640
        public const int ClientWidth = PlayWidth;       // 560
        public const int ClientHeight = TopHudHeight + PlayHeight + BottomHudHeight; // 736

        // Center spawn for Taizo & bonus vegetables
        public const int CenterCol = 7;
        public const int CenterRow = 8;

        // Movement speeds (tiles per second)
        public const float PlayerSpeed = 3.65f;
        public const float PlayerDigSpeed = 3.05f;
        public const float HarpoonSpeed = 12.5f;
        public const float HarpoonMaxRange = 2.85f;
        public const float RockFallSpeed = 6.8f;

        // Depth layer boundaries (rows)
        // Layer 0: rows 2..4, Layer 1: rows 5..8, Layer 2: rows 9..11, Layer 3: rows 12..15
        public static int GetDepthLayer(int row)
        {
            if (row < 5) return 0;
            if (row < 9) return 1;
            if (row < 12) return 2;
            return 3;
        }

        public static int GetPumpKillScore(EnemyType type, int row, bool horizontalAttack)
        {
            int layer = GetDepthLayer(row);
            int baseScore = 200 + layer * 100; // 200, 300, 400, 500
            if (type == EnemyType.Fygar && horizontalAttack)
            {
                return baseScore * 2; // 400, 600, 800, 1000
            }
            return baseScore;
        }

        public static int GetRockCrushScore(int crushCount)
        {
            if (crushCount <= 0) return 0;
            if (crushCount == 1) return 1000;
            if (crushCount == 2) return 2500;
            if (crushCount == 3) return 4000;
            if (crushCount == 4) return 6000;
            if (crushCount == 5) return 8000;
            return 10000 + (crushCount - 6) * 2000;
        }

        public static int GetBonusItemScore(int round)
        {
            switch (round)
            {
                case 1: return 400;   // Carrot
                case 2: return 600;   // Turnip
                case 3: return 800;   // Mushroom
                case 4: return 1000;  // Cucumber
                case 5: return 2000;  // Eggplant
                case 6: return 3000;  // Green Pepper
                case 7: return 4000;  // Tomato
                case 8: return 5000;  // Garlic
                case 9: return 6000;  // Watermelon
                default: return 8000; // Pineapple
            }
        }

        public static string GetBonusItemName(int round)
        {
            switch (round)
            {
                case 1: return "CARROT";
                case 2: return "TURNIP";
                case 3: return "MUSHROOM";
                case 4: return "CUCUMBER";
                case 5: return "EGGPLANT";
                case 6: return "PEPPER";
                case 7: return "TOMATO";
                case 8: return "GARLIC";
                case 9: return "MELON";
                default: return "PINEAPPLE";
            }
        }

        // Classic Namco-inspired ground palette
        public static readonly Color SkyColor = Color.FromArgb(20, 48, 178);
        public static readonly Color SkyHorizonColor = Color.FromArgb(44, 92, 224);
        public static readonly Color GrassColor = Color.FromArgb(46, 176, 56);
        public static readonly Color TunnelColor = Color.FromArgb(14, 14, 22);
        public static readonly Color HudBgColor = Color.FromArgb(10, 10, 18);

        public static readonly Color[] LayerColors = new Color[]
        {
            Color.FromArgb(232, 182, 66),  // Layer 0: Golden sand
            Color.FromArgb(214, 118, 36),  // Layer 1: Ochre orange
            Color.FromArgb(184, 64, 28),   // Layer 2: Terracotta red
            Color.FromArgb(132, 34, 24)    // Layer 3: Deep crimson brown
        };

        public static readonly Color[] LayerDarkColors = new Color[]
        {
            Color.FromArgb(196, 146, 42),
            Color.FromArgb(174, 88, 22),
            Color.FromArgb(144, 44, 16),
            Color.FromArgb(98, 22, 16)
        };

        public static readonly Color[] LayerLightColors = new Color[]
        {
            Color.FromArgb(248, 210, 110),
            Color.FromArgb(236, 152, 68),
            Color.FromArgb(210, 96, 52),
            Color.FromArgb(162, 58, 42)
        };

        public static void DirectionToDelta(Direction dir, out int dx, out int dy)
        {
            switch (dir)
            {
                case Direction.Up: dx = 0; dy = -1; break;
                case Direction.Down: dx = 0; dy = 1; break;
                case Direction.Left: dx = -1; dy = 0; break;
                case Direction.Right: dx = 1; dy = 0; break;
                default: dx = 0; dy = 0; break;
            }
        }

        public static Direction Opposite(Direction dir)
        {
            switch (dir)
            {
                case Direction.Up: return Direction.Down;
                case Direction.Down: return Direction.Up;
                case Direction.Left: return Direction.Right;
                case Direction.Right: return Direction.Left;
                default: return Direction.None;
            }
        }

        public static bool IsHorizontal(Direction dir)
        {
            return dir == Direction.Left || dir == Direction.Right;
        }
    }
}
