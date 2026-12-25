using System.Numerics;
using Raylib_cs;

sealed class FighterCombatGame
{
    private const float PlayTop = 92f;
    private const float PlayBottom = 592f;
    private const float PlayLeft = 36f;
    private const float PlayRight = TerminalUi.ScreenW - 36f;

    private sealed class Bandit
    {
        public Vector2 Pos { get; set; }
        public float Angle { get; set; }
        public float Speed { get; init; }
        public double FireCooldown { get; set; }
    }

    private sealed class Projectile
    {
        public Vector2 Pos { get; set; }
        public Vector2 Vel { get; set; }
        public bool FromPlayer { get; init; }
        public bool IsHoming { get; init; }
        public Bandit? Target { get; init; }
        public double ExpiresAt { get; init; }
    }

    private sealed class BlastRing
    {
        public Vector2 Center { get; init; }
        public double ExpiresAt { get; init; }
        public Color RingColor { get; init; }
    }

    private readonly List<Bandit> _bandits = [];
    private readonly List<Projectile> _projectiles = [];
    private readonly List<BlastRing> _blasts = [];

    private Vector2 _playerPos;
    private float _playerAngle;
    private float _playerSpeed;
    private int _hull = 4;
    private int _missiles = 4;
    private int _wave = 1;
    private int _kills;
    private double _gunCooldownUntil;
    private double _missileCooldownUntil;
    private Bandit? _lockedTarget;
    private bool _gameOver;
    private string _status = "";

