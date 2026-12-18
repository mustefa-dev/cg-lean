using System.Numerics;
using Raylib_cs;

namespace CloudGaming.NeonOrbit;

internal static class Program
{
    private static int Main(string[] args)
    {
        var screenshot = args.SkipWhile(a => a != "--screenshot").Skip(1).FirstOrDefault();
        var windowed = screenshot != null || args.Contains("--windowed");
        var flags = ConfigFlags.VSyncHint | ConfigFlags.Msaa4xHint;
        if (screenshot != null) flags |= ConfigFlags.HiddenWindow;
        Raylib.SetConfigFlags(flags);
        Raylib.InitWindow(1920, 1080, "Neon Orbit");
        var width = 1920;
        var height = 1080;
        if (!windowed)
        {
            var monitor = Raylib.GetCurrentMonitor();
            width = Math.Max(640, Raylib.GetMonitorWidth(monitor));
            height = Math.Max(360, Raylib.GetMonitorHeight(monitor));
            Raylib.SetWindowSize(width, height);
            Raylib.ToggleBorderlessWindowed();
            Raylib.SetWindowState(ConfigFlags.TopmostWindow);
        }
        Raylib.SetTargetFPS(60);
        Raylib.HideCursor();
        var game = new Game(width, height, screenshot != null);
        var frames = 0;
        while (!Raylib.WindowShouldClose())
        {
            game.Update(Math.Min(Raylib.GetFrameTime(), 0.05f));
            Raylib.BeginDrawing();
            game.Draw();
            Raylib.EndDrawing();
            if (screenshot != null && ++frames == 120)
            {
                Raylib.TakeScreenshot(screenshot);
                break;
            }
        }
        Raylib.CloseWindow();
        return 0;
    }
}

internal enum Phase
{
    Title,
    Playing,
    Over
}

internal sealed class Game
{
    private static readonly Color Background = new(8, 10, 22, 255);
    private static readonly Color Cyan = new(56, 232, 255, 255);
    private static readonly Color Pink = new(255, 64, 170, 255);
    private static readonly Color Amber = new(255, 176, 0, 255);
    private static readonly Color Green = new(74, 222, 128, 255);
    private static readonly Color White = new(240, 244, 255, 255);
    private static readonly Color Dim = new(140, 150, 180, 255);

    private readonly int width;
    private readonly int height;
    private readonly float scale;
    private readonly Random random = new(7);
    private readonly List<Star> stars = [];
    private readonly List<Orb> orbs = [];
    private readonly List<Rock> rocks = [];
    private readonly List<Spark> sparks = [];
    private readonly Queue<float> frameTimes = new();
    private Phase phase;
    private Vector2 ship;
    private Vector2 velocity;
    private float rockTimer;
    private float invulnerable;
    private float time;
    private float shake;
    private float inputFlash;
    private int score;
    private int best;
    private int lives;
    private bool showPanel;
    private string inputSource = "none yet";

    public Game(int width, int height, bool demo)
    {
        this.width = width;
        this.height = height;
        scale = height / 1080f;
        for (var i = 0; i < 420; i++)
        {
            var layer = i % 3;
            stars.Add(new Star(new Vector2(random.NextSingle() * width, random.NextSingle() * height), layer));
        }
        Reset();
        if (demo)
        {
            phase = Phase.Playing;
            score = 340;
            inputSource = "Gamepad";
            for (var i = 0; i < 6; i++) rocks.Add(NewRock(random.NextSingle() * width));
        }
    }

    private void Reset()
    {
        ship = new Vector2(width * 0.25f, height * 0.5f);
        velocity = Vector2.Zero;
        orbs.Clear();
        rocks.Clear();
        sparks.Clear();
        for (var i = 0; i < 6; i++) orbs.Add(NewOrb());
        score = 0;
        lives = 3;
        invulnerable = 2;
        rockTimer = 0;
    }

    private Orb NewOrb() => new(new Vector2(width * (0.15f + random.NextSingle() * 0.8f), height * (0.12f + random.NextSingle() * 0.76f)), random.NextSingle() * MathF.Tau);

    private Rock NewRock(float x)
    {
        var radius = (24 + random.NextSingle() * 46) * scale;
        var speed = (220 + random.NextSingle() * 260 + score * 0.6f) * scale;
        return new Rock(new Vector2(x, random.NextSingle() * height), new Vector2(-speed, (random.NextSingle() - 0.5f) * 160 * scale), radius, random.NextSingle() * MathF.Tau, (random.NextSingle() - 0.5f) * 2);
    }

