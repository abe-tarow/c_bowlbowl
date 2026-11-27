using System;
using System.Drawing;
using System.Windows.Forms;

namespace DigDug
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--selftest")
            {
                return RunSelfTest();
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new GameForm());
            return 0;
        }

        // Headless automated verification of core Dig Dug game mechanics & renderer
        private static int RunSelfTest()
        {
            try
            {
                GameEngine engine = new GameEngine(true);
                InputState input = new InputState();

                // 1. Start game and finish stage intro
                engine.StartNewGame();
                Assert(engine.State == GameState.StageIntro, "Expected StageIntro after StartNewGame");
                for (int i = 0; i < 100; i++) engine.Update(0.02f, input);
                Assert(engine.State == GameState.Playing, "Expected Playing after StageIntro");
                Assert(engine.Enemies.Count == 4, "Round 1 should spawn 4 enemies");
                Assert(engine.Rocks.Count == 3, "Round 1 should spawn 3 rocks");

                // 2. Digging dirt grants points and carves tiles
                int startScore = engine.Score;
                float startX = engine.Player.X;
                input.Right = true;
                input.LastDirPressed = Direction.Right;
                for (int i = 0; i < 80; i++) engine.Update(0.02f, input);
                input.Right = false;
                Assert(engine.Player.X > startX + 1.5f, "Player should move right and dig");
                Assert(engine.Score > startScore, "Digging new dirt should add points");

                // 3. Harpoon pump kills enemy in 4 pumps with double horizontal Fygar score
                Enemy target = engine.Enemies[0];
                target.Type = EnemyType.Fygar;
                target.State = EnemyState.Normal;
                target.X = engine.Player.X + 1.4f;
                target.Y = engine.Player.Y;
                engine.Map.CarveTile(target.TileX, target.TileY);
                engine.Player.Facing = Direction.Right;

                int scoreBeforePump = engine.Score;
                input.PumpJustPressed = true;
                input.PumpHeld = true;
                for (int i = 0; i < 120 && target.State != EnemyState.Dead; i++)
                {
                    engine.Update(0.02f, input);
                    if (i % 8 == 0) input.PumpJustPressed = true;
                }
                input.PumpHeld = false;
                Assert(target.State == EnemyState.Dead, "Target Fygar should pop after 4 pumps");
                Assert(engine.Score - scoreBeforePump >= 400, "Horizontal Fygar kill should award doubled points");

                // 4. Rock falls when tile below is dug, crushes enemy underneath for 1000+ bonus
                Rock rock = engine.Rocks[0];
                Enemy victim = engine.Enemies[1];
                victim.State = EnemyState.Normal;
                victim.X = rock.X;
                victim.Y = rock.Y + 2.0f;
                engine.Map.CarveRect(rock.TileX, rock.TileY + 1, rock.TileX, rock.TileY + 4);
                // Keep player safely away from rock
                engine.Player.X = 12.5f;
                engine.Player.Y = 1.5f;

                int scoreBeforeRock = engine.Score;
                for (int i = 0; i < 180 && rock.State != RockState.Gone; i++)
                {
                    engine.Update(0.02f, input);
                }
                Assert(rock.State == RockState.Gone || rock.State == RockState.Shattering, "Rock should fall and shatter");
                Assert(victim.State == EnemyState.Dead, "Victim under rock should be crushed");
                Assert(engine.Score - scoreBeforeRock >= 1000, "Rock crush should award at least 1000 bonus");

                // 5. Dropping a second rock spawns the bonus vegetable
                Rock rock2 = engine.Rocks[1];
                engine.Map.CarveRect(rock2.TileX, rock2.TileY + 1, rock2.TileX, rock2.TileY + 3);
                for (int i = 0; i < 180 && !engine.BonusSpawnedThisStage; i++)
                {
                    engine.Update(0.02f, input);
                }
                Assert(engine.BonusSpawnedThisStage && engine.Bonus.Active, "Dropping 2 rocks should spawn bonus vegetable");

                // 6. Verify GDI+ renderer draws all states without throwing
                using (Bitmap bmp = new Bitmap(GameConfig.ClientWidth, GameConfig.ClientHeight))
                using (Graphics g = Graphics.FromImage(bmp))
                using (GameRenderer renderer = new GameRenderer())
                {
                    renderer.Render(g, engine);
                }

                // 7. Clearing remaining enemies triggers StageClear -> Round 2
                for (int i = 0; i < engine.Enemies.Count; i++)
                {
                    engine.Enemies[i].State = EnemyState.Dead;
                }
                engine.Update(0.02f, input);
                Assert(engine.State == GameState.StageClear, "Expected StageClear when all enemies dead");
                for (int i = 0; i < 140; i++) engine.Update(0.02f, input);
                Assert(engine.Round == 2, "Expected transition to Round 2 after StageClear");

                Console.WriteLine("SELFTEST PASSED: Digging, Pump/Pop, Rock Crush, Bonus Veggie, Renderer, Stage Progression OK.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELFTEST FAILED: " + ex.ToString());
                return 1;
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("Assertion failed: " + message);
        }
    }
}
