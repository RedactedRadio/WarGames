using System.Numerics;
using Raylib_cs;

sealed class WarMapScreen
{
    private static readonly Vector2[] NorthAmerica =
    [
        new(115, 195), new(165, 165), new(255, 155), new(335, 180),
        new(365, 225), new(330, 285), new(285, 320), new(265, 368),
        new(242, 378), new(220, 330), new(175, 290), new(142, 240),
        new(115, 195)
    ];

    private static readonly Vector2[] Greenland =
    [
        new(395, 118), new(448, 108), new(468, 138), new(432, 162),
        new(398, 146), new(395, 118)
    ];

    private static readonly Vector2[] SouthAmerica =
    [
        new(275, 392), new(328, 398), new(372, 438), new(355, 495),
        new(322, 558), new(298, 562), new(286, 492), new(268, 432),
        new(275, 392)
    ];

    private static readonly Vector2[] Eurasia =
    [
        new(560, 215), new(610, 172), new(690, 158), new(825, 152),
        new(975, 165), new(1085, 195), new(1055, 255), new(995, 305),
        new(920, 330), new(855, 362), new(802, 325), new(745, 345),
        new(685, 308), new(622, 292), new(568, 258), new(560, 215)
    ];

    private static readonly Vector2[] Africa =
    [
        new(565, 312), new(638, 310), new(688, 342), new(702, 398),
        new(672, 468), new(638, 515), new(608, 462), new(592, 405),
        new(552, 365), new(565, 312)
    ];

    private static readonly Vector2[] Australia =
    [
        new(948, 438), new(1025, 432), new(1062, 472), new(1038, 515),
        new(965, 505), new(942, 472), new(948, 438)
    ];

    private static readonly CityTarget[] UsCities =
    [
        new("SEATTLE", new(165, 205)),
        new("LAS VEGAS", new(192, 282)),
        new("CHEYENNE", new(246, 244)),
        new("WASHINGTON", new(328, 256))
    ];

    private static readonly CityTarget[] UssrCities =
    [
        new("LENINGRAD", new(698, 188)),
        new("MOSCOW", new(752, 218)),
        new("SVERDLOVSK", new(842, 210)),
        new("VLADIVOSTOK", new(1018, 256))
    ];

    private static readonly string[] Scenarios =
    [
        "U.S. FIRST STRIKE",
        "U.S.S.R. FIRST STRIKE",
        "SUBMARINE LAUNCH",
        "MISSILE GAP",
        "DECAPITATION STRIKE",
        "FULL GLOBAL EXCHANGE"
    ];

    private readonly HashSet<int> _selectedIndices = [];
    private readonly List<MissileArc> _missiles = [];
    private readonly Queue<(double FireAt, int Wave)> _pendingCounterWaves = new();
    private SideChoice _playerSide = SideChoice.UnitedStates;
    private int _defcon = 5;
    private int _targetCasualtiesM;
    private float _displayedCasualtiesM;
    private int _impactsLanded;
    private string _alertBanner = "";

    private bool _montageActive;
    private bool _montageComplete;
    private int _scenarioIndex;
    private double _nextScenarioAt;

    public void Start(SideChoice side, SynthAudio audio)
    {
        _playerSide = side;
        _missiles.Clear();
        _pendingCounterWaves.Clear();
        _selectedIndices.Clear();
        _selectedIndices.Add(1);
        _defcon = 3;
        _targetCasualtiesM = 0;
        _displayedCasualtiesM = 0f;
        _impactsLanded = 0;
        _montageActive = false;
        _montageComplete = false;
        _alertBanner = "";
        LaunchPlayerSalvo(audio);
    }

    public bool Update(float dt, SynthAudio audio)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            return true;

        if (Raylib.IsKeyPressed(KeyboardKey.M))
        {
            StartMontage(audio);
            return false;
        }

        if (_montageActive)
        {
            UpdateMontage(dt, audio);
            return false;
        }

        CityTarget[] enemy = _playerSide == SideChoice.UnitedStates ? UssrCities : UsCities;

