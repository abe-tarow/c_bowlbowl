using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DigDug
{
    public class GameRenderer : IDisposable
    {
        private readonly Font _hudLabelFont;
        private readonly Font _hudValueFont;
        private readonly Font _titleFont;
        private readonly Font _subtitleFont;
        private readonly Font _bannerFont;
        private readonly Font _floatFont;
        private readonly Font _smallFont;

        private readonly SolidBrush _hudBgBrush;
        private readonly SolidBrush _skyBrush;
        private readonly SolidBrush _skyHorizonBrush;
        private readonly SolidBrush _grassBrush;
        private readonly SolidBrush _tunnelBrush;
        private readonly SolidBrush[] _layerBrushes;
        private readonly SolidBrush[] _layerDarkBrushes;
        private readonly SolidBrush[] _layerLightBrushes;

        private readonly StringFormat _centerFormat;
        private readonly StringFormat _rightFormat;

        public GameRenderer()
        {
            _hudLabelFont = new Font("Consolas", 10f, FontStyle.Bold);
            _hudValueFont = new Font("Consolas", 15f, FontStyle.Bold);
            _titleFont = new Font("Impact", 46f, FontStyle.Regular);
            _subtitleFont = new Font("Consolas", 13f, FontStyle.Bold);
            _bannerFont = new Font("Consolas", 22f, FontStyle.Bold);
            _floatFont = new Font("Consolas", 11f, FontStyle.Bold);
            _smallFont = new Font("Consolas", 9.5f, FontStyle.Bold);

            _hudBgBrush = new SolidBrush(GameConfig.HudBgColor);
            _skyBrush = new SolidBrush(GameConfig.SkyColor);
            _skyHorizonBrush = new SolidBrush(GameConfig.SkyHorizonColor);
            _grassBrush = new SolidBrush(GameConfig.GrassColor);
            _tunnelBrush = new SolidBrush(GameConfig.TunnelColor);

            _layerBrushes = new SolidBrush[4];
            _layerDarkBrushes = new SolidBrush[4];
            _layerLightBrushes = new SolidBrush[4];
            for (int i = 0; i < 4; i++)
            {
                _layerBrushes[i] = new SolidBrush(GameConfig.LayerColors[i]);
                _layerDarkBrushes[i] = new SolidBrush(GameConfig.LayerDarkColors[i]);
                _layerLightBrushes[i] = new SolidBrush(GameConfig.LayerLightColors[i]);
            }

            _centerFormat = new StringFormat();
            _centerFormat.Alignment = StringAlignment.Center;
            _centerFormat.LineAlignment = StringAlignment.Center;

            _rightFormat = new StringFormat();
            _rightFormat.Alignment = StringAlignment.Far;
            _rightFormat.LineAlignment = StringAlignment.Near;
        }

        public void Render(Graphics g, GameEngine engine)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.Clear(GameConfig.HudBgColor);

            // Screen shake offset
            float shakeX = 0f;
            float shakeY = 0f;
            if (engine.ScreenShakeTimer > 0f)
            {
                double t = engine.TotalTime * 60.0;
                shakeX = (float)(Math.Sin(t * 1.7) * engine.ScreenShakeMagnitude);
                shakeY = (float)(Math.Cos(t * 2.3) * engine.ScreenShakeMagnitude);
            }

            GraphicsState saved = g.Save();
            g.TranslateTransform(shakeX, GameConfig.TopHudHeight + shakeY);

            DrawTerrain(g, engine);
            DrawStageFlowers(g, engine.Round);
            DrawBonusItem(g, engine);
            DrawRocks(g, engine);
            DrawHarpoon(g, engine);
            DrawEnemies(g, engine);
            DrawFires(g, engine);
            if (engine.State != GameState.Title)
            {
                DrawPlayer(g, engine);
            }
            DrawParticles(g, engine);
            DrawFloatingTexts(g, engine);

            g.Restore(saved);

            DrawTopHud(g, engine);
            DrawBottomHud(g, engine);
            DrawOverlays(g, engine);
        }

        private void DrawTerrain(Graphics g, GameEngine engine)
        {
            SmoothingMode prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;

            int ts = GameConfig.TileSize;
            int skyH = GameConfig.SkyRows * ts;

            // Blue arcade sky
            g.FillRectangle(_skyBrush, 0, 0, GameConfig.PlayWidth, skyH);
            g.FillRectangle(_skyHorizonBrush, 0, skyH - 18, GameConfig.PlayWidth, 18);

            // Subtle sky clouds
            using (SolidBrush cloudBrush = new SolidBrush(Color.FromArgb(45, 255, 255, 255)))
            {
                g.FillEllipse(cloudBrush, 36, 12, 62, 18);
                g.FillEllipse(cloudBrush, 52, 6, 44, 18);
                g.FillEllipse(cloudBrush, 200, 16, 74, 18);
                g.FillEllipse(cloudBrush, 218, 10, 48, 16);
            }

            // 4 Ground depth strata
            for (int row = GameConfig.SkyRows; row < GameConfig.Rows; row++)
            {
                int layer = GameConfig.GetDepthLayer(row);
                int y = row * ts;
                g.FillRectangle(_layerBrushes[layer], 0, y, GameConfig.PlayWidth, ts);

                // Subtle stratum border highlight
                if (row == 5 || row == 9 || row == 12)
                {
                    g.FillRectangle(_layerDarkBrushes[layer], 0, y, GameConfig.PlayWidth, 3);
                }

                // Deterministic soil pebbles/texture
                for (int col = 0; col < GameConfig.Cols; col++)
                {
                    int n = engine.Map.GetTileNoise(col, row);
                    int tx = col * ts;
                    int px1 = tx + (n % 26) + 5;
                    int py1 = y + ((n / 7) % 24) + 6;
                    int px2 = tx + ((n / 13) % 24) + 8;
                    int py2 = y + ((n / 29) % 22) + 8;

                    g.FillRectangle(_layerDarkBrushes[layer], px1, py1, 5, 3);
                    g.FillRectangle(_layerLightBrushes[layer], px2, py2, 4, 2);
                }
            }

            // Grass strip along top of earth
            g.FillRectangle(_grassBrush, 0, skyH - 5, GameConfig.PlayWidth, 8);
            using (SolidBrush darkGrass = new SolidBrush(Color.FromArgb(28, 128, 38)))
            {
                g.FillRectangle(darkGrass, 0, skyH + 2, GameConfig.PlayWidth, 3);
            }

            // Carve tunnels using 4x4 sub-cell grid with slight overlap for smooth organic edges
            int subSize = ts / GameConfig.SubDiv; // 10 px
            int startSy = GameConfig.SkyRows * GameConfig.SubDiv;

            // First pass: dark rim around tunnels
            using (SolidBrush rimBrush = new SolidBrush(Color.FromArgb(70, 20, 10, 8)))
            {
                for (int sy = startSy; sy < engine.Map.SubRows; sy++)
                {
                    int py = sy * subSize;
                    for (int sx = 0; sx < engine.Map.SubCols; sx++)
                    {
                        if (engine.Map.IsSubDug(sx, sy))
                        {
                            g.FillRectangle(rimBrush, sx * subSize - 2, py - 2, subSize + 4, subSize + 4);
                        }
                    }
                }
            }

            // Second pass: crisp deep black-navy carved tunnel interior
            for (int sy = startSy; sy < engine.Map.SubRows; sy++)
            {
                int py = sy * subSize;
                for (int sx = 0; sx < engine.Map.SubCols; sx++)
                {
                    if (engine.Map.IsSubDug(sx, sy))
                    {
                        g.FillRectangle(_tunnelBrush, sx * subSize - 1, py - 1, subSize + 2, subSize + 2);
                    }
                }
            }

            // Clear grass directly over the top entrance shaft
            int shaftX = GameConfig.CenterCol * ts;
            g.FillRectangle(_skyHorizonBrush, shaftX + 2, skyH - 6, ts - 4, 8);

            g.SmoothingMode = prevMode;
        }

        private void DrawStageFlowers(Graphics g, int round)
        {
            // Classic Dig Dug stage flowers on top-right sky surface
            int bigFlowers = round / 10;
            int smallFlowers = round % 10;
            float baseY = GameConfig.SkyRows * GameConfig.TileSize - 6;
            float x = GameConfig.PlayWidth - 22;

            using (Pen stemPen = new Pen(Color.FromArgb(60, 210, 75), 2.5f))
            using (SolidBrush whitePetal = new SolidBrush(Color.White))
            using (SolidBrush goldPetal = new SolidBrush(Color.Gold))
            using (SolidBrush redCenter = new SolidBrush(Color.FromArgb(245, 55, 45)))
            {
                for (int i = 0; i < smallFlowers; i++)
                {
                    g.DrawLine(stemPen, x, baseY, x, baseY - 14);
                    g.FillEllipse(whitePetal, x - 6, baseY - 21, 12, 12);
                    g.FillEllipse(redCenter, x - 2.5f, baseY - 17.5f, 5, 5);
                    x -= 18;
                }
                for (int i = 0; i < bigFlowers && x > 320; i++)
                {
                    g.DrawLine(stemPen, x, baseY, x, baseY - 22);
                    g.FillEllipse(goldPetal, x - 9, baseY - 32, 18, 18);
                    g.FillEllipse(redCenter, x - 4, baseY - 27, 8, 8);
                    x -= 24;
                }
            }
        }

        private void DrawRocks(Graphics g, GameEngine engine)
        {
            int ts = GameConfig.TileSize;
            for (int i = 0; i < engine.Rocks.Count; i++)
            {
                Rock r = engine.Rocks[i];
                if (r.State == RockState.Gone) continue;

                float cx = r.X * ts;
                float cy = r.Y * ts;

                if (r.State == RockState.Wobbling)
                {
                    cx += (float)Math.Sin(engine.TotalTime * 52.0) * 3.5f;
                }

                float rad = ts * 0.44f;

                if (r.State == RockState.Shattering)
                {
                    // Cracked splitting boulder halves
                    float split = (0.45f - r.ShatterTimer) * 18f;
                    using (SolidBrush rockBrush = new SolidBrush(Color.FromArgb(148, 144, 138)))
                    using (Pen outline = new Pen(Color.FromArgb(62, 58, 55), 2f))
                    {
                        g.FillPie(rockBrush, cx - rad - split, cy - rad, rad * 2, rad * 2, 90, 180);
                        g.DrawPie(outline, cx - rad - split, cy - rad, rad * 2, rad * 2, 90, 180);
                        g.FillPie(rockBrush, cx - rad + split, cy - rad, rad * 2, rad * 2, -90, 180);
                        g.DrawPie(outline, cx - rad + split, cy - rad, rad * 2, rad * 2, -90, 180);
                    }
                    continue;
                }

                // Faceted arcade boulder
                PointF[] poly = new PointF[]
                {
                    new PointF(cx - rad * 0.72f, cy - rad * 0.85f),
                    new PointF(cx + rad * 0.55f, cy - rad * 0.92f),
                    new PointF(cx + rad * 0.95f, cy - rad * 0.25f),
                    new PointF(cx + rad * 0.80f, cy + rad * 0.78f),
                    new PointF(cx - rad * 0.20f, cy + rad * 0.92f),
                    new PointF(cx - rad * 0.92f, cy + rad * 0.52f),
                    new PointF(cx - rad * 0.95f, cy - rad * 0.30f)
                };

                using (SolidBrush body = new SolidBrush(Color.FromArgb(158, 152, 146)))
                using (SolidBrush shade = new SolidBrush(Color.FromArgb(112, 106, 100)))
                using (SolidBrush hi = new SolidBrush(Color.FromArgb(204, 198, 190)))
                using (Pen border = new Pen(Color.FromArgb(52, 48, 46), 2.2f))
                {
                    g.FillPolygon(body, poly);
                    // Bottom-right shadow facet
                    PointF[] shadowPoly = new PointF[]
                    {
                        new PointF(cx + rad * 0.1f, cy),
                        new PointF(cx + rad * 0.90f, cy - rad * 0.15f),
                        new PointF(cx + rad * 0.78f, cy + rad * 0.75f),
                        new PointF(cx - rad * 0.20f, cy + rad * 0.88f)
                    };
                    g.FillPolygon(shade, shadowPoly);
                    // Top-left specular facet
                    g.FillEllipse(hi, cx - rad * 0.62f, cy - rad * 0.68f, rad * 0.65f, rad * 0.38f);
                    g.DrawPolygon(border, poly);

                    // Warning cracks when wobbling
                    if (r.State == RockState.Wobbling)
                    {
                        using (Pen crack = new Pen(Color.FromArgb(40, 25, 20), 2f))
                        {
                            g.DrawLine(crack, cx - 4, cy - 8, cx + 2, cy);
                            g.DrawLine(crack, cx + 2, cy, cx - 3, cy + 9);
                        }
                    }
                }
            }
        }

        private void DrawHarpoon(Graphics g, GameEngine engine)
        {
            Harpoon h = engine.Harpoon;
            if (!h.Active) return;

            int ts = GameConfig.TileSize;
            float sx = engine.Player.X * ts;
            float sy = engine.Player.Y * ts;
            float tx = h.TipX * ts;
            float ty = h.TipY * ts;

            using (Pen hosePen = new Pen(Color.White, 3.2f))
            using (Pen stripePen = new Pen(Color.FromArgb(230, 50, 50), 1.6f))
            {
                stripePen.DashStyle = DashStyle.Dash;
                g.DrawLine(hosePen, sx, sy, tx, ty);
                g.DrawLine(stripePen, sx, sy, tx, ty);
            }

            // Harpoon spear tip
            int dx, dy;
            GameConfig.DirectionToDelta(h.Dir, out dx, out dy);
            float perpX = -dy;
            float perpY = dx;
            PointF[] tip = new PointF[]
            {
                new PointF(tx + dx * 6f, ty + dy * 6f),
                new PointF(tx - dx * 5f + perpX * 5.5f, ty - dy * 5f + perpY * 5.5f),
                new PointF(tx - dx * 5f - perpX * 5.5f, ty - dy * 5f - perpY * 5.5f)
            };
            using (SolidBrush tipBrush = new SolidBrush(Color.Cyan))
            using (Pen tipOutline = new Pen(Color.Navy, 1.5f))
            {
                g.FillPolygon(tipBrush, tip);
                g.DrawPolygon(tipOutline, tip);
            }
        }

        private void DrawPlayer(Graphics g, GameEngine engine)
        {
            Player p = engine.Player;
            int ts = GameConfig.TileSize;
            float cx = p.X * ts;
            float cy = p.Y * ts;

            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);

            if (engine.State == GameState.PlayerDying)
            {
                if (p.FlattenedByRock)
                {
                    g.ScaleTransform(1.45f, 0.35f);
                }
                else
                {
                    g.RotateTransform(p.DeathTimer * 540f);
                    float shrink = Math.Max(0.25f, 1.0f - p.DeathTimer * 0.45f);
                    g.ScaleTransform(shrink, shrink);
                }
            }
            else
            {
                // Orient sprite cleanly
                if (p.Facing == Direction.Left) g.ScaleTransform(-1f, 1f);
                else if (p.Facing == Direction.Up) g.RotateTransform(-90f);
                else if (p.Facing == Direction.Down) g.RotateTransform(90f);
            }

            float legSwing = (p.MovingDir != Direction.None) ? (float)Math.Sin(p.AnimTimer) * 4.5f : 0f;

            // Blue boots
            using (SolidBrush bootBrush = new SolidBrush(Color.FromArgb(40, 110, 245)))
            using (SolidBrush suitBrush = new SolidBrush(Color.White))
            using (SolidBrush trimBrush = new SolidBrush(Color.FromArgb(52, 138, 255)))
            using (SolidBrush visorBrush = new SolidBrush(Color.FromArgb(245, 58, 46)))
            using (SolidBrush skinBrush = new SolidBrush(Color.FromArgb(255, 212, 174)))
            using (Pen outline = new Pen(Color.FromArgb(24, 34, 64), 2f))
            {
                // Legs
                g.FillEllipse(bootBrush, -9 + legSwing, 8, 9, 8);
                g.FillEllipse(bootBrush, 1 - legSwing, 8, 9, 8);

                // Air pump backpack
                g.FillRectangle(trimBrush, -15, -7, 6, 13);
                g.DrawRectangle(outline, -15, -7, 6, 13);

                // White body suit
                g.FillEllipse(suitBrush, -11, -10, 22, 22);
                g.DrawEllipse(outline, -11, -10, 22, 22);

                // Blue belt & helmet stripe
                g.FillRectangle(trimBrush, -10, 2, 20, 4);
                g.FillRectangle(trimBrush, -7, -14, 14, 6);

                // Helmet dome
                g.FillEllipse(suitBrush, -10, -16, 20, 16);
                g.DrawEllipse(outline, -10, -16, 20, 16);

                // Red visor & eye
                g.FillEllipse(visorBrush, 0, -13, 10, 8);
                g.FillEllipse(skinBrush, 2, -11, 6, 5);
                g.FillEllipse(Brushes.Black, 5, -10, 2.5f, 3f);

                // Digging drill / shovel tip in front when digging
                if (p.IsDigging && engine.State == GameState.Playing)
                {
                    float drillPulse = (float)Math.Sin(p.AnimTimer * 2.0f) * 2.5f;
                    PointF[] drill = new PointF[]
                    {
                        new PointF(18 + drillPulse, 0),
                        new PointF(10, -5),
                        new PointF(10, 5)
                    };
                    using (SolidBrush drillBrush = new SolidBrush(Color.Silver))
                    {
                        g.FillPolygon(drillBrush, drill);
                        g.DrawPolygon(outline, drill);
                    }
                }
            }

            g.Restore(st);
        }

        private void DrawEnemies(Graphics g, GameEngine engine)
        {
            int ts = GameConfig.TileSize;
            for (int i = 0; i < engine.Enemies.Count; i++)
            {
                Enemy e = engine.Enemies[i];
                if (e.State == EnemyState.Dead) continue;

                float cx = e.X * ts;
                float cy = e.Y * ts;

                GraphicsState st = g.Save();
                g.TranslateTransform(cx, cy);

                if (e.State == EnemyState.Crushed)
                {
                    g.ScaleTransform(1.45f, 0.32f);
                }
                else
                {
                    if (e.FacingHoriz == Direction.Left) g.ScaleTransform(-1f, 1f);

                    if (e.State == EnemyState.Inflated)
                    {
                        float scale = 1.0f + e.Inflation * 0.24f;
                        float wobble = (e.Inflation >= 3) ? (float)Math.Sin(engine.TotalTime * 40.0) * 0.06f : 0f;
                        g.ScaleTransform(scale + wobble, scale - wobble);
                    }
                }

                bool ghost = (e.State == EnemyState.Ghost);
                bool fleeingBlink = (e.State == EnemyState.Fleeing && ((int)(engine.TotalTime * 10) % 2 == 0));

                if (e.Type == EnemyType.Pooka)
                {
                    DrawPooka(g, e, ghost, fleeingBlink);
                }
                else
                {
                    DrawFygar(g, e, ghost, fleeingBlink, engine.TotalTime);
                }

                g.Restore(st);
            }
        }

        private void DrawPooka(Graphics g, Enemy e, bool ghost, bool fleeingBlink)
        {
            float step = (float)Math.Sin(e.AnimTimer) * 3.5f;
            int alpha = ghost ? 120 : 255;

            Color bodyCol = fleeingBlink
                ? Color.FromArgb(alpha, 255, 130, 95)
                : (e.Inflation >= 3 ? Color.FromArgb(alpha, 255, 110, 70) : Color.FromArgb(alpha, 232, 46, 36));

            using (SolidBrush body = new SolidBrush(bodyCol))
            using (SolidBrush goggle = new SolidBrush(Color.FromArgb(alpha, 250, 214, 42)))
            using (SolidBrush foot = new SolidBrush(Color.FromArgb(alpha, 245, 168, 40)))
            using (Pen outline = new Pen(Color.FromArgb(alpha, 70, 14, 12), 2f))
            {
                if (!ghost)
                {
                    // Stubby feet
                    g.FillEllipse(foot, -9 + step, 9, 8, 6);
                    g.FillEllipse(foot, 2 - step, 9, 8, 6);
                }

                // Round tomato-red body
                g.FillEllipse(body, -13, -13, 26, 25);
                g.DrawEllipse(outline, -13, -13, 26, 25);

                // Yellow goggles
                g.FillRoundedRectangleCompat(goggle, -10, -8, 22, 10, 4);
                g.DrawRectangle(outline, -10, -8, 22, 10);

                // Expressive eyes (always opaque in Ghost mode!)
                g.FillEllipse(Brushes.White, -7, -6, 7, 7);
                g.FillEllipse(Brushes.White, 2, -6, 7, 7);
                g.FillEllipse(Brushes.Black, -4, -4, 3.2f, 3.5f);
                g.FillEllipse(Brushes.Black, 5, -4, 3.2f, 3.5f);

                // Stress lines at inflation 3
                if (e.Inflation >= 3)
                {
                    using (Pen stress = new Pen(Color.Yellow, 1.8f))
                    {
                        g.DrawLine(stress, -15, -10, -11, -7);
                        g.DrawLine(stress, 15, -10, 11, -7);
                    }
                }
            }
        }

        private void DrawFygar(Graphics g, Enemy e, bool ghost, bool fleeingBlink, float time)
        {
            float step = (float)Math.Sin(e.AnimTimer) * 3.5f;
            int alpha = ghost ? 120 : 255;

            bool telegraph = e.FireTelegraphTimer > 0f;
            bool flash = telegraph && ((int)(time * 18) % 2 == 0);

            Color bodyCol = flash
                ? Color.FromArgb(alpha, 255, 190, 45)
                : (fleeingBlink ? Color.FromArgb(alpha, 130, 245, 155) : Color.FromArgb(alpha, 46, 186, 72));

            using (SolidBrush body = new SolidBrush(bodyCol))
            using (SolidBrush belly = new SolidBrush(Color.FromArgb(alpha, 244, 224, 96)))
            using (SolidBrush spike = new SolidBrush(Color.FromArgb(alpha, 235, 58, 42)))
            using (Pen outline = new Pen(Color.FromArgb(alpha, 16, 62, 26), 2f))
            {
                if (!ghost)
                {
                    // Dragon legs
                    g.FillEllipse(body, -10 + step, 9, 8, 6);
                    g.FillEllipse(body, 2 - step, 9, 8, 6);

                    // Back red spines & small wing
                    PointF[] spines = new PointF[]
                    {
                        new PointF(-15, -4), new PointF(-10, -9), new PointF(-10, 2)
                    };
                    g.FillPolygon(spike, spines);

                    float wingFlap = (float)Math.Sin(e.AnimTimer * 1.4f) * 3f;
                    PointF[] wing = new PointF[]
                    {
                        new PointF(-4, -2),
                        new PointF(-14, -13 + wingFlap),
                        new PointF(-2, -9 + wingFlap * 0.5f)
                    };
                    g.FillPolygon(spike, wing);
                }

                // Dragon torso + snout
                g.FillEllipse(body, -12, -12, 23, 24);
                g.FillEllipse(body, 4, -8, 12, 11);
                g.FillEllipse(belly, -4, 0, 11, 10);
                g.DrawEllipse(outline, -12, -12, 23, 24);

                // Glowing fire mouth warning
                if (telegraph || e.IsFiring)
                {
                    g.FillEllipse(Brushes.OrangeRed, 10, -4, 7, 6);
                    g.FillEllipse(Brushes.Yellow, 12, -3, 4, 4);
                }

                // Eyes (always vivid in ghost mode)
                g.FillEllipse(Brushes.White, 0, -10, 7, 7);
                g.FillEllipse(Brushes.Black, 3, -8, 3.2f, 3.2f);
            }
        }

        private void DrawFires(Graphics g, GameEngine engine)
        {
            int ts = GameConfig.TileSize;
            for (int i = 0; i < engine.Fires.Count; i++)
            {
                FireBreath fb = engine.Fires[i];
                float ox = fb.OriginX * ts;
                float oy = fb.OriginY * ts;
                int sign = fb.Dir == Direction.Right ? 1 : -1;
                float lenPx = fb.Length * ts;
                float flicker = (float)Math.Sin(engine.TotalTime * 48.0 + i) * 4f;

                PointF[] outer = new PointF[]
                {
                    new PointF(ox, oy - 5),
                    new PointF(ox + sign * lenPx, oy - 14 - flicker),
                    new PointF(ox + sign * (lenPx + 10), oy),
                    new PointF(ox + sign * lenPx, oy + 14 + flicker),
                    new PointF(ox, oy + 5)
                };
                PointF[] inner = new PointF[]
                {
                    new PointF(ox, oy - 3),
                    new PointF(ox + sign * lenPx * 0.78f, oy - 8),
                    new PointF(ox + sign * (lenPx * 0.85f), oy),
                    new PointF(ox + sign * lenPx * 0.78f, oy + 8),
                    new PointF(ox, oy + 3)
                };

                using (SolidBrush red = new SolidBrush(Color.FromArgb(230, 255, 68, 18)))
                using (SolidBrush yellow = new SolidBrush(Color.FromArgb(245, 255, 224, 58)))
                {
                    g.FillPolygon(red, outer);
                    g.FillPolygon(yellow, inner);
                }
            }
        }

        private void DrawBonusItem(Graphics g, GameEngine engine)
        {
            if (!engine.Bonus.Active) return;

            int ts = GameConfig.TileSize;
            float cx = engine.Bonus.X * ts;
            float cy = engine.Bonus.Y * ts + (float)Math.Sin(engine.TotalTime * 6.0) * 2.5f;

            // Blink when almost expired
            if (engine.Bonus.Timer < 2.5f && ((int)(engine.TotalTime * 12) % 2 == 0))
            {
                return;
            }

            // Soft golden aura
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(55, 255, 235, 80)))
            {
                g.FillEllipse(glow, cx - 18, cy - 18, 36, 36);
            }

            int r = engine.Bonus.Round;
            using (SolidBrush green = new SolidBrush(Color.FromArgb(50, 210, 75)))
            using (Pen outline = new Pen(Color.FromArgb(30, 20, 15), 1.8f))
            {
                if (r == 1)
                {
                    // Carrot
                    PointF[] body = new PointF[] { new PointF(cx - 7, cy - 5), new PointF(cx + 7, cy - 5), new PointF(cx, cy + 13) };
                    g.FillPolygon(Brushes.DarkOrange, body);
                    g.DrawPolygon(outline, body);
                    g.FillEllipse(green, cx - 6, cy - 13, 12, 9);
                }
                else if (r == 2)
                {
                    // Turnip
                    g.FillEllipse(Brushes.WhiteSmoke, cx - 10, cy - 5, 20, 18);
                    g.DrawEllipse(outline, cx - 10, cy - 5, 20, 18);
                    g.FillEllipse(green, cx - 7, cy - 14, 14, 10);
                }
                else if (r == 3)
                {
                    // Mushroom
                    g.FillRectangle(Brushes.Bisque, cx - 4, cy, 8, 11);
                    g.FillPie(Brushes.Crimson, cx - 12, cy - 11, 24, 20, 180, 180);
                    g.FillEllipse(Brushes.White, cx - 6, cy - 8, 4, 4);
                    g.FillEllipse(Brushes.White, cx + 2, cy - 7, 4, 4);
                }
                else if (r == 5)
                {
                    // Eggplant
                    g.FillEllipse(Brushes.MediumPurple, cx - 8, cy - 6, 16, 20);
                    g.DrawEllipse(outline, cx - 8, cy - 6, 16, 20);
                    g.FillEllipse(green, cx - 6, cy - 12, 12, 8);
                }
                else
                {
                    // Golden / crimson arcade fruit
                    Color c = (r % 2 == 0) ? Color.FromArgb(72, 208, 62) : Color.FromArgb(242, 62, 54);
                    using (SolidBrush b = new SolidBrush(c))
                    {
                        g.FillEllipse(b, cx - 10, cy - 8, 20, 19);
                        g.DrawEllipse(outline, cx - 10, cy - 8, 20, 19);
                        g.FillEllipse(green, cx - 5, cy - 14, 10, 7);
                    }
                }
            }
        }

        private void DrawParticles(Graphics g, GameEngine engine)
        {
            int ts = GameConfig.TileSize;
            for (int i = 0; i < engine.Particles.Count; i++)
            {
                Particle p = engine.Particles[i];
                float life = 1f - (p.Timer / p.Duration);
                int alpha = Math.Max(0, Math.Min(255, (int)(life * 255)));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, p.Color)))
                {
                    float px = p.X * ts - p.Size * 0.5f;
                    float py = p.Y * ts - p.Size * 0.5f;
                    g.FillRectangle(b, px, py, p.Size, p.Size);
                }
            }
        }

        private void DrawFloatingTexts(Graphics g, GameEngine engine)
        {
            int ts = GameConfig.TileSize;
            for (int i = 0; i < engine.FloatingTexts.Count; i++)
            {
                FloatingText ft = engine.FloatingTexts[i];
                float px = ft.X * ts;
                float py = ft.Y * ts;
                g.DrawString(ft.Text, _floatFont, Brushes.Black, px + 1.5f, py + 1.5f, _centerFormat);
                using (SolidBrush b = new SolidBrush(ft.Color))
                {
                    g.DrawString(ft.Text, _floatFont, b, px, py, _centerFormat);
                }
            }
        }

        private void DrawTopHud(Graphics g, GameEngine engine)
        {
            g.FillRectangle(_hudBgBrush, 0, 0, GameConfig.ClientWidth, GameConfig.TopHudHeight);

            using (Pen sep = new Pen(Color.FromArgb(45, 55, 85), 2f))
            {
                g.DrawLine(sep, 0, GameConfig.TopHudHeight - 1, GameConfig.ClientWidth, GameConfig.TopHudHeight - 1);
            }

            // 1UP Score
            g.DrawString("1UP", _hudLabelFont, Brushes.OrangeRed, 16, 6);
            g.DrawString(engine.Score.ToString("D6"), _hudValueFont, Brushes.White, 16, 22);

            // HIGH SCORE
            g.DrawString("HIGH SCORE", _hudLabelFont, Brushes.Gold, GameConfig.ClientWidth * 0.5f, 13, _centerFormat);
            g.DrawString(engine.HighScore.ToString("D6"), _hudValueFont, Brushes.White, GameConfig.ClientWidth * 0.5f, 34, _centerFormat);

            // ROUND
            g.DrawString("ROUND", _hudLabelFont, Brushes.DeepSkyBlue, GameConfig.ClientWidth - 16, 6, _rightFormat);
            g.DrawString(engine.Round.ToString("D2"), _hudValueFont, Brushes.White, GameConfig.ClientWidth - 16, 22, _rightFormat);
        }

        private void DrawBottomHud(Graphics g, GameEngine engine)
        {
            int y = GameConfig.TopHudHeight + GameConfig.PlayHeight;
            g.FillRectangle(_hudBgBrush, 0, y, GameConfig.ClientWidth, GameConfig.BottomHudHeight);

            using (Pen sep = new Pen(Color.FromArgb(45, 55, 85), 2f))
            {
                g.DrawLine(sep, 0, y, GameConfig.ClientWidth, y);
            }

            // Draw remaining life icons (Taizo helmets)
            int displayLives = Math.Max(0, engine.Lives - 1);
            for (int i = 0; i < displayLives; i++)
            {
                float lx = 24 + i * 30;
                float ly = y + 22;
                g.FillEllipse(Brushes.White, lx - 9, ly - 9, 18, 18);
                g.FillRectangle(Brushes.DodgerBlue, lx - 6, ly - 10, 12, 4);
                g.FillEllipse(Brushes.OrangeRed, lx, ly - 5, 8, 6);
            }

            // Control & audio hints on right
            string soundTag = engine.Sound.Muted ? "[M] SFX:OFF" : "[M] SFX:ON ";
            string hint = "ARROWS/WASD:Move  SPACE:Pump  P:Pause  " + soundTag;
            g.DrawString(hint, _smallFont, Brushes.LightGray, GameConfig.ClientWidth - 10, y + 14, _rightFormat);
        }

        private void DrawOverlays(Graphics g, GameEngine engine)
        {
            float cx = GameConfig.ClientWidth * 0.5f;
            float cy = GameConfig.TopHudHeight + GameConfig.PlayHeight * 0.45f;

            if (engine.State == GameState.Title)
            {
                using (SolidBrush dim = new SolidBrush(Color.FromArgb(182, 8, 10, 22)))
                {
                    g.FillRectangle(dim, 0, GameConfig.TopHudHeight, GameConfig.PlayWidth, GameConfig.PlayHeight);
                }

                // Retro layered logo
                g.DrawString("DIG DUG", _titleFont, Brushes.Black, cx + 4, cy - 116, _centerFormat);
                g.DrawString("DIG DUG", _titleFont, Brushes.OrangeRed, cx, cy - 120, _centerFormat);
                g.DrawString("WINDOWS EDITION", _subtitleFont, Brushes.Gold, cx, cy - 72, _centerFormat);

                // Character Legend Box
                RectangleF box = new RectangleF(cx - 195, cy - 40, 390, 152);
                using (SolidBrush boxBg = new SolidBrush(Color.FromArgb(205, 18, 22, 42)))
                using (Pen boxBorder = new Pen(Color.FromArgb(90, 140, 240), 2f))
                {
                    g.FillRectangle(boxBg, box);
                    g.DrawRectangle(boxBorder, box.X, box.Y, box.Width, box.Height);
                }

                g.DrawString("HOW TO PLAY", _subtitleFont, Brushes.DeepSkyBlue, cx, cy - 22, _centerFormat);
                g.DrawString("• Arrow Keys / WASD : Dig & Move", _smallFont, Brushes.White, cx, cy + 4, _centerFormat);
                g.DrawString("• SPACE / Z : Shoot & Pump Enemies (4x = POP!)", _smallFont, Brushes.White, cx, cy + 26, _centerFormat);
                g.DrawString("• Drop Rocks on Enemies for 1000~8000 Bonus!", _smallFont, Brushes.Cyan, cx, cy + 48, _centerFormat);
                g.DrawString("• Horizontal Fygar Pump = 2x Score! Watch Fire!", _smallFont, Brushes.Khaki, cx, cy + 70, _centerFormat);
                g.DrawString("• Drop 2 Rocks to Spawn Center Bonus Veggie!", _smallFont, Brushes.LightGreen, cx, cy + 92, _centerFormat);

                if (((int)(engine.TotalTime * 2.6) % 2) == 0)
                {
                    g.DrawString("PRESS ENTER OR SPACE TO START", _subtitleFont, Brushes.Yellow, cx, cy + 150, _centerFormat);
                }
            }
            else if (engine.State == GameState.StageIntro)
            {
                DrawCenterBanner(g, cx, cy, "ROUND " + engine.Round, "READY!", Color.Gold, Color.White);
            }
            else if (engine.State == GameState.Paused)
            {
                DrawCenterBanner(g, cx, cy, "PAUSED", "Press P or ESC to Resume", Color.DeepSkyBlue, Color.LightGray);
            }
            else if (engine.State == GameState.StageClear)
            {
                DrawCenterBanner(g, cx, cy, "ROUND " + engine.Round + " CLEAR!", "STAGE BONUS +" + (500 * engine.Round), Color.LimeGreen, Color.Gold);
            }
            else if (engine.State == GameState.GameOver)
            {
                DrawCenterBanner(g, cx, cy, "GAME OVER", "FINAL SCORE: " + engine.Score + "   (ENTER to Retry)", Color.OrangeRed, Color.Yellow);
            }
        }

        private void DrawCenterBanner(Graphics g, float cx, float cy, string title, string subtitle, Color titleColor, Color subColor)
        {
            RectangleF rect = new RectangleF(cx - 210, cy - 52, 420, 104);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(220, 10, 12, 26)))
            using (Pen border = new Pen(titleColor, 2.5f))
            using (SolidBrush tb = new SolidBrush(titleColor))
            using (SolidBrush sb = new SolidBrush(subColor))
            {
                g.FillRectangle(bg, rect);
                g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
                g.DrawString(title, _bannerFont, tb, cx, cy - 16, _centerFormat);
                g.DrawString(subtitle, _subtitleFont, sb, cx, cy + 24, _centerFormat);
            }
        }

        public void Dispose()
        {
            _hudLabelFont.Dispose();
            _hudValueFont.Dispose();
            _titleFont.Dispose();
            _subtitleFont.Dispose();
            _bannerFont.Dispose();
            _floatFont.Dispose();
            _smallFont.Dispose();

            _hudBgBrush.Dispose();
            _skyBrush.Dispose();
            _skyHorizonBrush.Dispose();
            _grassBrush.Dispose();
            _tunnelBrush.Dispose();
            for (int i = 0; i < 4; i++)
            {
                _layerBrushes[i].Dispose();
                _layerDarkBrushes[i].Dispose();
                _layerLightBrushes[i].Dispose();
            }
            _centerFormat.Dispose();
            _rightFormat.Dispose();
        }
    }

    internal static class GraphicsExtensions
    {
        public static void FillRoundedRectangleCompat(this Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                float d = r * 2f;
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
    }
}