    public void Reset()
    {
        _bandits.Clear();
        _projectiles.Clear();
        _blasts.Clear();

        _playerPos = new Vector2(TerminalUi.ScreenW * 0.5f, (PlayTop + PlayBottom) * 0.5f);
        _playerAngle = -MathF.PI * 0.5f;
        _playerSpeed = 205f;
        _hull = 4;
        _missiles = 4;
        _wave = 1;
        _kills = 0;
        _gunCooldownUntil = 0;
        _missileCooldownUntil = 0;
        _lockedTarget = null;
        _gameOver = false;
        _status = "INTERCEPT WOPR BANDITS // [SPACE] CANNON   [E] SEEKER MISSILE";

        SpawnWave(_wave);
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

        if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A))
            _playerAngle -= 3.2f * dt;
        if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D))
            _playerAngle += 3.2f * dt;

        if (Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W))
            _playerSpeed = Math.Clamp(_playerSpeed + 185f * dt, 115f, 340f);
        if (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S))
            _playerSpeed = Math.Clamp(_playerSpeed - 185f * dt, 115f, 340f);

        Vector2 forward = new(MathF.Cos(_playerAngle), MathF.Sin(_playerAngle));
        _playerPos = WrapAround(_playerPos + forward * (_playerSpeed * dt));

        _lockedTarget = FindLockTarget(forward);

        if (Raylib.IsKeyDown(KeyboardKey.Space) && now >= _gunCooldownUntil)
        {
            _projectiles.Add(new Projectile
            {
                Pos = _playerPos + forward * 22f,
                Vel = forward * 560f,
                FromPlayer = true,
                ExpiresAt = now + 1.05
            });
            _gunCooldownUntil = now + 0.16;
            Raylib.PlaySound(audio.KeyClick);
        }

        bool launchMissile =
            Raylib.IsKeyPressed(KeyboardKey.E) ||
            Raylib.IsKeyPressed(KeyboardKey.LeftShift) ||
            Raylib.IsKeyPressed(KeyboardKey.RightShift);

        if (launchMissile && _missiles > 0 && _lockedTarget is not null && now >= _missileCooldownUntil)
        {
            _missiles--;
            _projectiles.Add(new Projectile
            {
                Pos = _playerPos + forward * 20f,
                Vel = forward * 410f,
                FromPlayer = true,
                IsHoming = true,
                Target = _lockedTarget,
                ExpiresAt = now + 2.4
            });
            _missileCooldownUntil = now + 0.45;
            _status = "FOX TWO -- SEEKER MISSILE AWAY";
            Raylib.PlaySound(audio.ModemChime);
        }

        foreach (Bandit bandit in _bandits)
        {
            Vector2 toPlayer = _playerPos - bandit.Pos;
            float desired = MathF.Atan2(toPlayer.Y, toPlayer.X);
            float diff = WrapAngle(desired - bandit.Angle);
            float turnRate = 1.65f + Math.Min(1.0f, _wave * 0.14f);
            bandit.Angle += Math.Clamp(diff, -turnRate * dt, turnRate * dt);

            Vector2 bDir = new(MathF.Cos(bandit.Angle), MathF.Sin(bandit.Angle));
            bandit.Pos = WrapAround(bandit.Pos + bDir * (bandit.Speed * dt));

            if (Math.Abs(diff) < 0.24f && toPlayer.Length() < 430f && now >= bandit.FireCooldown)
            {
                _projectiles.Add(new Projectile
                {
                    Pos = bandit.Pos + bDir * 18f,
                    Vel = bDir * 355f,
                    FromPlayer = false,
                    ExpiresAt = now + 1.3
                });
                bandit.FireCooldown = now + Math.Max(0.95, 1.9 - _wave * 0.12);
                Raylib.PlaySound(audio.KeyClick);
            }
        }

        for (int i = _projectiles.Count - 1; i >= 0; i--)
        {
            Projectile p = _projectiles[i];
            if (now >= p.ExpiresAt)
            {
                _projectiles.RemoveAt(i);
                continue;
            }

            if (p.IsHoming && p.Target is not null && _bandits.Contains(p.Target))
            {
                Vector2 toTarget = Vector2.Normalize(p.Target.Pos - p.Pos);
                Vector2 blended = Vector2.Normalize(Vector2.Lerp(Vector2.Normalize(p.Vel), toTarget, Math.Min(1f, dt * 6.5f)));
                p.Vel = blended * 435f;
            }

            p.Pos = WrapAround(p.Pos + p.Vel * dt);

            if (p.FromPlayer)
            {
                int hitIdx = _bandits.FindIndex(b => Vector2.Distance(b.Pos, p.Pos) <= (p.IsHoming ? 24f : 19f));
                if (hitIdx >= 0)
                {
                    Vector2 boom = _bandits[hitIdx].Pos;
                    _bandits.RemoveAt(hitIdx);
                    _projectiles.RemoveAt(i);
                    _kills++;
                    _blasts.Add(new BlastRing
                    {
                        Center = boom,
                        ExpiresAt = now + 0.55,
                        RingColor = TerminalUi.AmberWarn
                    });
                    _status = $"SPLASH ONE // BANDITS REMAINING: {_bandits.Count}";
                    Raylib.PlaySound(audio.ModemChime);
                }
            }
            else if (Vector2.Distance(p.Pos, _playerPos) <= 18f)
            {
                _projectiles.RemoveAt(i);
                _hull = Math.Max(0, _hull - 1);
                _blasts.Add(new BlastRing
                {
                    Center = _playerPos,
                    ExpiresAt = now + 0.55,
                    RingColor = TerminalUi.AlertRed
                });
                Raylib.PlaySound(audio.LaunchAlarm);

                if (_hull <= 0)
                {
                    _gameOver = true;
                    _status = $"INTERCEPTOR DOWN // KILLS: {_kills} // WINNER: WOPR";
                }
                else
                {
                    _status = "HULL HIT -- BREAK HARD";
                }
            }
        }

        if (!_gameOver && _bandits.Count == 0)
        {
            _wave++;
            _missiles = Math.Min(6, _missiles + 2);
            SpawnWave(_wave);
            _status = $"WAVE {_wave} INBOUND // +2 SEEKER MISSILES";
            Raylib.PlaySound(audio.LaunchAlarm);
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);

        TerminalUi.DrawText(
            $"FIGHTER COMBAT // WAVE: {_wave}   KILLS: {_kills}   MSL: {_missiles}",
            42,
            28,
            22,
            TerminalUi.ImsaiGreen,
            TerminalUi.ImsaiDim);

        Color hullCol = _hull > 1 ? TerminalUi.ImsaiGreen : TerminalUi.AlertRed;
        TerminalUi.DrawText($"HULL: {_hull}", 1020, 28, 22, hullCol, TerminalUi.ImsaiDim);

        string lockText = _lockedTarget is not null ? "LOCK: ACQUIRED [E]" : "LOCK: SCANNING";
        TerminalUi.DrawMutedText(
            $"AIRSPEED: {(int)(_playerSpeed * 2.4f)} KT    {lockText}",
            42,
            62,
            16,
            _lockedTarget is not null ? TerminalUi.AmberWarn : TerminalUi.ImsaiDim);

        // Radar scope border & range rings
        Raylib.DrawRectangleLines(
            (int)PlayLeft,
            (int)PlayTop,
            (int)(PlayRight - PlayLeft),
            (int)(PlayBottom - PlayTop),
            TerminalUi.ImsaiDim);

        int cx = TerminalUi.ScreenW / 2;
        int cy = (int)((PlayTop + PlayBottom) * 0.5f);
        Raylib.DrawCircleLines(cx, cy, 110, new Color(16, 62, 28, 255));
        Raylib.DrawCircleLines(cx, cy, 220, new Color(16, 62, 28, 255));

        foreach (Bandit bandit in _bandits)
        {
            DrawFighter(bandit.Pos, bandit.Angle, 17f, TerminalUi.AlertRed);
            if (ReferenceEquals(bandit, _lockedTarget))
            {
                Raylib.DrawRectangleLines(
                    (int)bandit.Pos.X - 24,
                    (int)bandit.Pos.Y - 24,
                    48,
                    48,
                    TerminalUi.AmberWarn);
            }
        }

        if (!_gameOver)
            DrawFighter(_playerPos, _playerAngle, 19f, TerminalUi.ImsaiGreen);

        foreach (Projectile p in _projectiles)
        {
            if (p.IsHoming)
            {
                Vector2 dir = Vector2.Normalize(p.Vel);
                Raylib.DrawLineEx(p.Pos, p.Pos - dir * 16f, 2.4f, TerminalUi.AmberWarn);
                Raylib.DrawCircleLines((int)p.Pos.X, (int)p.Pos.Y, 3.5f, TerminalUi.AmberWarn);
            }
            else
            {
                Color c = p.FromPlayer ? TerminalUi.ImsaiGreen : TerminalUi.AmberWarn;
                Raylib.DrawCircle((int)p.Pos.X, (int)p.Pos.Y, 2.6f, c);
            }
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
            "[LEFT/RIGHT] TURN   [UP/DOWN] THRUST   [SPACE] CANNON   [E/SHIFT] MISSILE   [R] RESET   [ESC] MENU",
            42,
            648,
            15,
            TerminalUi.ImsaiDim);
    }

    private void SpawnWave(int wave)
    {
        int count = Math.Min(6, 2 + wave);
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * MathF.PI * 2f;
            Vector2 spawn = WrapAround(_playerPos + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 310f);
            _bandits.Add(new Bandit
            {
                Pos = spawn,
                Angle = angle + MathF.PI,
                Speed = 125f + Math.Min(90f, wave * 14f),
                FireCooldown = Raylib.GetTime() + 1.1 + i * 0.35
            });
        }
    }

    private Bandit? FindLockTarget(Vector2 forward)
    {
        Bandit? best = null;
        float bestDist = 470f;

        foreach (Bandit b in _bandits)
        {
            Vector2 delta = b.Pos - _playerPos;
            float dist = delta.Length();
            if (dist < 20f || dist > bestDist)
                continue;

            float alignment = Vector2.Dot(forward, delta / dist);
            if (alignment >= 0.86f)
            {
                bestDist = dist;
                best = b;
            }
        }

        return best;
    }

    private static void DrawFighter(Vector2 pos, float angle, float size, Color color)
    {
        Vector2 nose = pos + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * size;
        Vector2 leftWing = pos + new Vector2(MathF.Cos(angle + 2.45f), MathF.Sin(angle + 2.45f)) * size;
        Vector2 rightWing = pos + new Vector2(MathF.Cos(angle - 2.45f), MathF.Sin(angle - 2.45f)) * size;
        Vector2 tail = pos - new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (size * 0.42f);

        Raylib.DrawLineEx(nose, leftWing, 2f, color);
        Raylib.DrawLineEx(leftWing, tail, 1.8f, color);
        Raylib.DrawLineEx(tail, rightWing, 1.8f, color);
        Raylib.DrawLineEx(rightWing, nose, 2f, color);
    }

    private static Vector2 WrapAround(Vector2 pos)
    {
        float x = pos.X;
        float y = pos.Y;
        if (x < PlayLeft) x = PlayRight;
        else if (x > PlayRight) x = PlayLeft;
        if (y < PlayTop) y = PlayBottom;
        else if (y > PlayBottom) y = PlayTop;
        return new Vector2(x, y);
    }

    private static float WrapAngle(float angle)
    {
        while (angle > MathF.PI) angle -= MathF.PI * 2f;
        while (angle < -MathF.PI) angle += MathF.PI * 2f;
        return angle;
    }
}