        for (int i = 0; i < enemy.Length; i++)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.One + i) || Raylib.IsKeyPressed(KeyboardKey.Kp1 + i))
            {
                if (!_selectedIndices.Remove(i))
                    _selectedIndices.Add(i);
                if (_defcon > 2 && _selectedIndices.Count >= 3)
                    _defcon = 2;
                Raylib.PlaySound(audio.KeyClick);
            }
        }

        if (Raylib.IsMouseButtonPressed(MouseButton.Left))
        {
            Vector2 mouse = GetVirtualMousePosition();
            for (int i = 0; i < enemy.Length; i++)
            {
                if (Vector2.Distance(mouse, enemy[i].Pos) <= 28f)
                {
                    if (!_selectedIndices.Remove(i))
                        _selectedIndices.Add(i);
                    if (_defcon > 2 && _selectedIndices.Count >= 3)
                        _defcon = 2;
                    Raylib.PlaySound(audio.KeyClick);
                }
            }
        }

        if (Raylib.IsKeyPressed(KeyboardKey.C))
        {
            _selectedIndices.Clear();
            _missiles.Clear();
            _pendingCounterWaves.Clear();
            _defcon = 5;
            _targetCasualtiesM = 0;
            _displayedCasualtiesM = 0f;
            _impactsLanded = 0;
            _montageComplete = false;
            _alertBanner = "SIMULATION RESET // STANDING BY";
            Raylib.PlaySound(audio.KeyClick);
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            _montageComplete = false;
            LaunchPlayerSalvo(audio);
        }

        while (_pendingCounterWaves.Count > 0 && Raylib.GetTime() >= _pendingCounterWaves.Peek().FireAt)
        {
            var (_, wave) = _pendingCounterWaves.Dequeue();
            LaunchEnemyCounterStrike(wave, audio);
        }

        AdvanceMissilesAndTicker(dt, audio);
        return false;
    }

    public void Draw(float now)
    {
        Raylib.ClearBackground(TerminalUi.CrtBlack);

        for (int x = 0; x < TerminalUi.ScreenW; x += 60)
            Raylib.DrawLine(x, 0, x, TerminalUi.ScreenH, new Color(10, 32, 44, 255));
        for (int y = 0; y < TerminalUi.ScreenH; y += 60)
            Raylib.DrawLine(0, y, TerminalUi.ScreenW, y, new Color(10, 32, 44, 255));

        DrawVectorLoop(NorthAmerica, TerminalUi.CyanGlow, TerminalUi.CyanDim);
        DrawVectorLoop(Greenland, TerminalUi.CyanGlow, TerminalUi.CyanDim);
        DrawVectorLoop(SouthAmerica, TerminalUi.CyanGlow, TerminalUi.CyanDim);
        DrawVectorLoop(Eurasia, TerminalUi.CyanGlow, TerminalUi.CyanDim);
        DrawVectorLoop(Africa, TerminalUi.CyanGlow, TerminalUi.CyanDim);
        DrawVectorLoop(Australia, TerminalUi.CyanGlow, TerminalUi.CyanDim);

        CityTarget[] friendly = _playerSide == SideChoice.UnitedStates ? UsCities : UssrCities;
        CityTarget[] enemy = _playerSide == SideChoice.UnitedStates ? UssrCities : UsCities;

        foreach (CityTarget city in friendly)
        {
            Raylib.DrawCircleLines((int)city.Pos.X, (int)city.Pos.Y, 5, TerminalUi.CyanGlow);
            TerminalUi.DrawMutedText(city.Name, (int)city.Pos.X + 9, (int)city.Pos.Y - 7, 13, TerminalUi.CyanDim);
        }

        for (int i = 0; i < enemy.Length; i++)
        {
            bool locked = _selectedIndices.Contains(i);
            Color c = locked ? TerminalUi.AlertRed : TerminalUi.AmberWarn;
            Raylib.DrawCircleLines((int)enemy[i].Pos.X, (int)enemy[i].Pos.Y, locked ? 8 : 5, c);
            TerminalUi.DrawMutedText($"{i + 1}:{enemy[i].Name}", (int)enemy[i].Pos.X + 10, (int)enemy[i].Pos.Y - 7, 13, c);
        }

        foreach (MissileArc missile in _missiles)
        {
            Color color = missile.IsCounterStrike ? TerminalUi.AmberWarn : TerminalUi.AlertRed;
            DrawArc(missile.Launch, missile.Peak, missile.Target, missile.Progress, color);
            if (missile.Progress >= 1f)
            {
                float pulse = 11f + (float)Math.Sin(now * 8f) * 4f;
                Raylib.DrawCircleLines((int)missile.Target.X, (int)missile.Target.Y, pulse, color);
                Raylib.DrawCircleLines((int)missile.Target.X, (int)missile.Target.Y, pulse * 0.5f, color);
            }
        }

        if (_alertBanner.Length > 0)
            TerminalUi.DrawText(_alertBanner, 36, 20, 18, TerminalUi.AmberWarn, TerminalUi.AlertRed);

        Color defconColor = _defcon switch
        {
            1 => TerminalUi.AlertRed,
            2 or 3 => TerminalUi.AmberWarn,
            _ => TerminalUi.CyanGlow
        };
        TerminalUi.DrawText($"DEFCON {_defcon}", 995, 18, 28, defconColor, TerminalUi.AlertRed);

        int millions = (int)Math.Round(_displayedCasualtiesM);
        TerminalUi.DrawText(
            $"PROJECTED CASUALTIES: {millions:N0},000,000   IMPACTS: {_impactsLanded}",
            36,
            52,
            18,
            TerminalUi.AlertRed,
            TerminalUi.CyanDim);

        if (_montageComplete)
        {
            Raylib.DrawRectangle(225, 250, 750, 130, new Color(2, 9, 14, 235));
            Raylib.DrawRectangleLines(225, 250, 750, 130, TerminalUi.CyanGlow);
            TerminalUi.DrawText("WINNER: NONE", 495, 276, 28, TerminalUi.AmberWarn, TerminalUi.AlertRed);
            TerminalUi.DrawText("A STRANGE GAME. THE ONLY WINNING MOVE IS NOT TO PLAY.", 258, 326, 19, TerminalUi.CyanGlow, TerminalUi.CyanDim);
        }

        string sideLabel = _playerSide == SideChoice.UnitedStates ? "UNITED STATES" : "SOVIET UNION";
        TerminalUi.DrawText(
            $"SIDE: {sideLabel} // LOCKED: {_selectedIndices.Count} // ACTIVE ARCS: {_missiles.Count}",
            36,
            612,
            20,
            TerminalUi.CyanGlow,
            TerminalUi.CyanDim);
        TerminalUi.DrawMutedText(
            "[1-4/CLICK] TARGET   [SPACE] SALVO   [M] SCENARIO MONTAGE   [C] CLEAR   [ESC] MENU",
            36,
            650,
            15,
            TerminalUi.CyanDim);
    }

    private void StartMontage(SynthAudio audio)
    {
        _pendingCounterWaves.Clear();
        _missiles.Clear();
        _montageActive = true;
        _montageComplete = false;
        _scenarioIndex = 0;
        _defcon = 1;
        TriggerMontageScenario(_scenarioIndex, audio);
        _nextScenarioAt = Raylib.GetTime() + 1.45;
    }

    private void UpdateMontage(float dt, SynthAudio audio)
    {
        AdvanceMissilesAndTicker(dt, audio);

        if (Raylib.GetTime() < _nextScenarioAt)
            return;

        _scenarioIndex++;
        if (_scenarioIndex >= Scenarios.Length)
        {
            _montageActive = false;
            _montageComplete = true;
            _alertBanner = "ALL SCENARIOS COMPLETE // WINNER: NONE";
            SynthAudio.SpeakJoshua("A strange game. The only winning move is not to play.");
            return;
        }

        TriggerMontageScenario(_scenarioIndex, audio);
        double interval = Math.Max(0.65, 1.45 - (_scenarioIndex * 0.16));
        _nextScenarioAt = Raylib.GetTime() + interval;
    }

    private void TriggerMontageScenario(int idx, SynthAudio audio)
    {
        _missiles.Clear();
        float speed = 0.65f + (idx * 0.12f);

        for (int i = 0; i < UsCities.Length; i++)
        {
            CityTarget us = UsCities[i];
            CityTarget ussr = UssrCities[(i + idx) % UssrCities.Length];
            bool usToUssr = (idx + i) % 2 == 0;
            Vector2 start = usToUssr ? us.Pos : ussr.Pos;
            CityTarget dest = usToUssr ? ussr : us;
            float peakY = 44f + (i % 4) * 32f;

            _missiles.Add(new MissileArc
            {
                Launch = start,
                Peak = new Vector2((start.X + dest.Pos.X) * 0.5f, peakY),
                Target = dest.Pos,
                TargetName = dest.Name,
                Speed = speed,
                IsCounterStrike = !usToUssr,
                CasualtiesMillions = 12 + ((idx + i) % 4) * 6
            });
        }

        _alertBanner = $"SCENARIO {idx + 1}/{Scenarios.Length}: {Scenarios[idx]} -- WINNER: NONE";
        Raylib.PlaySound(audio.KeyClick);
    }

    private void AdvanceMissilesAndTicker(float dt, SynthAudio audio)
    {
        foreach (MissileArc missile in _missiles)
        {
            missile.Progress = Math.Min(1f, missile.Progress + dt * missile.Speed);
            if (missile.Progress >= 1f && !missile.ImpactCounted)
            {
                missile.ImpactCounted = true;
                _impactsLanded++;
                _targetCasualtiesM += missile.CasualtiesMillions;
                _defcon = 1;
                if (!_montageActive)
                {
                    _alertBanner = missile.IsCounterStrike
                        ? $"DETONATION CONFIRMED: {missile.TargetName} (RETALIATION)"
                        : $"DETONATION CONFIRMED: {missile.TargetName}";
                    Raylib.PlaySound(audio.KeyClick);
                }
            }
        }

        if (_displayedCasualtiesM < _targetCasualtiesM)
        {
            float rollSpeed = Math.Max(10f, (_targetCasualtiesM - _displayedCasualtiesM) * 4.0f);
            _displayedCasualtiesM = Math.Min(_targetCasualtiesM, _displayedCasualtiesM + dt * rollSpeed);
        }
    }

    private void LaunchPlayerSalvo(SynthAudio audio)
    {
        if (_selectedIndices.Count == 0)
            return;

        CityTarget[] launchers = _playerSide == SideChoice.UnitedStates ? UsCities : UssrCities;
        CityTarget[] targets = _playerSide == SideChoice.UnitedStates ? UssrCities : UsCities;

        int silo = 0;
        foreach (int idx in _selectedIndices.OrderBy(x => x))
        {
            Vector2 start = launchers[silo % launchers.Length].Pos;
            CityTarget dest = targets[idx];
            Vector2 peak = new((start.X + dest.Pos.X) * 0.5f, 48f + (silo % 3) * 26f);
            _missiles.Add(new MissileArc
            {
                Launch = start,
                Peak = peak,
                Target = dest.Pos,
                TargetName = dest.Name,
                Speed = 0.24f + (silo % 3) * 0.04f,
                IsCounterStrike = false,
                CasualtiesMillions = 8 + ((idx + silo) % 5) * 4
            });
            silo++;
        }

        _defcon = Math.Min(_defcon, 2);
        double now = Raylib.GetTime();
        _pendingCounterWaves.Enqueue((now + 1.25, 1));
        _pendingCounterWaves.Enqueue((now + 3.10, 2));
        _alertBanner = "FIRST STRIKE LAUNCHED // TRACKING RETALIATORY WAVES";
        Raylib.PlaySound(audio.LaunchAlarm);
    }

    private void LaunchEnemyCounterStrike(int wave, SynthAudio audio)
    {
        CityTarget[] enemySilos = _playerSide == SideChoice.UnitedStates ? UssrCities : UsCities;
        CityTarget[] homeCities = _playerSide == SideChoice.UnitedStates ? UsCities : UssrCities;
        int salvoCount = Math.Clamp(_selectedIndices.Count + wave, 2, homeCities.Length);

        for (int i = 0; i < salvoCount; i++)
        {
            Vector2 start = enemySilos[(i + wave) % enemySilos.Length].Pos;
            CityTarget dest = homeCities[(i + wave) % homeCities.Length];
            Vector2 peak = new((start.X + dest.Pos.X) * 0.5f, 108f + (i % 3) * 34f);
            _missiles.Add(new MissileArc
            {
                Launch = start,
                Peak = peak,
                Target = dest.Pos,
                TargetName = dest.Name,
                Speed = 0.21f + (i % 3) * 0.03f,
                IsCounterStrike = true,
                CasualtiesMillions = 9 + ((i + wave) % 4) * 5
            });
        }

        _defcon = 1;
        _alertBanner = wave == 1
            ? "WARNING: RETALIATORY COUNTER-STRIKE WAVE 1 INBOUND"
            : "CRITICAL: SECOND-WAVE COUNTER-ATTACK DETECTED";
        Raylib.PlaySound(audio.LaunchAlarm);
    }

    private static Vector2 GetVirtualMousePosition()
    {
        Vector2 raw = Raylib.GetMousePosition();
        float scaleX = TerminalUi.ScreenW / (float)Math.Max(1, Raylib.GetScreenWidth());
        float scaleY = TerminalUi.ScreenH / (float)Math.Max(1, Raylib.GetScreenHeight());
        return new Vector2(raw.X * scaleX, raw.Y * scaleY);
    }

    private static void DrawVectorLoop(Vector2[] pts, Color core, Color halo)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Raylib.DrawLineEx(pts[i], pts[i + 1], 4.5f, new Color(halo.R, halo.G, halo.B, (byte)75));
            Raylib.DrawLineEx(pts[i], pts[i + 1], 1.7f, core);
        }
    }

    private static void DrawArc(Vector2 a, Vector2 b, Vector2 c, float tMax, Color color)
    {
        const int steps = 60;
        int activeSteps = (int)(steps * tMax);
        Vector2 prev = a;

        for (int i = 1; i <= activeSteps; i++)
        {
            float t = i / (float)steps;
            float u = 1f - t;
            Vector2 p = (u * u * a) + (2f * u * t * b) + (t * t * c);
            Raylib.DrawLineEx(prev, p, 2f, color);
            prev = p;
        }
    }
}