    public void Update(float dt)
    {
        time += dt;
        frameTimes.Enqueue(dt);
        while (frameTimes.Count > 60) frameTimes.Dequeue();
        inputFlash = MathF.Max(0, inputFlash - dt * 4);
        shake = MathF.Max(0, shake - dt * 3);
        foreach (var star in stars)
        {
            star.Position.X -= (40 + star.Layer * 90) * scale * dt;
            if (star.Position.X < 0) star.Position = new Vector2(width, random.NextSingle() * height);
        }
        var input = ReadInput(out var start);
        if (Raylib.IsKeyPressed(KeyboardKey.F1) || Raylib.IsGamepadButtonPressed(0, GamepadButton.MiddleLeft)) showPanel = !showPanel;
        if (phase != Phase.Playing)
        {
            if (start)
            {
                Reset();
                phase = Phase.Playing;
            }
            UpdateSparks(dt);
            return;
        }
        var boost = Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceLeft) ? 1.7f : 1f;
        velocity += input * 2600 * scale * boost * dt;
        velocity *= MathF.Pow(0.04f, dt);
        ship += velocity * dt;
        ship = Vector2.Clamp(ship, new Vector2(30 * scale), new Vector2(width - 30 * scale, height - 30 * scale));
        invulnerable = MathF.Max(0, invulnerable - dt);
        for (var i = 0; i < orbs.Count; i++)
        {
            if (Vector2.Distance(orbs[i].Position, ship) < 42 * scale)
            {
                score += 10;
                Burst(orbs[i].Position, Cyan, 18);
                orbs[i] = NewOrb();
            }
        }
        rockTimer -= dt;
        if (rockTimer <= 0)
        {
            rocks.Add(NewRock(width + 80 * scale));
            rockTimer = MathF.Max(0.28f, 0.95f - score / 2000f);
        }
        foreach (var rock in rocks)
        {
            rock.Position += rock.Velocity * dt;
            rock.Angle += rock.Spin * dt;
            if (invulnerable <= 0 && Vector2.Distance(rock.Position, ship) < rock.Radius + 18 * scale)
            {
                lives--;
                invulnerable = 2;
                shake = 1;
                Burst(ship, Pink, 40);
                if (lives <= 0)
                {
                    best = Math.Max(best, score);
                    phase = Phase.Over;
                }
            }
        }
        rocks.RemoveAll(r => r.Position.X < -120 * scale);
        UpdateSparks(dt);
    }

    private Vector2 ReadInput(out bool start)
    {
        var direction = Vector2.Zero;
        if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A)) direction.X -= 1;
        if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D)) direction.X += 1;
        if (Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W)) direction.Y -= 1;
        if (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S)) direction.Y += 1;
        start = Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space);
        if (direction != Vector2.Zero || Raylib.GetKeyPressed() != 0) Mark("Keyboard");
        if (Raylib.IsMouseButtonDown(MouseButton.Left))
        {
            var toward = Raylib.GetMousePosition() - ship;
            if (toward.Length() > 12 * scale) direction = Vector2.Normalize(toward);
            if (Raylib.IsMouseButtonPressed(MouseButton.Left)) start = true;
            Mark("Mouse");
        }
        if (Raylib.IsGamepadAvailable(0))
        {
            var stick = new Vector2(Raylib.GetGamepadAxisMovement(0, GamepadAxis.LeftX), Raylib.GetGamepadAxisMovement(0, GamepadAxis.LeftY));
            if (stick.Length() > 0.2f)
            {
                direction = stick;
                Mark("Gamepad");
            }
            if (Raylib.IsGamepadButtonPressed(0, GamepadButton.RightFaceDown) || Raylib.IsGamepadButtonPressed(0, GamepadButton.MiddleRight))
            {
                start = true;
                Mark("Gamepad");
            }
        }
        if (start) inputFlash = 1;
        return direction.Length() > 1 ? Vector2.Normalize(direction) : direction;
    }

    private void Mark(string source)
    {
        if (source != inputSource || inputFlash < 0.3f) inputFlash = 1;
        inputSource = source;
    }

    private void Burst(Vector2 at, Color color, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = random.NextSingle() * MathF.Tau;
            var speed = (120 + random.NextSingle() * 420) * scale;
            sparks.Add(new Spark(at, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed, 0.7f + random.NextSingle() * 0.5f, color));
        }
    }

    private void UpdateSparks(float dt)
    {
        foreach (var spark in sparks)
        {
            spark.Position += spark.Velocity * dt;
            spark.Velocity *= MathF.Pow(0.2f, dt);
            spark.Life -= dt;
        }
        sparks.RemoveAll(s => s.Life <= 0);
    }

    public void Draw()
    {
        Raylib.ClearBackground(Background);
        var offset = shake > 0 ? new Vector2((random.NextSingle() - 0.5f) * 18 * shake, (random.NextSingle() - 0.5f) * 18 * shake) * scale : Vector2.Zero;
        foreach (var star in stars)
        {
            var alpha = 0.25f + star.Layer * 0.3f;
            Raylib.DrawCircleV(star.Position + offset, (1 + star.Layer) * scale, Raylib.Fade(White, alpha));
        }
        DrawGrid(offset);
        foreach (var orb in orbs)
        {
            var pulse = 1 + MathF.Sin(time * 5 + orb.Phase) * 0.18f;
            var p = orb.Position + offset;
            Raylib.DrawCircleGradient((int)p.X, (int)p.Y, 34 * scale * pulse, Raylib.Fade(Cyan, 0.45f), Raylib.Fade(Cyan, 0));
            Raylib.DrawCircleV(p, 11 * scale * pulse, Cyan);
        }
        foreach (var rock in rocks)
        {
            var p = rock.Position + offset;
            Raylib.DrawPoly(p, 7, rock.Radius, rock.Angle * 57.3f, new Color(70, 40, 90, 255));
            Raylib.DrawPolyLinesEx(p, 7, rock.Radius, rock.Angle * 57.3f, 3 * scale, Pink);
        }
        foreach (var spark in sparks) Raylib.DrawCircleV(spark.Position + offset, 3 * scale, Raylib.Fade(spark.Color, Math.Clamp(spark.Life, 0, 1)));
        if (phase == Phase.Playing) DrawShip(ship + offset);
        DrawHud();
        if (phase == Phase.Title) DrawCenter("NEON ORBIT", "Collect the blue orbs, dodge the pink rocks", "Press ENTER, SPACE, click, or A on a gamepad to start");
        if (phase == Phase.Over) DrawCenter("GAME OVER", $"Score {score}   Best {best}", "Press ENTER, SPACE, click, or A to play again");
        if (showPanel)
        {
            DrawTestPanel();
            DrawSweep();
        }
    }

    private void DrawGrid(Vector2 offset)
    {
        var spacing = 120 * scale;
        var shift = time * 60 * scale % spacing;
        var color = new Color(40, 60, 120, 60);
        for (var x = -shift; x < width; x += spacing) Raylib.DrawLineEx(new Vector2(x, 0) + offset, new Vector2(x, height) + offset, 1, color);
        for (var y = 0f; y < height; y += spacing) Raylib.DrawLineEx(new Vector2(0, y) + offset, new Vector2(width, y) + offset, 1, color);
    }

    private void DrawShip(Vector2 p)
    {
        if (invulnerable > 0 && (int)(time * 12) % 2 == 0) return;
        var angle = MathF.Atan2(velocity.Y, Math.Max(velocity.X, 60 * scale));
        Vector2 Rot(float x, float y) => p + Vector2.Transform(new Vector2(x, y) * scale, Matrix3x2.CreateRotation(angle));
        Raylib.DrawCircleGradient((int)p.X, (int)p.Y, 46 * scale, Raylib.Fade(Amber, 0.3f), Raylib.Fade(Amber, 0));
        Raylib.DrawTriangle(Rot(30, 0), Rot(-20, -18), Rot(-20, 18), Amber);
        Raylib.DrawTriangle(Rot(-20, -10), Rot(-36 - MathF.Sin(time * 40) * 6, 0), Rot(-20, 10), Pink);
    }

    private void DrawHud()
    {
        var s = (int)(34 * scale);
        Raylib.DrawText($"SCORE {score}", (int)(40 * scale), (int)(30 * scale), s, White);
        Raylib.DrawText($"BEST {Math.Max(best, score)}", (int)(40 * scale), (int)(74 * scale), (int)(22 * scale), Dim);
        for (var i = 0; i < lives; i++) Raylib.DrawCircleV(new Vector2((52 + i * 34) * scale, 128 * scale), 11 * scale, Amber);
    }

    private void DrawCenter(string title, string line1, string line2)
    {
        Raylib.DrawRectangle(0, 0, width, height, Raylib.Fade(Background, 0.55f));
        var t = (int)(130 * scale);
        var tw = Raylib.MeasureText(title, t);
        Raylib.DrawText(title, (width - tw) / 2 + 4, (int)(height * 0.32f) + 4, t, Pink);
        Raylib.DrawText(title, (width - tw) / 2, (int)(height * 0.32f), t, Cyan);
        var m = (int)(36 * scale);
        Raylib.DrawText(line1, (width - Raylib.MeasureText(line1, m)) / 2, (int)(height * 0.52f), m, White);
        var blink = 0.55f + MathF.Sin(time * 4) * 0.45f;
        Raylib.DrawText(line2, (width - Raylib.MeasureText(line2, m)) / 2, (int)(height * 0.6f), m, Raylib.Fade(Amber, blink));
        var c = (int)(24 * scale);
        const string controls = "Move: WASD / arrows / left stick / hold mouse     Boost: Shift / X     Test panel: F1 / Back     Quit: Esc";
        Raylib.DrawText(controls, (width - Raylib.MeasureText(controls, c)) / 2, (int)(height * 0.72f), c, Dim);
    }

    private void DrawTestPanel()
    {
        var w = 400 * scale;
        var x = width - w - 30 * scale;
        var y = 30 * scale;
        Raylib.DrawRectangleRounded(new Rectangle(x, y, w, 250 * scale), 0.08f, 8, new Color(14, 18, 36, 220));
        var avg = frameTimes.Count == 0 ? 0 : frameTimes.Average() * 1000;
        var fps = Raylib.GetFPS();
        var size = (int)(24 * scale);
        var line = 38 * scale;
        var tx = (int)(x + 22 * scale);
        Raylib.DrawText("STREAM TEST", tx, (int)(y + 18 * scale), (int)(20 * scale), Amber);
        Raylib.DrawText($"FPS        {fps}", tx, (int)(y + 18 * scale + line), size, fps >= 58 ? Green : fps >= 45 ? Amber : Pink);
        Raylib.DrawText($"Frame      {avg:0.0} ms", tx, (int)(y + 18 * scale + line * 2), size, White);
        Raylib.DrawText($"Screen     {width} x {height}", tx, (int)(y + 18 * scale + line * 3), size, width >= 1920 && height >= 1080 ? Green : Amber);
        Raylib.DrawText($"Input      {inputSource}", tx, (int)(y + 18 * scale + line * 4), size, White);
        var box = 46 * scale;
        Raylib.DrawRectangleRounded(new Rectangle(x + w - box - 22 * scale, y + 18 * scale + line * 4 - 8 * scale, box, box), 0.2f, 6, inputFlash > 0 ? Raylib.Fade(Green, 0.3f + inputFlash * 0.7f) : new Color(40, 46, 70, 255));
    }

    private void DrawSweep()
    {
        var barY = height - 14 * scale;
        Raylib.DrawRectangle(0, (int)barY, width, (int)(14 * scale), new Color(20, 24, 44, 255));
        var x = time * 960 * scale % width;
        Raylib.DrawRectangle((int)x, (int)barY, (int)(24 * scale), (int)(14 * scale), White);
    }

    private sealed class Star(Vector2 position, int layer)
    {
        public Vector2 Position = position;
        public readonly int Layer = layer;
    }

    private sealed record Orb(Vector2 Position, float Phase);

    private sealed class Rock(Vector2 position, Vector2 velocity, float radius, float angle, float spin)
    {
        public Vector2 Position = position;
        public readonly Vector2 Velocity = velocity;
        public readonly float Radius = radius;
        public float Angle = angle;
        public readonly float Spin = spin;
    }

    private sealed class Spark(Vector2 position, Vector2 velocity, float life, Color color)
    {
        public Vector2 Position = position;
        public Vector2 Velocity = velocity;
        public float Life = life;
        public readonly Color Color = color;
    }
}
