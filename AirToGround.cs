using System.Numerics;
using Raylib_cs;

sealed class AirToGroundGame
{
    private const float GroundY = 545f;
    private const float BombGravity = 340f;

    private sealed class GroundTarget
    {
        public float X { get; set; }
        public string Kind { get; init; } = "";
        public int Points { get; init; }
        public bool Destroyed { get; set; }
        public double FireCooldown { get; set; }
    }

    private sealed class Bomb
    {
        public Vector2 Pos { get; set; }
        public Vector2 Vel { get; set; }
    }

    private sealed class SamMissile
    {
        public Vector2 Pos { get; set; }
        public Vector2 Vel { get; set; }
    }

    private sealed class BlastRing
    {
        public Vector2 Center { get; init; }
        public double ExpiresAt { get; init; }
        public Color RingColor { get; init; }
    }

    private readonly List<GroundTarget> _targets = [];
    private readonly List<Bomb> _bombs = [];
    private readonly List<SamMissile> _sams = [];
    private readonly List<BlastRing> _blasts = [];

    private Vector2 _jetPos;
    private float _speed = 235f;
    private int _hull = 3;
    private int _score;
    private int _destroyedCount;
    private double _dropCooldownUntil;
    private double _nextSpawnAt;
    private bool _gameOver;
    private string _status = "";

    public void Reset()
    {
        _targets.Clear();
        _bombs.Clear();
        _sams.Clear();
        _blasts.Clear();

        _jetPos = new Vector2(210f, 225f);
        _speed = 235f;
        _hull = 3;
        _score = 0;
        _destroyedCount = 0;
        _dropCooldownUntil = 0;
        _nextSpawnAt = 0;
        _gameOver = false;
        _status = "ALIGN IMPACT PIPPER AND PRESS [SPACE] TO RELEASE ORDNANCE";

        SpawnTarget(680f);
        SpawnTarget(960f);
        SpawnTarget(1230f);
    }

