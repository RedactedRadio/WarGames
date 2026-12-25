using System.Numerics;
using Raylib_cs;

sealed class DesertWarfareGame
{
    private const float Gravity = 360f;
    private const int PlayerX = 165;
    private const int WoprX = 1035;
    private const float HitRadius = 26f;

    private readonly float[] _terrainY = new float[TerminalUi.ScreenW];
    private readonly List<Vector2> _trail = [];

    private float _angleDeg = 44f;
    private float _power = 68f;
    private float _wind;
    private int _playerHp = 3;
    private int _woprHp = 3;
    private int _woprShotCount;

    private bool _playerTurn = true;
    private bool _shellActive;
    private Vector2 _shellPos;
    private Vector2 _shellVel;
    private double _woprFireAt;
    private double _blastUntil;
    private Vector2 _blastPos;
    private bool _gameOver;
    private string _status = "";

    public void Reset()
    {
        float phaseA = (float)(Random.Shared.NextDouble() * Math.PI * 2.0);
        float phaseB = (float)(Random.Shared.NextDouble() * Math.PI * 2.0);
        float ridgeHeight = 55f + (float)(Random.Shared.NextDouble() * 45.0);

        for (int x = 0; x < TerminalUi.ScreenW; x++)
        {
            float nx = x / (float)TerminalUi.ScreenW;
            float centerDune = MathF.Exp(-MathF.Pow((nx - 0.5f) / 0.19f, 2f)) * ridgeHeight;
            float ripples = MathF.Sin(nx * 10.5f + phaseA) * 24f + MathF.Cos(nx * 19.0f + phaseB) * 9f;
            _terrainY[x] = Math.Clamp(515f - centerDune + ripples, 325f, 575f);
        }

        FlattenPad(PlayerX, 34);
        FlattenPad(WoprX, 34);

        _angleDeg = 44f;
        _power = 68f;
        _playerHp = 3;
        _woprHp = 3;
        _woprShotCount = 0;
        _playerTurn = true;
        _shellActive = false;
        _trail.Clear();
        _blastUntil = 0;
        _gameOver = false;
        RollWind();
        _status = "ADJUST ELEVATION & CHARGE, THEN PRESS [SPACE] TO FIRE";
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

        if (_gameOver)
            return false;

        if (_shellActive)
        {
            StepShell(dt, audio);
            return false;
        }

        if (!_playerTurn)
        {
            if (Raylib.GetTime() >= _woprFireAt)
                FireWoprShot(audio);
            return false;
        }

        if (Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W))
            _angleDeg = Math.Clamp(_angleDeg + 38f * dt, 12f, 82f);
        if (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S))
            _angleDeg = Math.Clamp(_angleDeg - 38f * dt, 12f, 82f);

        if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D))
            _power = Math.Clamp(_power + 42f * dt, 25f, 100f);
        if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A))
            _power = Math.Clamp(_power - 42f * dt, 25f, 100f);

        if (Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Enter))
            FirePlayerShot(audio);

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);

        TerminalUi.DrawText(
            $"DESERT WARFARE // PLAYER HP:{_playerHp}   WOPR HP:{_woprHp}",
            42,
            30,
            22,
            TerminalUi.ImsaiGreen,
            TerminalUi.ImsaiDim);

        string windDir = _wind >= 0 ? "E ->" : "<- W";
        TerminalUi.DrawText(
            $"WIND: {Math.Abs(_wind):0.0} KT {windDir}",
            875,
            30,
            22,
            TerminalUi.AmberWarn,
            TerminalUi.ImsaiDim);

        TerminalUi.DrawMutedText(
            $"ELEVATION: {_angleDeg:0.0} DEG    CHARGE: {_power:0.0}%",
            42,
            66,
            18,
            TerminalUi.ImsaiGreen);

        // Desert dune vector ridgeline
        for (int x = 0; x < TerminalUi.ScreenW - 3; x += 3)
        {
            Raylib.DrawLineEx(
                new Vector2(x, _terrainY[x]),
                new Vector2(x + 3, _terrainY[x + 3]),
                2f,
                TerminalUi.ImsaiGreen);
        }

        DrawTank(PlayerX, _terrainY[PlayerX], _angleDeg, facingRight: true, TerminalUi.ImsaiGreen);
        DrawTank(WoprX, _terrainY[WoprX], 46f, facingRight: false, TerminalUi.AmberWarn);

        for (int i = 1; i < _trail.Count; i++)
        {
            Color trailCol = _playerTurn ? TerminalUi.ImsaiDim : TerminalUi.AmberWarn;
            Raylib.DrawLineEx(_trail[i - 1], _trail[i], 1.5f, trailCol);
        }

        if (_shellActive)
            Raylib.DrawCircleLines((int)_shellPos.X, (int)_shellPos.Y, 4.5f, TerminalUi.AmberWarn);

        if (Raylib.GetTime() < _blastUntil)
        {
            float remain = (float)(_blastUntil - Raylib.GetTime());
            float radius = 14f + (0.65f - remain) * 58f;
            Raylib.DrawCircleLines((int)_blastPos.X, (int)_blastPos.Y, radius, TerminalUi.AlertRed);
            Raylib.DrawCircleLines((int)_blastPos.X, (int)_blastPos.Y, radius * 0.55f, TerminalUi.AmberWarn);
        }

        string footer = _gameOver ? _status : $"{_status}{(cursorOn && _playerTurn && !_shellActive ? "_" : "")}";
        TerminalUi.DrawText(footer, 42, 608, 19, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText(
            "[UP/DOWN] ANGLE   [LEFT/RIGHT] CHARGE   [SPACE] FIRE   [R] NEW TERRAIN   [ESC] GAME LIST",
            42,
            648,
            15,
            TerminalUi.ImsaiDim);
    }

    private void FirePlayerShot(SynthAudio audio)
    {
        float rad = _angleDeg * (MathF.PI / 180f);
        float speed = 260f + _power * 5.6f;
        _shellPos = new Vector2(PlayerX + MathF.Cos(rad) * 28f, _terrainY[PlayerX] - 12f - MathF.Sin(rad) * 28f);
        _shellVel = new Vector2(MathF.Cos(rad) * speed, -MathF.Sin(rad) * speed);
        _trail.Clear();
        _trail.Add(_shellPos);
        _shellActive = true;
        _status = "SHELL IN FLIGHT...";
        Raylib.PlaySound(audio.LaunchAlarm);
    }

    private void FireWoprShot(SynthAudio audio)
    {
        _woprShotCount++;
        float angleDeg = 46f + (float)(Random.Shared.NextDouble() * 14.0 - 7.0);
        float solvedSpeed = SolveSpeedForTarget(angleDeg);
        float scatter = Math.Max(14f, 92f - _woprShotCount * 22f);
        float noisySpeed = solvedSpeed + (float)((Random.Shared.NextDouble() * 2.0 - 1.0) * scatter);

        float rad = angleDeg * (MathF.PI / 180f);
        _shellPos = new Vector2(WoprX - MathF.Cos(rad) * 28f, _terrainY[WoprX] - 12f - MathF.Sin(rad) * 28f);
        _shellVel = new Vector2(-MathF.Cos(rad) * noisySpeed, -MathF.Sin(rad) * noisySpeed);
        _trail.Clear();
        _trail.Add(_shellPos);
        _shellActive = true;
        _status = "INCOMING WOPR ARTILLERY...";
        Raylib.PlaySound(audio.LaunchAlarm);
    }

    private float SolveSpeedForTarget(float angleDeg)
    {
        float rad = angleDeg * (MathF.PI / 180f);
        float bestSpeed = 620f;
        float bestError = float.MaxValue;

        for (float speed = 340f; speed <= 860f; speed += 8f)
        {
            Vector2 p = new(WoprX - MathF.Cos(rad) * 28f, _terrainY[WoprX] - 12f - MathF.Sin(rad) * 28f);
            Vector2 v = new(-MathF.Cos(rad) * speed, -MathF.Sin(rad) * speed);

            for (int step = 0; step < 360; step++)
            {
                const float simDt = 1f / 60f;
                v.X += _wind * 2.2f * simDt;
                v.Y += Gravity * simDt;
                p += v * simDt;

                if (p.X < 0 || p.X >= TerminalUi.ScreenW || p.Y > TerminalUi.ScreenH)
                    break;

                if (p.Y >= _terrainY[(int)p.X])
                {
                    float err = Math.Abs(p.X - PlayerX);
                    if (err < bestError)
                    {
                        bestError = err;
                        bestSpeed = speed;
                    }
                    break;
                }
            }
        }

        return bestSpeed;
    }

    private void StepShell(float dt, SynthAudio audio)
    {
        const int subSteps = 3;
        float h = dt / subSteps;

        for (int s = 0; s < subSteps; s++)
        {
            _shellVel.X += _wind * 2.2f * h;
            _shellVel.Y += Gravity * h;
            _shellPos += _shellVel * h;

            if (_shellPos.X < 0 || _shellPos.X >= TerminalUi.ScreenW || _shellPos.Y > TerminalUi.ScreenH)
            {
                FinishShot(hitPlayer: false, hitWopr: false, audio);
                return;
            }

            Vector2 playerCenter = new(PlayerX, _terrainY[PlayerX] - 10f);
            Vector2 woprCenter = new(WoprX, _terrainY[WoprX] - 10f);
            bool hitPlayer = Vector2.Distance(_shellPos, playerCenter) <= HitRadius;
            bool hitWopr = Vector2.Distance(_shellPos, woprCenter) <= HitRadius;
            bool hitGround = _shellPos.Y >= _terrainY[(int)_shellPos.X];

            if (hitPlayer || hitWopr || hitGround)
            {
                FinishShot(hitPlayer, hitWopr, audio);
                return;
            }
        }

        _trail.Add(_shellPos);
    }

    private void FinishShot(bool hitPlayer, bool hitWopr, SynthAudio audio)
    {
        _shellActive = false;
        _blastPos = _shellPos;
        _blastUntil = Raylib.GetTime() + 0.65;

        if (hitWopr)
        {
            _woprHp = Math.Max(0, _woprHp - 1);
            Raylib.PlaySound(audio.ModemChime);
        }
        else if (hitPlayer)
        {
            _playerHp = Math.Max(0, _playerHp - 1);
            Raylib.PlaySound(audio.ModemChime);
        }
        else
        {
            Raylib.PlaySound(audio.KeyClick);
        }

        if (_woprHp <= 0)
        {
            _gameOver = true;
            _status = "DIRECT HIT // WINNER: PLAYER";
            return;
        }

        if (_playerHp <= 0)
        {
            _gameOver = true;
            _status = "UNIT DESTROYED // WINNER: WOPR";
            return;
        }

        _playerTurn = !_playerTurn;
        RollWind();

        if (_playerTurn)
        {
            _status = hitPlayer
                ? "WOPR SCORED A HIT -- RETURN FIRE"
                : "YOUR TURN: ADJUST ANGLE & CHARGE, THEN [SPACE]";
        }
        else
        {
            _woprFireAt = Raylib.GetTime() + 0.95;
            _status = hitWopr
                ? "DIRECT HIT ON WOPR -- BRACING FOR RETURN FIRE"
                : "WOPR CALCULATING FIRING SOLUTION...";
        }
    }

    private void FlattenPad(int centerX, int halfWidth)
    {
        float y = _terrainY[centerX];
        int minX = Math.Max(0, centerX - halfWidth);
        int maxX = Math.Min(TerminalUi.ScreenW - 1, centerX + halfWidth);
        for (int x = minX; x <= maxX; x++)
            _terrainY[x] = y;
    }

    private void RollWind()
    {
        _wind = MathF.Round((float)(Random.Shared.NextDouble() * 36.0 - 18.0), 1);
    }

    private static void DrawTank(int x, float groundY, float angleDeg, bool facingRight, Color color)
    {
        Raylib.DrawRectangleLines(x - 18, (int)groundY - 12, 36, 12, color);
        Raylib.DrawRectangleLines(x - 10, (int)groundY - 20, 20, 8, color);
        float rad = angleDeg * (MathF.PI / 180f);
        float dir = facingRight ? 1f : -1f;
        Vector2 turret = new(x, groundY - 16f);
        Vector2 muzzle = turret + new Vector2(dir * MathF.Cos(rad) * 28f, -MathF.Sin(rad) * 28f);
        Raylib.DrawLineEx(turret, muzzle, 2.5f, color);
    }
}
