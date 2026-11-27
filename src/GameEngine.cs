using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace DigDug
{
    public class GameEngine
    {
        public GameState State { get; private set; }
        public GridMap Map { get; private set; }
        public Player Player { get; private set; }
        public Harpoon Harpoon { get; private set; }
        public List<Enemy> Enemies { get; private set; }
        public List<Rock> Rocks { get; private set; }
        public List<FireBreath> Fires { get; private set; }
        public BonusItem Bonus { get; private set; }
        public List<FloatingText> FloatingTexts { get; private set; }
        public List<Particle> Particles { get; private set; }
        public SoundManager Sound { get; private set; }

        public int Score { get; private set; }
        public int HighScore { get; private set; }
        public int Lives { get; private set; }
        public int Round { get; private set; }
        public int RocksFallenThisStage { get; private set; }
        public bool BonusSpawnedThisStage { get; private set; }
        public float StateTimer { get; private set; }
        public float TotalTime { get; private set; }
        public float ScreenShakeTimer { get; private set; }
        public float ScreenShakeMagnitude { get; private set; }

        private int _nextExtraLifeScore = 20000;
        private int _nextEntityId = 1;
        private readonly Random _rng;
        private readonly bool _headless;
        private string _highScorePath;

        public GameEngine(bool headless)
        {
            _headless = headless;
            _rng = new Random(headless ? 12345 : Environment.TickCount);
            Map = new GridMap();
            Player = new Player();
            Harpoon = new Harpoon();
            Enemies = new List<Enemy>();
            Rocks = new List<Rock>();
            Fires = new List<FireBreath>();
            Bonus = new BonusItem();
            FloatingTexts = new List<FloatingText>();
            Particles = new List<Particle>();
            Sound = new SoundManager();
            if (headless) Sound.Muted = true;

            SetupHighScorePath();
            LoadHighScore();

            State = GameState.Title;
            Round = 1;
            Lives = 3;
            Score = 0;

            // Load round 1 backdrop for title screen preview
            SetupStage(1, false);
        }

        private void SetupHighScorePath()
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DigDugWinForms");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                _highScorePath = Path.Combine(dir, "highscore.txt");
            }
            catch
            {
                _highScorePath = null;
            }
        }

        private void LoadHighScore()
        {
            HighScore = 10000;
            if (_headless || string.IsNullOrEmpty(_highScorePath)) return;
            try
            {
                if (File.Exists(_highScorePath))
                {
                    int val;
                    if (int.TryParse(File.ReadAllText(_highScorePath).Trim(), out val) && val > HighScore)
                    {
                        HighScore = val;
                    }
                }
            }
            catch
            {
            }
        }

        private void SaveHighScore()
        {
            if (_headless || string.IsNullOrEmpty(_highScorePath)) return;
            try
            {
                File.WriteAllText(_highScorePath, HighScore.ToString());
            }
            catch
            {
            }
        }

        public void StartNewGame()
        {
            Score = 0;
            Lives = 3;
            Round = 1;
            _nextExtraLifeScore = 20000;
            SetupStage(Round, true);
            State = GameState.StageIntro;
            StateTimer = 1.5f;
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) State = GameState.Paused;
            else if (State == GameState.Paused) State = GameState.Playing;
        }

        public void ToggleMute()
        {
            Sound.Muted = !Sound.Muted;
        }

        public void AddScore(int points, float worldX, float worldY, Color color, bool showPopup)
        {
            Score += points;
            if (Score > HighScore)
            {
                HighScore = Score;
                SaveHighScore();
            }

            if (Score >= _nextExtraLifeScore)
            {
                Lives = Math.Min(Lives + 1, 6);
                _nextExtraLifeScore = _nextExtraLifeScore == 20000 ? 70000 : _nextExtraLifeScore + 50000;
                Sound.Play(SfxType.ExtraLife);
                SpawnFloatingText(Player.X, Math.Max(1.6f, Player.Y - 0.8f), "1UP!", Color.Lime, 1.5f);
            }

            if (showPopup && points > 0)
            {
                SpawnFloatingText(worldX, worldY, points.ToString(), color, 1.15f);
            }
        }

        public void SpawnFloatingText(float x, float y, string text, Color color, float duration)
        {
            FloatingText ft = new FloatingText();
            ft.X = x;
            ft.Y = y;
            ft.Text = text;
            ft.Color = color;
            ft.Timer = 0f;
            ft.Duration = duration;
            FloatingTexts.Add(ft);
        }

        public void TriggerShake(float duration, float magnitude)
        {
            if (duration > ScreenShakeTimer) ScreenShakeTimer = duration;
            if (magnitude > ScreenShakeMagnitude) ScreenShakeMagnitude = magnitude;
        }

        private void SpawnParticles(float x, float y, int count, Color color, float speedMin, float speedMax, float gravity, float sizeMin, float sizeMax)
        {
            for (int i = 0; i < count; i++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                float spd = speedMin + (float)_rng.NextDouble() * (speedMax - speedMin);
                Particle p = new Particle();
                p.X = x;
                p.Y = y;
                p.Vx = (float)Math.Cos(ang) * spd;
                p.Vy = (float)Math.Sin(ang) * spd - gravity * 0.15f;
                p.Color = color;
                p.Size = sizeMin + (float)_rng.NextDouble() * (sizeMax - sizeMin);
                p.Duration = 0.25f + (float)_rng.NextDouble() * 0.38f;
                p.Timer = 0f;
                p.Gravity = gravity;
                Particles.Add(p);
            }
        }

        public void SetupStage(int round, bool resetPlayer)
        {
            Map.ResetSolid();
            Enemies.Clear();
            Rocks.Clear();
            Fires.Clear();
            FloatingTexts.Clear();
            Particles.Clear();
            Harpoon.Active = false;
            Harpoon.HookedEnemy = null;
            Bonus.Active = false;
            RocksFallenThisStage = 0;
            BonusSpawnedThisStage = false;

            // Entrance shaft from surface down to center spawn chamber (classic Dig Dug)
            Map.CarveRect(GameConfig.CenterCol, GameConfig.SkyRows, GameConfig.CenterCol, GameConfig.CenterRow);
            Map.CarveRect(GameConfig.CenterCol - 1, GameConfig.CenterRow, GameConfig.CenterCol + 1, GameConfig.CenterRow);

            int pattern = (round - 1) % 5;

            if (pattern == 0)
            {
                // Classic Round 1 layout: 4 monster tunnels, 3 rocks
                CarveChamberAndSpawn(2, 4, 5, 4, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(10, 4, 10, 7, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(2, 12, 5, 12, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(9, 13, 12, 13, EnemyType.Pooka, 1);

                AddRock(3, 2);
                AddRock(11, 5);
                AddRock(4, 9);
            }
            else if (pattern == 1)
            {
                // Round 2: 5 enemies (2 Fygars, 3 Pookas), 4 rocks
                CarveChamberAndSpawn(1, 5, 4, 5, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(10, 4, 12, 4, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(2, 10, 2, 13, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(11, 9, 11, 12, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(5, 14, 9, 14, EnemyType.Fygar, 1);

                AddRock(2, 3);
                AddRock(10, 2);
                AddRock(4, 8);
                AddRock(10, 10);
            }
            else if (pattern == 2)
            {
                // Round 3: Deep caverns, 5-6 enemies, 4 rocks
                CarveChamberAndSpawn(1, 4, 4, 4, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(9, 5, 12, 5, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(1, 9, 4, 9, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(10, 10, 12, 10, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(3, 14, 6, 14, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(9, 14, 12, 14, EnemyType.Fygar, 1);

                AddRock(3, 2);
                AddRock(11, 3);
                AddRock(2, 7);
                AddRock(9, 8);
            }
            else if (pattern == 3)
            {
                // Round 4: Vertical twin shafts, 6 enemies, 4 rocks
                CarveChamberAndSpawn(2, 4, 2, 8, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(11, 4, 11, 8, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(4, 5, 5, 5, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(2, 12, 5, 12, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(9, 12, 12, 12, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(6, 14, 8, 14, EnemyType.Fygar, 1);

                AddRock(4, 3);
                AddRock(9, 3);
                AddRock(3, 10);
                AddRock(11, 10);
            }
            else
            {
                // Round 5+: Dense ambush chambers, 6-7 enemies, 5 rocks
                CarveChamberAndSpawn(1, 4, 4, 4, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(9, 4, 12, 4, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(2, 8, 4, 8, EnemyType.Fygar, 1);
                CarveChamberAndSpawn(10, 8, 12, 8, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(1, 13, 4, 13, EnemyType.Pooka, 1);
                CarveChamberAndSpawn(9, 13, 12, 13, EnemyType.Fygar, 1);

                AddRock(2, 2);
                AddRock(11, 2);
                AddRock(4, 6);
                AddRock(9, 6);
                AddRock(6, 11);
            }

            // Extra enemies on higher loops (Round 6+)
            int extraEnemies = Math.Min(3, (round - 1) / 3);
            for (int i = 0; i < extraEnemies; i++)
            {
                int col = (i % 2 == 0) ? 2 : 11;
                int row = 14 - i;
                Map.CarveRect(col - 1, row, col + 1, row);
                SpawnEnemy(i % 2 == 0 ? EnemyType.Fygar : EnemyType.Pooka, col, row);
            }

            if (resetPlayer)
            {
                ResetPlayerPosition();
            }
        }

        private void CarveChamberAndSpawn(int x1, int y1, int x2, int y2, EnemyType type, int count)
        {
            Map.CarveRect(x1, y1, x2, y2);
            int mx = (x1 + x2) / 2;
            int my = (y1 + y2) / 2;
            for (int i = 0; i < count; i++)
            {
                SpawnEnemy(type, mx, my);
            }
        }

        private void SpawnEnemy(EnemyType type, int col, int row)
        {
            Enemy e = new Enemy();
            e.Id = _nextEntityId++;
            e.Type = type;
            e.X = col + 0.5f;
            e.Y = row + 0.5f;
            e.Dir = (col < GameConfig.CenterCol) ? Direction.Right : Direction.Left;
            e.FacingHoriz = e.Dir;
            e.GhostCooldown = 6.5f + (float)_rng.NextDouble() * 5.0f;
            e.FireCooldown = 2.8f + (float)_rng.NextDouble() * 3.0f;
            Enemies.Add(e);
        }

        private void AddRock(int col, int row)
        {
            // Never place rock inside player shaft or pre-dug tile
            if (col == GameConfig.CenterCol && row <= GameConfig.CenterRow) return;
            if (Map.IsDug(col, row)) return;
            Rock r = new Rock();
            r.Id = _nextEntityId++;
            r.X = col + 0.5f;
            r.Y = row + 0.5f;
            r.StartY = r.Y;
            r.State = RockState.Idle;
            Rocks.Add(r);
        }

        private void ResetPlayerPosition()
        {
            Player.X = GameConfig.CenterCol + 0.5f;
            Player.Y = GameConfig.CenterRow + 0.5f;
            Player.Facing = Direction.Right;
            Player.MovingDir = Direction.None;
            Player.IsDigging = false;
            Player.DeathTimer = 0f;
            Player.FlattenedByRock = false;
            Harpoon.Active = false;
            Harpoon.HookedEnemy = null;
        }

        private void RespawnAfterDeath()
        {
            Fires.Clear();
            Harpoon.Active = false;
            Harpoon.HookedEnemy = null;
            ResetPlayerPosition();

            // Push any living enemies away from center chamber so player gets a fair respawn
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i];
                if (e.State == EnemyState.Dead || e.State == EnemyState.Crushed) continue;
                e.Inflation = 0;
                e.FireTelegraphTimer = 0f;
                e.IsFiring = false;
                if (e.State == EnemyState.Inflated || e.State == EnemyState.Ghost)
                {
                    e.State = EnemyState.Normal;
                }
                float dx = e.X - Player.X;
                float dy = e.Y - Player.Y;
                if (dx * dx + dy * dy < 9.0f)
                {
                    // Relocate to safe dug spot away from center
                    e.X = (e.X < GameConfig.CenterCol) ? 2.5f : 11.5f;
                    e.Y = (e.Y < GameConfig.CenterRow) ? 4.5f : 12.5f;
                    Map.CarveTile(e.TileX, e.TileY);
                }
            }
        }

        public void Update(float dt, InputState input)
        {
            if (dt > 0.05f) dt = 0.05f;
            TotalTime += dt;

            if (ScreenShakeTimer > 0f)
            {
                ScreenShakeTimer -= dt;
                if (ScreenShakeTimer <= 0f)
                {
                    ScreenShakeTimer = 0f;
                    ScreenShakeMagnitude = 0f;
                }
            }

            UpdateParticlesAndTexts(dt);

            if (State == GameState.Title || State == GameState.Paused || State == GameState.GameOver)
            {
                input.ConsumeEdgeInputs();
                return;
            }

            if (State == GameState.StageIntro)
            {
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    State = GameState.Playing;
                }
                input.ConsumeEdgeInputs();
                return;
            }

            if (State == GameState.PlayerDying)
            {
                Player.DeathTimer += dt;
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    Lives--;
                    if (Lives <= 0)
                    {
                        State = GameState.GameOver;
                        SaveHighScore();
                    }
                    else
                    {
                        RespawnAfterDeath();
                        State = GameState.StageIntro;
                        StateTimer = 1.1f;
                    }
                }
                input.ConsumeEdgeInputs();
                return;
            }

            if (State == GameState.StageClear)
            {
                StateTimer -= dt;
                if (StateTimer <= 0f)
                {
                    Round++;
                    SetupStage(Round, true);
                    State = GameState.StageIntro;
                    StateTimer = 1.4f;
                }
                input.ConsumeEdgeInputs();
                return;
            }

            // Active Playing State
            UpdatePlayerAndHarpoon(dt, input);
            if (State != GameState.Playing) { input.ConsumeEdgeInputs(); return; }

            UpdateRocks(dt);
            if (State != GameState.Playing) { input.ConsumeEdgeInputs(); return; }

            UpdateEnemies(dt);
            if (State != GameState.Playing) { input.ConsumeEdgeInputs(); return; }

            UpdateFires(dt);
            if (State != GameState.Playing) { input.ConsumeEdgeInputs(); return; }

            UpdateBonusItem(dt);
            CheckStageClear();

            input.ConsumeEdgeInputs();
        }

        private Direction ResolveDesiredDirection(InputState input)
        {
            // Respect the most recently pressed held key for crisp 4-way responsiveness
            if (input.LastDirPressed == Direction.Up && input.Up) return Direction.Up;
            if (input.LastDirPressed == Direction.Down && input.Down) return Direction.Down;
            if (input.LastDirPressed == Direction.Left && input.Left) return Direction.Left;
            if (input.LastDirPressed == Direction.Right && input.Right) return Direction.Right;

            if (input.Up) return Direction.Up;
            if (input.Down) return Direction.Down;
            if (input.Left) return Direction.Left;
            if (input.Right) return Direction.Right;
            return Direction.None;
        }

        private void UpdatePlayerAndHarpoon(float dt, InputState input)
        {
            Direction desired = ResolveDesiredDirection(input);

            // Handle harpoon firing / pumping
            if (Harpoon.Active)
            {
                if (Harpoon.PumpCooldown > 0f) Harpoon.PumpCooldown -= dt;

                // Moving cancels harpoon immediately so player is never stuck
                if (desired != Direction.None && (Harpoon.HookedEnemy != null || !Harpoon.Extending))
                {
                    ReleaseHarpoon();
                }
                else
                {
                    UpdateHarpoonActive(dt, input);
                    return; // Player stands still while firing/pumping
                }
            }
            else if (input.PumpJustPressed)
            {
                FireHarpoon();
                return;
            }

            Player.MovingDir = desired;
            Player.IsDigging = false;

            if (desired == Direction.None) return;

            // Update facing
            Player.Facing = desired;

            // Smooth lane alignment on perpendicular axis (classic arcade corner assist)
            float alignTolerance = 0.42f;
            float speed = GameConfig.PlayerSpeed;

            int dx, dy;
            GameConfig.DirectionToDelta(desired, out dx, out dy);

            // Check if ahead has undug soil -> slightly slower dig speed
            float probeX = Player.X + dx * 0.42f;
            float probeY = Player.Y + dy * 0.42f;
            int probeCol = Math.Max(0, Math.Min(GameConfig.Cols - 1, (int)Math.Floor(probeX)));
            int probeRow = Math.Max(1, Math.Min(GameConfig.Rows - 1, (int)Math.Floor(probeY)));
            bool diggingAhead = probeRow >= GameConfig.SkyRows && !Map.IsDug(probeCol, probeRow);
            if (diggingAhead)
            {
                speed = GameConfig.PlayerDigSpeed;
                Player.IsDigging = true;
            }

            float step = speed * dt;
            float nextX = Player.X;
            float nextY = Player.Y;

            if (dx != 0)
            {
                float targetLaneY = (float)Math.Floor(Player.Y) + 0.5f;
                float diffY = targetLaneY - Player.Y;
                if (Math.Abs(diffY) > 0.01f && Math.Abs(diffY) <= alignTolerance)
                {
                    float pull = Math.Sign(diffY) * Math.Min(Math.Abs(diffY), step * 1.35f);
                    nextY += pull;
                    // Also slide partially forward if close to center
                    if (Math.Abs(diffY) < 0.22f) nextX += dx * step;
                }
                else
                {
                    nextX += dx * step;
                }
            }
            else if (dy != 0)
            {
                float targetLaneX = (float)Math.Floor(Player.X) + 0.5f;
                float diffX = targetLaneX - Player.X;
                if (Math.Abs(diffX) > 0.01f && Math.Abs(diffX) <= alignTolerance)
                {
                    float pull = Math.Sign(diffX) * Math.Min(Math.Abs(diffX), step * 1.35f);
                    nextX += pull;
                    if (Math.Abs(diffX) < 0.22f) nextY += dy * step;
                }
                else
                {
                    nextY += dy * step;
                }
            }

            // Clamp to playable area (Row 1 is sky surface walkway, Rows 2..15 are underground)
            nextX = Math.Max(0.5f, Math.Min(GameConfig.Cols - 0.5f, nextX));
            nextY = Math.Max(1.5f, Math.Min(GameConfig.Rows - 0.5f, nextY));

            // Block walking through solid idle/wobbling rocks
            if (!CollidesWithSolidRock(nextX, nextY, 0.42f))
            {
                int prevTileX = Player.TileX;
                int prevTileY = Player.TileY;
                bool wasTileDug = Map.IsDug(probeCol, probeRow);

                Player.X = nextX;
                Player.Y = nextY;
                Player.AnimTimer += dt * (Player.IsDigging ? 11f : 8.5f);

                // Carve dirt around player body
                if (Player.Y >= GameConfig.SkyRows - 0.1f)
                {
                    int carved = Map.CarveCircleWorld(Player.X, Player.Y, 0.47f);
                    if (carved > 0)
                    {
                        Player.IsDigging = true;
                        int layer = GameConfig.GetDepthLayer(Player.TileY);
                        SpawnParticles(
                            Player.X + dx * 0.35f,
                            Player.Y + dy * 0.35f,
                            Math.Min(4, carved),
                            GameConfig.LayerColors[layer],
                            1.0f, 3.0f, 5.0f, 2.5f, 4.5f);
                    }
                    if (!wasTileDug && Map.IsDug(probeCol, probeRow))
                    {
                        AddScore(10, Player.X, Player.Y, Color.Khaki, false);
                    }
                }

                // Subtle rhythmic Dig Dug walking chirp
                Player.StepSfxTimer -= dt;
                if (Player.StepSfxTimer <= 0f)
                {
                    Player.StepSfxTimer = 0.26f;
                    Sound.Play(SfxType.StepChirp);
                }

                // Suppress unused warning
                if (prevTileX < -100 && prevTileY < -100) return;
            }
        }

        private bool CollidesWithSolidRock(float x, float y, float radius)
        {
            for (int i = 0; i < Rocks.Count; i++)
            {
                Rock r = Rocks[i];
                if (r.State != RockState.Idle && r.State != RockState.Wobbling) continue;
                float dx = Math.Abs(x - r.X);
                float dy = Math.Abs(y - r.Y);
                if (dx < 0.42f + radius * 0.85f && dy < 0.42f + radius * 0.85f)
                {
                    return true;
                }
            }
            return false;
        }

        private void FireHarpoon()
        {
            Harpoon.Active = true;
            Harpoon.Extending = true;
            Harpoon.Dir = Player.Facing;
            Harpoon.StartX = Player.X;
            Harpoon.StartY = Player.Y;
            Harpoon.TipX = Player.X;
            Harpoon.TipY = Player.Y;
            Harpoon.Length = 0.25f;
            Harpoon.DirtPenetration = 0f;
            Harpoon.HookedEnemy = null;
            Harpoon.PumpCooldown = 0.14f;
            Harpoon.HoldPumpTimer = 0.22f;
            Sound.Play(SfxType.Harpoon);
        }

        private void ReleaseHarpoon()
        {
            Harpoon.Active = false;
            Harpoon.HookedEnemy = null;
        }

        private void UpdateHarpoonActive(float dt, InputState input)
        {
            if (Harpoon.HookedEnemy != null)
            {
                Enemy e = Harpoon.HookedEnemy;
                if (e.State == EnemyState.Dead || e.State == EnemyState.Crushed)
                {
                    ReleaseHarpoon();
                    return;
                }

                Harpoon.TipX = e.X;
                Harpoon.TipY = e.Y;

                bool shouldPump = false;
                if (input.PumpJustPressed && Harpoon.PumpCooldown <= 0f)
                {
                    shouldPump = true;
                }
                else if (input.PumpHeld)
                {
                    Harpoon.HoldPumpTimer -= dt;
                    if (Harpoon.HoldPumpTimer <= 0f)
                    {
                        shouldPump = true;
                    }
                }

                if (shouldPump)
                {
                    PumpEnemy(e);
                    Harpoon.PumpCooldown = 0.11f;
                    Harpoon.HoldPumpTimer = 0.24f;
                }
                return;
            }

            int dx, dy;
            GameConfig.DirectionToDelta(Harpoon.Dir, out dx, out dy);

            if (Harpoon.Extending)
            {
                float step = GameConfig.HarpoonSpeed * dt;
                Harpoon.Length += step;
                Harpoon.TipX = Harpoon.StartX + dx * Harpoon.Length;
                Harpoon.TipY = Harpoon.StartY + dy * Harpoon.Length;

                // Check enemy hit
                for (int i = 0; i < Enemies.Count; i++)
                {
                    Enemy e = Enemies[i];
                    if (e.State == EnemyState.Dead || e.State == EnemyState.Crushed) continue;
                    float ex = e.X - Harpoon.TipX;
                    float ey = e.Y - Harpoon.TipY;
                    if (ex * ex + ey * ey <= 0.42f * 0.42f)
                    {
                        Harpoon.HookedEnemy = e;
                        Harpoon.Extending = false;
                        e.LastPumpHorizontal = GameConfig.IsHorizontal(Harpoon.Dir);
                        PumpEnemy(e);
                        Harpoon.PumpCooldown = 0.12f;
                        Harpoon.HoldPumpTimer = 0.26f;
                        return;
                    }
                }

                // Check bounds
                if (Harpoon.TipX < 0.2f || Harpoon.TipX > GameConfig.Cols - 0.2f ||
                    Harpoon.TipY < 1.2f || Harpoon.TipY > GameConfig.Rows - 0.2f)
                {
                    Harpoon.Extending = false;
                    return;
                }

                // Check rock hit
                if (CollidesWithSolidRock(Harpoon.TipX, Harpoon.TipY, 0.1f))
                {
                    Harpoon.Extending = false;
                    return;
                }

                // Check solid dirt penetration (allow short pierce through thin wall ~0.68 tiles)
                int subX = Math.Max(0, Math.Min(Map.SubCols - 1, (int)(Harpoon.TipX * GameConfig.SubDiv)));
                int subY = Math.Max(0, Math.Min(Map.SubRows - 1, (int)(Harpoon.TipY * GameConfig.SubDiv)));
                if (Harpoon.TipY >= GameConfig.SkyRows && !Map.IsSubDug(subX, subY))
                {
                    Harpoon.DirtPenetration += step;
                    if (Harpoon.DirtPenetration > 0.68f)
                    {
                        Harpoon.Extending = false;
                        return;
                    }
                }

                if (Harpoon.Length >= GameConfig.HarpoonMaxRange)
                {
                    Harpoon.Extending = false;
                }
            }
            else
            {
                // Retract quickly
                Harpoon.Length -= GameConfig.HarpoonSpeed * 1.6f * dt;
                if (Harpoon.Length <= 0.2f)
                {
                    ReleaseHarpoon();
                }
                else
                {
                    Harpoon.TipX = Harpoon.StartX + dx * Harpoon.Length;
                    Harpoon.TipY = Harpoon.StartY + dy * Harpoon.Length;
                }
            }
        }

        private void PumpEnemy(Enemy e)
        {
            e.State = EnemyState.Inflated;
            e.FireTelegraphTimer = 0f;
            e.IsFiring = false;
            e.Inflation++;
            e.DeflateTimer = 1.25f;

            if (e.Inflation >= 4)
            {
                // POP!
                e.State = EnemyState.Dead;
                int pts = GameConfig.GetPumpKillScore(e.Type, e.TileY, e.LastPumpHorizontal);
                Color popCol = e.Type == EnemyType.Pooka ? Color.FromArgb(255, 70, 50) : Color.FromArgb(80, 225, 95);
                Color scoreCol = (e.Type == EnemyType.Fygar && e.LastPumpHorizontal) ? Color.Gold : Color.White;
                AddScore(pts, e.X, e.Y - 0.2f, scoreCol, true);
                SpawnParticles(e.X, e.Y, 22, popCol, 2.0f, 6.5f, 4.0f, 3.5f, 7.0f);
                SpawnParticles(e.X, e.Y, 10, Color.Yellow, 1.5f, 5.0f, 2.0f, 2.5f, 5.0f);
                TriggerShake(0.14f, 4.0f);
                Sound.Play(SfxType.Pop);
                ReleaseHarpoon();
            }
            else
            {
                if (e.Inflation == 1) Sound.Play(SfxType.Pump1);
                else if (e.Inflation == 2) Sound.Play(SfxType.Pump2);
                else Sound.Play(SfxType.Pump3);
            }
        }

        private void UpdateRocks(float dt)
        {
            for (int i = 0; i < Rocks.Count; i++)
            {
                Rock r = Rocks[i];
                if (r.State == RockState.Gone) continue;

                if (r.State == RockState.Idle)
                {
                    int belowRow = r.TileY + 1;
                    if (belowRow < GameConfig.Rows && Map.IsDug(r.TileX, belowRow))
                    {
                        bool playerDirectlyBelow =
                            Math.Abs(Player.X - r.X) < 0.72f &&
                            Player.Y > r.Y && Player.Y < r.Y + 1.35f;

                        r.UnderDugTimer += dt;
                        // Give player a fair brief moment if still underneath, otherwise wobble quickly
                        if (!playerDirectlyBelow || r.UnderDugTimer > 0.35f)
                        {
                            r.State = RockState.Wobbling;
                            r.StateTimer = 0.68f;
                            Sound.Play(SfxType.RockWobble);
                        }
                    }
                    else
                    {
                        r.UnderDugTimer = 0f;
                    }
                }
                else if (r.State == RockState.Wobbling)
                {
                    r.StateTimer -= dt;
                    if (r.StateTimer <= 0f)
                    {
                        r.State = RockState.Falling;
                        r.StartY = r.Y;
                        // Clear rock's original tile so tunnels stay clean behind it
                        Map.CarveTile(r.TileX, r.TileY);
                    }
                }
                else if (r.State == RockState.Falling)
                {
                    float prevY = r.Y;
                    r.Y += GameConfig.RockFallSpeed * dt;
                    Map.CarveCircleWorld(r.X, r.Y, 0.45f);

                    // Catch enemies in path
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        Enemy e = Enemies[ei];
                        if (e.State == EnemyState.Dead || e.State == EnemyState.Crushed) continue;
                        if (Math.Abs(e.X - r.X) < 0.65f && Math.Abs(e.Y - r.Y) < 0.62f)
                        {
                            e.State = EnemyState.Crushed;
                            e.CrushingRock = r;
                            if (Harpoon.HookedEnemy == e) ReleaseHarpoon();
                            r.CrushedEnemies.Add(e);
                        }
                    }

                    // Drag crushed enemies down with the rock
                    for (int ci = 0; ci < r.CrushedEnemies.Count; ci++)
                    {
                        r.CrushedEnemies[ci].X = r.X;
                        r.CrushedEnemies[ci].Y = r.Y + 0.35f;
                    }

                    // Check player crush
                    if (Math.Abs(Player.X - r.X) < 0.52f && Math.Abs(Player.Y - r.Y) < 0.52f)
                    {
                        KillPlayer(true);
                        return;
                    }

                    // Check landing condition
                    float fallenDist = r.Y - r.StartY;
                    bool hitBottom = r.Y >= GameConfig.Rows - 0.5f;
                    int nextRow = (int)Math.Floor(r.Y + 0.52f);
                    bool hitSolidGround = fallenDist >= 1.15f && nextRow < GameConfig.Rows && !Map.IsDug(r.TileX, nextRow);

                    if (hitBottom || hitSolidGround)
                    {
                        if (hitBottom) r.Y = GameConfig.Rows - 0.5f;
                        else r.Y = (nextRow - 1) + 0.5f;

                        ShatterRock(r);
                    }

                    if (prevY < -100) return;
                }
                else if (r.State == RockState.Shattering)
                {
                    r.ShatterTimer -= dt;
                    if (r.ShatterTimer <= 0f)
                    {
                        r.State = RockState.Gone;
                    }
                }
            }
        }

        private void ShatterRock(Rock r)
        {
            r.State = RockState.Shattering;
            r.ShatterTimer = 0.45f;
            Sound.Play(SfxType.RockSmash);
            TriggerShake(0.22f, 6.0f);
            SpawnParticles(r.X, r.Y, 18, Color.FromArgb(165, 160, 152), 1.5f, 5.5f, 9.0f, 3.5f, 7.0f);

            int crushCount = r.CrushedEnemies.Count;
            if (crushCount > 0)
            {
                for (int i = 0; i < crushCount; i++)
                {
                    r.CrushedEnemies[i].State = EnemyState.Dead;
                }
                int pts = GameConfig.GetRockCrushScore(crushCount);
                AddScore(pts, r.X, r.Y - 0.5f, Color.Cyan, true);
            }

            RocksFallenThisStage++;
            if (RocksFallenThisStage >= 2 && !BonusSpawnedThisStage)
            {
                SpawnBonusVegetable();
            }
        }

        private void SpawnBonusVegetable()
        {
            BonusSpawnedThisStage = true;
            Bonus.Active = true;
            Bonus.X = GameConfig.CenterCol + 0.5f;
            Bonus.Y = GameConfig.CenterRow + 0.5f;
            Bonus.Round = Round;
            Bonus.Points = GameConfig.GetBonusItemScore(Round);
            Bonus.Name = GameConfig.GetBonusItemName(Round);
            Bonus.Timer = 12.0f;
            SpawnFloatingText(Bonus.X, Bonus.Y - 0.6f, Bonus.Name + "!", Color.LimeGreen, 1.3f);
        }

        private void UpdateBonusItem(float dt)
        {
            if (!Bonus.Active) return;
            Bonus.Timer -= dt;
            if (Bonus.Timer <= 0f)
            {
                Bonus.Active = false;
                return;
            }

            float dx = Player.X - Bonus.X;
            float dy = Player.Y - Bonus.Y;
            if (dx * dx + dy * dy < 0.55f * 0.55f)
            {
                Bonus.Active = false;
                AddScore(Bonus.Points, Bonus.X, Bonus.Y - 0.3f, Color.Yellow, true);
                SpawnParticles(Bonus.X, Bonus.Y, 16, Color.Gold, 1.5f, 4.5f, 2.0f, 3f, 5.5f);
                Sound.Play(SfxType.BonusPickup);
            }
        }

        private int CountLivingEnemies()
        {
            int count = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].State != EnemyState.Dead && Enemies[i].State != EnemyState.Crushed)
                {
                    count++;
                }
            }
            return count;
        }

        private void UpdateEnemies(float dt)
        {
            int aliveCount = CountLivingEnemies();
            float roundSpeedMult = 1.0f + Math.Min(0.55f, (Round - 1) * 0.06f);
            float baseEnemySpeed = 2.45f * roundSpeedMult;

            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i];
                if (e.State == EnemyState.Dead || e.State == EnemyState.Crushed) continue;

                e.AnimTimer += dt * 7.5f;

                // Last enemy switches to Fleeing (unless inflated)
                if (aliveCount == 1 && e.State == EnemyState.Normal)
                {
                    e.State = EnemyState.Fleeing;
                    SpawnFloatingText(e.X, e.Y - 0.5f, "ESCAPE!", Color.Orange, 1.0f);
                }

                // Inflated state: cannot move, slowly deflates
                if (e.State == EnemyState.Inflated)
                {
                    e.DeflateTimer -= dt;
                    if (e.DeflateTimer <= 0f)
                    {
                        e.Inflation--;
                        if (e.Inflation <= 0)
                        {
                            e.Inflation = 0;
                            e.State = (aliveCount == 1) ? EnemyState.Fleeing : EnemyState.Normal;
                        }
                        else
                        {
                            e.DeflateTimer = 1.05f;
                        }
                    }
                    continue;
                }

                // Fygar fire breath telegraph / active pause
                if (e.Type == EnemyType.Fygar && e.State == EnemyState.Normal)
                {
                    if (e.IsFiring)
                    {
                        // Wait until its fire finishes
                        bool stillBurning = false;
                        for (int fi = 0; fi < Fires.Count; fi++)
                        {
                            if (Fires[fi].Owner == e) { stillBurning = true; break; }
                        }
                        if (!stillBurning) e.IsFiring = false;
                        CheckEnemyPlayerCollision(e);
                        continue;
                    }

                    if (e.FireTelegraphTimer > 0f)
                    {
                        e.FireTelegraphTimer -= dt;
                        if (e.FireTelegraphTimer <= 0f)
                        {
                            SpawnFireBreath(e);
                        }
                        CheckEnemyPlayerCollision(e);
                        continue;
                    }

                    e.FireCooldown -= dt;
                    if (e.FireCooldown <= 0f && TryTriggerFygarFire(e))
                    {
                        continue;
                    }
                }

                // Ghost movement (floats through solid dirt)
                if (e.State == EnemyState.Ghost)
                {
                    float targetX = (aliveCount == 1) ? 0.5f : Player.X;
                    float targetY = (aliveCount == 1) ? 1.5f : Player.Y;
                    float vx = targetX - e.X;
                    float vy = targetY - e.Y;
                    float dist = (float)Math.Sqrt(vx * vx + vy * vy);
                    float ghostSpeed = baseEnemySpeed * 0.72f;

                    if (dist > 0.01f)
                    {
                        float step = ghostSpeed * dt;
                        e.X += (vx / dist) * step;
                        e.Y += (vy / dist) * step;
                        e.GhostDistance += step;
                        if (Math.Abs(vx) > 0.05f)
                        {
                            e.FacingHoriz = vx >= 0 ? Direction.Right : Direction.Left;
                        }
                    }

                    e.X = Math.Max(0.5f, Math.Min(GameConfig.Cols - 0.5f, e.X));
                    e.Y = Math.Max(1.5f, Math.Min(GameConfig.Rows - 0.5f, e.Y));
                    e.GhostTimer += dt;

                    // Rematerialize when inside a dug tunnel after sufficient ghost travel
                    bool inOpenTunnel = Map.IsEnemyWalkable(e.TileX, e.TileY, aliveCount == 1);
                    if (e.GhostTimer >= 1.25f && e.GhostDistance >= 1.5f && inOpenTunnel && !CollidesWithSolidRock(e.X, e.Y, 0.3f))
                    {
                        // Snap near tile center for smooth tunnel resume
                        e.X = e.TileX + 0.5f;
                        e.Y = e.TileY + 0.5f;
                        e.State = (aliveCount == 1) ? EnemyState.Fleeing : EnemyState.Normal;
                        e.GhostCooldown = Math.Max(4.5f, 9.5f - Round * 0.45f) + (float)_rng.NextDouble() * 3.5f;
                        e.GhostTimer = 0f;
                        e.GhostDistance = 0f;
                    }

                    if (aliveCount == 1 && e.X <= 0.75f && e.Y <= 1.8f)
                    {
                        e.Escaped = true;
                        e.State = EnemyState.Dead;
                        continue;
                    }

                    CheckEnemyPlayerCollision(e);
                    if (State != GameState.Playing) return;
                    continue;
                }

                // Normal or Fleeing tunnel movement
                bool fleeing = (e.State == EnemyState.Fleeing);
                float moveSpeed = fleeing ? baseEnemySpeed * 1.24f : baseEnemySpeed;
                int goalX = fleeing ? 0 : Player.TileX;
                int goalY = fleeing ? 1 : Player.TileY;

                // At tile center, choose next tunnel direction
                float centerX = e.TileX + 0.5f;
                float centerY = e.TileY + 0.5f;
                float distToCenter = Math.Abs(e.X - centerX) + Math.Abs(e.Y - centerY);

                int dx, dy;
                GameConfig.DirectionToDelta(e.Dir, out dx, out dy);
                bool canKeepGoing = CanEnemyEnterTile(e.TileX + dx, e.TileY + dy, fleeing);

                if (distToCenter < 0.09f || !canKeepGoing)
                {
                    if (distToCenter < 0.09f)
                    {
                        e.X = centerX;
                        e.Y = centerY;
                    }

                    Direction chosen = ChooseEnemyTunnelDirection(e, goalX, goalY, fleeing);
                    if (chosen != Direction.None)
                    {
                        e.Dir = chosen;
                        if (GameConfig.IsHorizontal(chosen)) e.FacingHoriz = chosen;
                        e.StuckTimer = 0f;
                    }
                    else
                    {
                        e.StuckTimer += dt;
                    }
                }

                // Move along current direction
                GameConfig.DirectionToDelta(e.Dir, out dx, out dy);
                if (CanEnemyEnterTile(e.TileX + dx, e.TileY + dy, fleeing) ||
                    (dx != 0 && Math.Sign(centerX - e.X) == dx) ||
                    (dy != 0 && Math.Sign(centerY - e.Y) == dy))
                {
                    e.X += dx * moveSpeed * dt;
                    e.Y += dy * moveSpeed * dt;
                }
                else
                {
                    e.StuckTimer += dt;
                }

                // Check ghost transition
                e.GhostCooldown -= dt;
                if (e.GhostCooldown <= 0f || e.StuckTimer > 1.4f)
                {
                    // Enter ghost mode to tunnel toward player (or surface if fleeing)
                    e.State = EnemyState.Ghost;
                    e.GhostTimer = 0f;
                    e.GhostDistance = 0f;
                    e.StuckTimer = 0f;
                    continue;
                }

                // Check flee escape
                if (fleeing && e.X <= 0.72f && e.Y <= 1.75f)
                {
                    e.Escaped = true;
                    e.State = EnemyState.Dead;
                    continue;
                }

                CheckEnemyPlayerCollision(e);
                if (State != GameState.Playing) return;
            }
        }

        private bool CanEnemyEnterTile(int col, int row, bool allowSurface)
        {
            if (!Map.IsEnemyWalkable(col, row, allowSurface)) return false;
            // Avoid walking straight into idle rocks
            for (int i = 0; i < Rocks.Count; i++)
            {
                Rock r = Rocks[i];
                if ((r.State == RockState.Idle || r.State == RockState.Wobbling) && r.TileX == col && r.TileY == row)
                {
                    return false;
                }
            }
            return true;
        }

        private Direction ChooseEnemyTunnelDirection(Enemy e, int goalX, int goalY, bool allowSurface)
        {
            // First try BFS along dug tunnels
            Direction bfsDir = Map.FindNextStepInTunnels(e.TileX, e.TileY, goalX, goalY, allowSurface);

            List<Direction> valid = new List<Direction>();
            Direction[] all = new Direction[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right };
            for (int i = 0; i < 4; i++)
            {
                int dx, dy;
                GameConfig.DirectionToDelta(all[i], out dx, out dy);
                if (CanEnemyEnterTile(e.TileX + dx, e.TileY + dy, allowSurface))
                {
                    valid.Add(all[i]);
                }
            }

            if (valid.Count == 0) return Direction.None;
            if (valid.Count == 1) return valid[0];

            // Small chance of taking an alternate non-reverse branch so enemies fan out organically
            if (bfsDir != Direction.None && valid.Contains(bfsDir))
            {
                if (allowSurface || _rng.NextDouble() < 0.80)
                {
                    return bfsDir;
                }
            }

            Direction opp = GameConfig.Opposite(e.Dir);
            List<Direction> nonReverse = new List<Direction>();
            for (int i = 0; i < valid.Count; i++)
            {
                if (valid[i] != opp) nonReverse.Add(valid[i]);
            }

            List<Direction> pool = nonReverse.Count > 0 ? nonReverse : valid;
            return pool[_rng.Next(pool.Count)];
        }

        private bool TryTriggerFygarFire(Enemy e)
        {
            // Must be roughly aligned on row with player and facing player (or horizontally open)
            float dy = Math.Abs(Player.Y - e.Y);
            float dx = Player.X - e.X;
            if (dy > 1.1f || Math.Abs(dx) > 4.2f) return false;

            Direction aim = dx >= 0 ? Direction.Right : Direction.Left;
            int stepX = aim == Direction.Right ? 1 : -1;

            // Need at least 1 tile clearance or thin wall toward player
            int nextCol = e.TileX + stepX;
            if (!Map.InBounds(nextCol, e.TileY)) return false;

            e.FacingHoriz = aim;
            e.Dir = aim;
            e.FireTelegraphTimer = 0.52f;
            e.FireCooldown = Math.Max(2.4f, 4.8f - Round * 0.25f) + (float)_rng.NextDouble() * 1.8f;
            return true;
        }

        private void SpawnFireBreath(Enemy e)
        {
            e.IsFiring = true;
            int dx = e.FacingHoriz == Direction.Right ? 1 : -1;

            // Determine max flame length (up to 2.75 tiles, stopped by thick dirt > 0.75 tiles or rock)
            float maxLen = 0.5f;
            float dirtThrough = 0f;
            for (float d = 0.5f; d <= 2.75f; d += 0.2f)
            {
                float px = e.X + dx * d;
                float py = e.Y;
                if (px < 0.2f || px > GameConfig.Cols - 0.2f) break;
                if (CollidesWithSolidRock(px, py, 0.1f)) break;

                int sx = Math.Max(0, Math.Min(Map.SubCols - 1, (int)(px * GameConfig.SubDiv)));
                int sy = Math.Max(0, Math.Min(Map.SubRows - 1, (int)(py * GameConfig.SubDiv)));
                if (py >= GameConfig.SkyRows && !Map.IsSubDug(sx, sy))
                {
                    dirtThrough += 0.2f;
                    if (dirtThrough > 0.75f) break;
                }
                maxLen = d;
            }

            FireBreath fb = new FireBreath();
            fb.Owner = e;
            fb.OriginX = e.X + dx * 0.42f;
            fb.OriginY = e.Y;
            fb.Dir = e.FacingHoriz;
            fb.Length = 0.4f;
            fb.MaxLength = maxLen;
            fb.Timer = 0f;
            fb.Duration = 0.65f;
            Fires.Add(fb);
            Sound.Play(SfxType.FireBreath);
        }

        private void UpdateFires(float dt)
        {
            for (int i = Fires.Count - 1; i >= 0; i--)
            {
                FireBreath fb = Fires[i];
                fb.Timer += dt;
                if (fb.Timer >= fb.Duration || fb.Owner.State != EnemyState.Normal)
                {
                    Fires.RemoveAt(i);
                    continue;
                }

                float expand = Math.Min(1f, fb.Timer / 0.18f);
                fb.Length = fb.MaxLength * expand;

                // Spawn glowing embers
                if (_rng.NextDouble() < 0.45)
                {
                    int dx = fb.Dir == Direction.Right ? 1 : -1;
                    float ex = fb.OriginX + dx * fb.Length * (float)_rng.NextDouble();
                    SpawnParticles(ex, fb.OriginY, 1, Color.OrangeRed, 0.5f, 1.8f, -1.5f, 2f, 4f);
                }

                // Player collision with fire jet
                int dirSign = fb.Dir == Direction.Right ? 1 : -1;
                float minX = Math.Min(fb.OriginX, fb.OriginX + dirSign * fb.Length);
                float maxX = Math.Max(fb.OriginX, fb.OriginX + dirSign * fb.Length);
                if (Player.X >= minX - 0.30f && Player.X <= maxX + 0.30f &&
                    Math.Abs(Player.Y - fb.OriginY) < 0.44f)
                {
                    KillPlayer(false);
                    return;
                }
            }
        }

        private void CheckEnemyPlayerCollision(Enemy e)
        {
            if (e.State == EnemyState.Inflated || e.State == EnemyState.Dead || e.State == EnemyState.Crushed)
            {
                return;
            }
            float dx = Player.X - e.X;
            float dy = Player.Y - e.Y;
            if (dx * dx + dy * dy < 0.56f * 0.56f)
            {
                KillPlayer(false);
            }
        }

        private void KillPlayer(bool flattened)
        {
            if (State != GameState.Playing) return;
            State = GameState.PlayerDying;
            StateTimer = 1.65f;
            Player.DeathTimer = 0f;
            Player.FlattenedByRock = flattened;
            ReleaseHarpoon();
            Sound.Play(SfxType.PlayerDeath);
            TriggerShake(0.25f, 5.5f);
            SpawnParticles(Player.X, Player.Y, 18, Color.White, 1.5f, 5.0f, 3.0f, 3f, 5.5f);
        }

        private void CheckStageClear()
        {
            if (CountLivingEnemies() == 0)
            {
                State = GameState.StageClear;
                StateTimer = 2.0f;
                ReleaseHarpoon();
                Fires.Clear();
                Sound.Play(SfxType.StageClear);
                int stageBonus = 500 * Round;
                AddScore(stageBonus, Player.X, Math.Max(2.0f, Player.Y - 0.8f), Color.Gold, true);
            }
        }

        private void UpdateParticlesAndTexts(float dt)
        {
            for (int i = FloatingTexts.Count - 1; i >= 0; i--)
            {
                FloatingText ft = FloatingTexts[i];
                ft.Timer += dt;
                ft.Y -= 0.75f * dt;
                if (ft.Timer >= ft.Duration)
                {
                    FloatingTexts.RemoveAt(i);
                }
            }

            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                Particle p = Particles[i];
                p.Timer += dt;
                p.Vy += p.Gravity * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                if (p.Timer >= p.Duration)
                {
                    Particles.RemoveAt(i);
                }
            }
        }
    }
}