    public bool Update(float dt, SynthAudio audio)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            return true;

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            Raylib.PlaySound(audio.KeyClick);
            Reset();
            return false;
        }

        double now = Raylib.GetTime();
        _blasts.RemoveAll(b => now >= b.ExpiresAt);

        if (_gameOver)
            return false;

        if (Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W))
            _jetPos.Y = Math.Clamp(_jetPos.Y - 185f * dt, 118f, 445f);
        if (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S))
            _jetPos.Y = Math.Clamp(_jetPos.Y + 185f * dt, 118f, 445f);

        if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D))
            _speed = Math.Clamp(_speed + 165f * dt, 150f, 360f);
        if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A))
            _speed = Math.Clamp(_speed - 165f * dt, 150f, 360f);

        if ((Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Enter)) &&
            now >= _dropCooldownUntil)
        {
            _bombs.Add(new Bomb
            {
                Pos = _jetPos + new Vector2(8f, 10f),
                Vel = new Vector2(_speed * 0.45f, 22f)
            });
            _dropCooldownUntil = now + 0.34;
            Raylib.PlaySound(audio.KeyClick);
        }

        foreach (GroundTarget target in _targets)
        {
            target.X -= _speed * dt;

            if (!target.Destroyed &&
                target.Kind == "SAM" &&
                target.X > _jetPos.X + 120f &&
                target.X < TerminalUi.ScreenW - 40f &&
                now >= target.FireCooldown)
            {
                Vector2 launch = new(target.X, GroundY - 22f);
                Vector2 lead = _jetPos + new Vector2(20f, 0f);
                Vector2 dir = Vector2.Normalize(lead - launch);
                _sams.Add(new SamMissile
                {
                    Pos = launch,
                    Vel = dir * 215f
                });
                target.FireCooldown = now + 2.4;
                _status = "WARNING: WOPR SAM LAUNCH DETECTED";
                Raylib.PlaySound(audio.LaunchAlarm);
            }
        }

        _targets.RemoveAll(t => t.X < -80f);
        if (now >= _nextSpawnAt && _targets.Count < 5)
        {
            float furthest = _targets.Count > 0 ? _targets.Max(t => t.X) : TerminalUi.ScreenW;
            SpawnTarget(Math.Max(TerminalUi.ScreenW + 60f, furthest + 240f + Random.Shared.Next(0, 120)));
            _nextSpawnAt = now + 0.85;
        }

        for (int i = _bombs.Count - 1; i >= 0; i--)
        {
            Bomb bomb = _bombs[i];
            Vector2 v = bomb.Vel;
            v.Y += BombGravity * dt;
            bomb.Vel = v;
            bomb.Pos += v * dt;

            if (bomb.Pos.Y >= GroundY)
            {
                ResolveBombImpact(bomb.Pos.X, now, audio);
                _bombs.RemoveAt(i);
            }
            else if (bomb.Pos.X > TerminalUi.ScreenW + 60f)
            {
                _bombs.RemoveAt(i);
            }
        }

        for (int i = _sams.Count - 1; i >= 0; i--)
        {
            SamMissile sam = _sams[i];
            sam.Pos += sam.Vel * dt;

            if (Vector2.Distance(sam.Pos, _jetPos) <= 22f)
            {
                _sams.RemoveAt(i);
                _hull = Math.Max(0, _hull - 1);
                _blasts.Add(new BlastRing
                {
                    Center = _jetPos,
                    ExpiresAt = now + 0.55,
                    RingColor = TerminalUi.AlertRed
                });
                Raylib.PlaySound(audio.LaunchAlarm);

                if (_hull <= 0)
                {
                    _gameOver = true;
                    _status = $"AIRCRAFT LOST // FINAL SCORE: {_score} // WINNER: WOPR";
                }
                else
                {
                    _status = "SAM IMPACT -- EVADE AND PRESS ATTACK";
                }
                continue;
            }

            if (sam.Pos.X < -40f || sam.Pos.X > TerminalUi.ScreenW + 40f || sam.Pos.Y < -40f || sam.Pos.Y > TerminalUi.ScreenH)
                _sams.RemoveAt(i);
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);

        TerminalUi.DrawText(
            $"AIR-TO-GROUND ACTIONS // SCORE: {_score}   TARGETS: {_destroyedCount}",
            42,
            28,
            22,
            TerminalUi.ImsaiGreen,
            TerminalUi.ImsaiDim);

        Color hullColor = _hull > 1 ? TerminalUi.ImsaiGreen : TerminalUi.AlertRed;
        TerminalUi.DrawText($"HULL: {_hull}", 1020, 28, 22, hullColor, TerminalUi.ImsaiDim);

        int altitudeFt = (int)((GroundY - _jetPos.Y) * 12f);
        TerminalUi.DrawMutedText(
            $"ALT: {altitudeFt} FT    AIRSPEED: {(int)(_speed * 2.1f)} KT",
            42,
            64,
            17,
            TerminalUi.ImsaiDim);

        // Horizon and ground vector line
        Raylib.DrawLineEx(new Vector2(0, GroundY), new Vector2(TerminalUi.ScreenW, GroundY), 2f, TerminalUi.ImsaiGreen);
        for (int x = -((int)(Raylib.GetTime() * _speed) % 80); x < TerminalUi.ScreenW; x += 80)
            Raylib.DrawLine(x, (int)GroundY, x - 28, (int)GroundY + 26, TerminalUi.ImsaiDim);

        // CCIP impact prediction line and ground pipper
        if (!_gameOver)
        {
            float dropY = GroundY - (_jetPos.Y + 10f);
            float vy0 = 22f;
            float fallTime = (-vy0 + MathF.Sqrt(vy0 * vy0 + 2f * BombGravity * Math.Max(1f, dropY))) / BombGravity;
            float impactX = _jetPos.X + 8f + (_speed * 0.45f) * fallTime;

            DrawDashedLine(_jetPos + new Vector2(8f, 10f), new Vector2(impactX, GroundY), TerminalUi.ImsaiDim);
            Raylib.DrawCircleLines((int)impactX, (int)GroundY, 9, TerminalUi.AmberWarn);
        }

        // Ground targets
        foreach (GroundTarget target in _targets)
        {
            if (target.Destroyed)
            {
                TerminalUi.DrawMutedText("XXX", (int)target.X - 18, (int)GroundY - 18, 16, TerminalUi.ImsaiDim);
                continue;
            }

            Color col = target.Kind == "SAM" ? TerminalUi.AlertRed : TerminalUi.AmberWarn;
            Raylib.DrawRectangleLines((int)target.X - 20, (int)GroundY - 22, 40, 22, col);
            TerminalUi.DrawMutedText(target.Kind, (int)target.X - 24, (int)GroundY + 10, 14, col);
        }

        // Player strike aircraft vector silhouette
        if (!_gameOver)
        {
            Vector2 nose = _jetPos + new Vector2(26f, 2f);
            Vector2 tailTop = _jetPos + new Vector2(-22f, -11f);
            Vector2 tailBot = _jetPos + new Vector2(-20f, 8f);
            Raylib.DrawLineEx(tailTop, nose, 2.2f, TerminalUi.ImsaiGreen);
            Raylib.DrawLineEx(nose, tailBot, 2.2f, TerminalUi.ImsaiGreen);
            Raylib.DrawLineEx(tailBot, tailTop, 2f, TerminalUi.ImsaiGreen);
        }

        foreach (Bomb bomb in _bombs)
            Raylib.DrawCircleLines((int)bomb.Pos.X, (int)bomb.Pos.Y, 4.5f, TerminalUi.AmberWarn);

        foreach (SamMissile sam in _sams)
        {
            Raylib.DrawLineEx(sam.Pos, sam.Pos - Vector2.Normalize(sam.Vel) * 16f, 2.2f, TerminalUi.AlertRed);
            Raylib.DrawCircleLines((int)sam.Pos.X, (int)sam.Pos.Y, 3.5f, TerminalUi.AmberWarn);
        }

        double now = Raylib.GetTime();
        foreach (BlastRing blast in _blasts)
        {
            float remain = (float)(blast.ExpiresAt - now);
            float radius = 12f + (0.55f - remain) * 68f;
            Raylib.DrawCircleLines((int)blast.Center.X, (int)blast.Center.Y, radius, blast.RingColor);
        }

        string footer = _gameOver ? _status : $"{_status}{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(footer, 42, 608, 19, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText(
            "[UP/DOWN] ALTITUDE   [LEFT/RIGHT] AIRSPEED   [SPACE] DROP BOMB   [R] RETRY   [ESC] GAME LIST",
            42,
            648,
            15,
            TerminalUi.ImsaiDim);
    }

    private void SpawnTarget(float x)
    {
        int roll = Random.Shared.Next(0, 3);
        (string kind, int pts) = roll switch
        {
            0 => ("RADAR", 150),
            1 => ("DEPOT", 100),
            _ => ("SAM", 250)
        };

        _targets.Add(new GroundTarget
        {
            X = x,
            Kind = kind,
            Points = pts,
            FireCooldown = Raylib.GetTime() + 0.9
        });
    }

    private void ResolveBombImpact(float impactX, double now, SynthAudio audio)
    {
        bool scoredHit = false;

        foreach (GroundTarget target in _targets)
        {
            if (!target.Destroyed && Math.Abs(target.X - impactX) <= 36f)
            {
                target.Destroyed = true;
                _score += target.Points;
                _destroyedCount++;
                _status = $"TARGET DESTROYED: {target.Kind} (+{target.Points})";
                scoredHit = true;
            }
        }

        _blasts.Add(new BlastRing
        {
            Center = new Vector2(impactX, GroundY),
            ExpiresAt = now + 0.55,
            RingColor = scoredHit ? TerminalUi.AmberWarn : TerminalUi.ImsaiDim
        });

        Raylib.PlaySound(scoredHit ? audio.ModemChime : audio.KeyClick);
    }

    private static void DrawDashedLine(Vector2 a, Vector2 b, Color color)
    {
        const int segments = 12;
        for (int i = 0; i < segments; i += 2)
        {
            float t0 = i / (float)segments;
            float t1 = (i + 1) / (float)segments;
            Raylib.DrawLineEx(Vector2.Lerp(a, b, t0), Vector2.Lerp(a, b, t1), 1.3f, color);
        }
    }
}
