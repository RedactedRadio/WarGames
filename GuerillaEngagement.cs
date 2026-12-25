using System.Numerics;
using Raylib_cs;

sealed class GuerrillaEngagementGame
{
    private const int GridSize = 11;
    private const int Cell = 42;
    private const int OriginX = 110;
    private const int OriginY = 112;

    private readonly bool[,] _canopy = new bool[GridSize, GridSize];
    private readonly bool[,] _hostiles = new bool[GridSize, GridSize];
    private readonly bool[,] _revealed = new bool[GridSize, GridSize];

    private int _squadRow = 5;
    private int _squadCol = 5;
    private int _squadHp = 5;
    private int _scansLeft = 4;
    private int _turn = 1;
    private int _cellsRemaining;
    private bool _gameOver;
    private string _status = "";
    private string _lastLog = "SIGNAL SENSOR READY";

    public void Reset()
    {
        Array.Clear(_canopy);
        Array.Clear(_hostiles);
        Array.Clear(_revealed);

        _squadRow = GridSize / 2;
        _squadCol = GridSize / 2;
        _squadHp = 5;
        _scansLeft = 4;
        _turn = 1;
        _gameOver = false;

        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (r == _squadRow && c == _squadCol)
                    continue;
                if (Random.Shared.NextDouble() < 0.30)
                    _canopy[r, c] = true;
            }
        }

        int placed = 0;
        while (placed < 6)
        {
            int r = Random.Shared.Next(0, GridSize);
            int c = Random.Shared.Next(0, GridSize);
            int dist = Math.Abs(r - _squadRow) + Math.Abs(c - _squadCol);
            if (dist < 3 || _hostiles[r, c])
                continue;

            _hostiles[r, c] = true;
            placed++;
        }

        _cellsRemaining = placed;
        _status = "TRACK HOSTILE SIGNALS // [F] RECON PING   [SPACE] STRIKE ADJACENT";
        _lastLog = $"PROXIMITY TO NEAREST WOPR CELL: {NearestHostileDistance()} SECTORS";
    }

    public bool Update(SynthAudio audio)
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

        int dr = 0;
        int dc = 0;
        if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
            dr = -1;
        else if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
            dr = 1;
        else if (Raylib.IsKeyPressed(KeyboardKey.Left) || Raylib.IsKeyPressed(KeyboardKey.A))
            dc = -1;
        else if (Raylib.IsKeyPressed(KeyboardKey.Right) || Raylib.IsKeyPressed(KeyboardKey.D))
            dc = 1;

        if (dr != 0 || dc != 0)
        {
            int nr = Math.Clamp(_squadRow + dr, 0, GridSize - 1);
            int nc = Math.Clamp(_squadCol + dc, 0, GridSize - 1);
            if (nr != _squadRow || nc != _squadCol)
            {
                _squadRow = nr;
                _squadCol = nc;

                if (_hostiles[_squadRow, _squadCol])
                {
                    _hostiles[_squadRow, _squadCol] = false;
                    _revealed[_squadRow, _squadCol] = false;
                    _cellsRemaining--;
                    _squadHp = Math.Max(0, _squadHp - 1);
                    _status = "CLOSE AMBUSH -- CELL NEUTRALIZED (-1 SQUAD HP)";
                    Raylib.PlaySound(audio.LaunchAlarm);
                }
                else
                {
                    Raylib.PlaySound(audio.KeyClick);
                    _status = _canopy[_squadRow, _squadCol]
                        ? "SQUAD IN CANOPY COVER"
                        : "SQUAD REPOSITIONED";
                }

                EndPlayerAction(audio);
            }
            return false;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.F))
        {
            if (_scansLeft <= 0)
            {
                _status = "NO RECON FLARES REMAINING";
                Raylib.PlaySound(audio.KeyClick);
                return false;
            }

            _scansLeft--;
            int found = 0;
            for (int r = Math.Max(0, _squadRow - 1); r <= Math.Min(GridSize - 1, _squadRow + 1); r++)
            {
                for (int c = Math.Max(0, _squadCol - 1); c <= Math.Min(GridSize - 1, _squadCol + 1); c++)
                {
                    if (_hostiles[r, c])
                    {
                        _revealed[r, c] = true;
                        found++;
                    }
                }
            }

            _status = found > 0
                ? $"RECON PING DETECTED {found} HOSTILE CELL(S)"
                : "SECTOR 3X3 CLEAR";
            Raylib.PlaySound(audio.ModemChime);
            EndPlayerAction(audio);
            return false;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            int hits = 0;
            for (int r = Math.Max(0, _squadRow - 1); r <= Math.Min(GridSize - 1, _squadRow + 1); r++)
            {
                for (int c = Math.Max(0, _squadCol - 1); c <= Math.Min(GridSize - 1, _squadCol + 1); c++)
                {
                    if (_hostiles[r, c])
                    {
                        _hostiles[r, c] = false;
                        _revealed[r, c] = false;
                        _cellsRemaining--;
                        hits++;
                    }
                }
            }

            if (hits > 0)
            {
                _status = $"STRIKE CONFIRMED: {hits} WOPR CELL(S) ELIMINATED";
                Raylib.PlaySound(audio.ModemChime);
            }
            else
            {
                _status = "NO HOSTILES IN ADJACENT SECTORS";
                Raylib.PlaySound(audio.KeyClick);
            }

            EndPlayerAction(audio);
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);

        TerminalUi.DrawText(
            $"GUERRILLA ENGAGEMENT // TURN {_turn}   HOSTILES: {_cellsRemaining}",
            42,
            28,
            22,
            TerminalUi.ImsaiGreen,
            TerminalUi.ImsaiDim);

        Color hpCol = _squadHp > 2 ? TerminalUi.ImsaiGreen : TerminalUi.AlertRed;
        TerminalUi.DrawText($"SQUAD HP: {_squadHp}", 960, 28, 22, hpCol, TerminalUi.ImsaiDim);

        Raylib.DrawRectangleLines(
            OriginX - 2,
            OriginY - 2,
            GridSize * Cell + 4,
            GridSize * Cell + 4,
            TerminalUi.ImsaiGreen);

        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                int x = OriginX + c * Cell;
                int y = OriginY + r * Cell;
                bool adjacent = Math.Abs(r - _squadRow) <= 1 && Math.Abs(c - _squadCol) <= 1;

                if (adjacent)
                    Raylib.DrawRectangle(x, y, Cell, Cell, new Color(10, 34, 17, 255));

                Raylib.DrawRectangleLines(x, y, Cell, Cell, new Color(14, 52, 24, 255));

                if (r == _squadRow && c == _squadCol)
                {
                    TerminalUi.DrawText("@", x + 12, y + 8, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
                }
                else if (_revealed[r, c] && _hostiles[r, c])
                {
                    TerminalUi.DrawText("!", x + 14, y + 8, 24, TerminalUi.AlertRed, TerminalUi.ImsaiDim);
                }
                else if (_canopy[r, c])
                {
                    TerminalUi.DrawMutedText("^", x + 13, y + 10, 20, TerminalUi.ImsaiDim);
                }
                else
                {
                    Raylib.DrawPixel(x + Cell / 2, y + Cell / 2, TerminalUi.ImsaiDim);
                }
            }
        }

        // Right-side tactical telemetry panel
        const int panelX = 625;
        TerminalUi.DrawText("TACTICAL TELEMETRY", panelX, 120, 22, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText($"SECTOR POSITION: ({_squadCol + 1}, {_squadRow + 1})", panelX, 168, 18, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText($"RECON PINGS LEFT: {_scansLeft}", panelX, 202, 18, TerminalUi.AmberWarn);
        TerminalUi.DrawMutedText(
            $"COVER STATUS: {(_canopy[_squadRow, _squadCol] ? "CANOPY (^)" : "OPEN GROUND")}",
            panelX,
            236,
            18,
            _canopy[_squadRow, _squadCol] ? TerminalUi.ImsaiGreen : TerminalUi.ImsaiDim);
        TerminalUi.DrawText(_lastLog, panelX, 294, 18, TerminalUi.AmberWarn, TerminalUi.ImsaiDim);

        TerminalUi.DrawMutedText("LEGEND:", panelX, 368, 17, TerminalUi.ImsaiGreen);
        TerminalUi.DrawMutedText("  @  YOUR SQUAD", panelX, 400, 16, TerminalUi.ImsaiGreen);
        TerminalUi.DrawMutedText("  !  REVEALED WOPR CELL", panelX, 428, 16, TerminalUi.AlertRed);
        TerminalUi.DrawMutedText("  ^  JUNGLE COVER (HALVES AMBUSH ODDS)", panelX, 456, 16, TerminalUi.ImsaiDim);

        string footer = _gameOver ? _status : $"{_status}{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(footer, 42, 608, 19, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText(
            "[ARROWS/WASD] MOVE   [F] 3X3 RECON PING   [SPACE] STRIKE ADJACENT   [R] NEW OP   [ESC] MENU",
            42,
            648,
            15,
            TerminalUi.ImsaiDim);
    }

    private void EndPlayerAction(SynthAudio audio)
    {
        if (_cellsRemaining <= 0)
        {
            _gameOver = true;
            _status = $"ALL WOPR CELLS CLEARED IN {_turn} TURNS // WINNER: PLAYER";
            _lastLog = "SECTOR PACIFIED";
            return;
        }

        if (_squadHp <= 0)
        {
            _gameOver = true;
            _status = "SQUAD OVERRUN // WINNER: WOPR";
            _lastLog = "SIGNAL LOST";
            return;
        }

        _turn++;
        MoveWoprCells();

        int nearest = NearestHostileDistance();
        if (nearest == 1)
        {
            double ambushChance = _canopy[_squadRow, _squadCol] ? 0.30 : 0.60;
            if (Random.Shared.NextDouble() < ambushChance)
            {
                _squadHp = Math.Max(0, _squadHp - 1);
                Raylib.PlaySound(audio.LaunchAlarm);
                _lastLog = "WOPR AMBUSH FROM ADJACENT SECTOR (-1 HP)";
                if (_squadHp <= 0)
                {
                    _gameOver = true;
                    _status = "SQUAD OVERRUN // WINNER: WOPR";
                }
                return;
            }
        }

        _lastLog = $"PROXIMITY TO NEAREST WOPR CELL: {nearest} SECTORS";
    }

    private void MoveWoprCells()
    {
        List<(int R, int C)> cells = [];
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                if (_hostiles[r, c])
                    cells.Add((r, c));

        foreach (var (r, c) in cells)
        {
            if (!_hostiles[r, c])
                continue;

            int stepR = Math.Sign(_squadRow - r);
            int stepC = Math.Sign(_squadCol - c);
            int nr = r;
            int nc = c;

            if (Random.Shared.Next(0, 2) == 0 && stepR != 0)
                nr = Math.Clamp(r + stepR, 0, GridSize - 1);
            else if (stepC != 0)
                nc = Math.Clamp(c + stepC, 0, GridSize - 1);

            if ((nr == _squadRow && nc == _squadCol) || _hostiles[nr, nc])
                continue;

            bool wasRevealed = _revealed[r, c];
            _hostiles[r, c] = false;
            _revealed[r, c] = false;
            _hostiles[nr, nc] = true;
            _revealed[nr, nc] = wasRevealed;
        }
    }

    private int NearestHostileDistance()
    {
        int best = int.MaxValue;
        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                if (_hostiles[r, c])
                    best = Math.Min(best, Math.Abs(r - _squadRow) + Math.Abs(c - _squadCol));
            }
        }
        return best == int.MaxValue ? 0 : best;
    }
}
