using System;
using System.Collections.Generic;

namespace DigDug
{
    public struct GridPoint
    {
        public int X;
        public int Y;

        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public class GridMap
    {
        public readonly int Cols = GameConfig.Cols;
        public readonly int Rows = GameConfig.Rows;
        public readonly int SubCols = GameConfig.Cols * GameConfig.SubDiv;
        public readonly int SubRows = GameConfig.Rows * GameConfig.SubDiv;

        // Logical tunnel open state per tile
        private readonly bool[,] _dug;
        // Fine-grained 4x4 sub-cell carving per tile (true = empty/dug)
        private readonly bool[,] _subDug;
        // Deterministic pebble pattern seeds per tile for visual texture
        private readonly int[,] _tileNoise;

        public GridMap()
        {
            _dug = new bool[Cols, Rows];
            _subDug = new bool[SubCols, SubRows];
            _tileNoise = new int[Cols, Rows];

            Random rng = new Random(42077);
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Cols; x++)
                {
                    _tileNoise[x, y] = rng.Next(0, 10000);
                }
            }
        }

        public void ResetSolid()
        {
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Cols; x++)
                {
                    bool isSky = y < GameConfig.SkyRows;
                    _dug[x, y] = isSky;
                }
            }

            for (int sy = 0; sy < SubRows; sy++)
            {
                bool isSky = sy < GameConfig.SkyRows * GameConfig.SubDiv;
                for (int sx = 0; sx < SubCols; sx++)
                {
                    _subDug[sx, sy] = isSky;
                }
            }
        }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && x < Cols && y >= 0 && y < Rows;
        }

        public bool IsSky(int y)
        {
            return y < GameConfig.SkyRows;
        }

        public bool IsDug(int x, int y)
        {
            if (!InBounds(x, y)) return false;
            return _dug[x, y];
        }

        public bool IsSubDug(int sx, int sy)
        {
            if (sx < 0 || sx >= SubCols || sy < 0 || sy >= SubRows) return false;
            return _subDug[sx, sy];
        }

        public int GetTileNoise(int x, int y)
        {
            if (!InBounds(x, y)) return 0;
            return _tileNoise[x, y];
        }

        public void CarveTile(int x, int y)
        {
            if (!InBounds(x, y)) return;
            _dug[x, y] = true;
            int sx0 = x * GameConfig.SubDiv;
            int sy0 = y * GameConfig.SubDiv;
            for (int dy = 0; dy < GameConfig.SubDiv; dy++)
            {
                for (int dx = 0; dx < GameConfig.SubDiv; dx++)
                {
                    _subDug[sx0 + dx, sy0 + dy] = true;
                }
            }
        }

        public void CarveRect(int x1, int y1, int x2, int y2)
        {
            int minX = Math.Min(x1, x2);
            int maxX = Math.Max(x1, x2);
            int minY = Math.Min(y1, y2);
            int maxY = Math.Max(y1, y2);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    CarveTile(x, y);
                }
            }
        }

        // Smoothly carves sub-cells around the player's world position (in tile units, center at col+0.5, row+0.5)
        // Returns number of newly carved sub-cells
        public int CarveCircleWorld(float tileX, float tileY, float radiusTiles)
        {
            int carved = 0;
            float cx = tileX * GameConfig.SubDiv;
            float cy = tileY * GameConfig.SubDiv;
            float r = radiusTiles * GameConfig.SubDiv;
            float r2 = r * r;

            int minX = Math.Max(0, (int)Math.Floor(cx - r));
            int maxX = Math.Min(SubCols - 1, (int)Math.Ceiling(cx + r));
            int minY = Math.Max(GameConfig.SkyRows * GameConfig.SubDiv, (int)Math.Floor(cy - r));
            int maxY = Math.Min(SubRows - 1, (int)Math.Ceiling(cy + r));

            for (int sy = minY; sy <= maxY; sy++)
            {
                float dy = (sy + 0.5f) - cy;
                for (int sx = minX; sx <= maxX; sx++)
                {
                    float dx = (sx + 0.5f) - cx;
                    if (dx * dx + dy * dy <= r2)
                    {
                        if (!_subDug[sx, sy])
                        {
                            _subDug[sx, sy] = true;
                            carved++;
                        }
                    }
                }
            }

            // Update logical tile dug status if enough of a tile is cleared
            int tMinX = Math.Max(0, minX / GameConfig.SubDiv);
            int tMaxX = Math.Min(Cols - 1, maxX / GameConfig.SubDiv);
            int tMinY = Math.Max(GameConfig.SkyRows, minY / GameConfig.SubDiv);
            int tMaxY = Math.Min(Rows - 1, maxY / GameConfig.SubDiv);

            for (int ty = tMinY; ty <= tMaxY; ty++)
            {
                for (int tx = tMinX; tx <= tMaxX; tx++)
                {
                    if (!_dug[tx, ty])
                    {
                        int openCount = 0;
                        int sx0 = tx * GameConfig.SubDiv;
                        int sy0 = ty * GameConfig.SubDiv;
                        for (int dy = 0; dy < GameConfig.SubDiv; dy++)
                        {
                            for (int dx = 0; dx < GameConfig.SubDiv; dx++)
                            {
                                if (_subDug[sx0 + dx, sy0 + dy]) openCount++;
                            }
                        }
                        if (openCount >= 6)
                        {
                            _dug[tx, ty] = true;
                        }
                    }
                }
            }

            return carved;
        }

        // Checks if a tile is walkable for normal tunnel-bound enemies
        public bool IsEnemyWalkable(int x, int y, bool allowSurface)
        {
            if (!InBounds(x, y)) return false;
            if (y == 0) return false; // Upper sky not walkable
            if (y == 1) return allowSurface;
            return _dug[x, y];
        }

        // Simple BFS on dug tunnels to get next best direction toward target
        public Direction FindNextStepInTunnels(int startX, int startY, int targetX, int targetY, bool allowSurface)
        {
            if (startX == targetX && startY == targetY) return Direction.None;
            if (!InBounds(startX, startY)) return Direction.None;

            bool[,] visited = new bool[Cols, Rows];
            Direction[,] firstDir = new Direction[Cols, Rows];
            Queue<GridPoint> q = new Queue<GridPoint>();

            visited[startX, startY] = true;
            q.Enqueue(new GridPoint(startX, startY));

            Direction[] dirs = new Direction[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

            GridPoint bestClosest = new GridPoint(startX, startY);
            int bestDist = Math.Abs(startX - targetX) + Math.Abs(startY - targetY);

            while (q.Count > 0)
            {
                GridPoint cur = q.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int dx, dy;
                    GameConfig.DirectionToDelta(dirs[i], out dx, out dy);
                    int nx = cur.X + dx;
                    int ny = cur.Y + dy;

                    if (!IsEnemyWalkable(nx, ny, allowSurface) || visited[nx, ny]) continue;

                    visited[nx, ny] = true;
                    Direction step = (cur.X == startX && cur.Y == startY) ? dirs[i] : firstDir[cur.X, cur.Y];
                    firstDir[nx, ny] = step;

                    if (nx == targetX && ny == targetY)
                    {
                        return step;
                    }

                    int dist = Math.Abs(nx - targetX) + Math.Abs(ny - targetY);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestClosest = new GridPoint(nx, ny);
                    }

                    q.Enqueue(new GridPoint(nx, ny));
                }
            }

            return firstDir[bestClosest.X, bestClosest.Y];
        }
    }
}
