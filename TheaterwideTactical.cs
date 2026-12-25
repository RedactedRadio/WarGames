using System.Numerics;
using Raylib_cs;

sealed class TheaterwideTacticalGame
{
    private const int Cols = 12;
    private const int Rows = 7;
    private const int CellW = 68;
    private const int CellH = 62;
    private const int OriginX = 48;
    private const int OriginY = 114;

    private sealed class Unit
    {
        public bool IsPlayer { get; init; }
        public char Code { get; init; }
        public string Name { get; init; } = "";
        public int Row { get; set; }
        public int Col { get; set; }
        public int Hp { get; set; }
        public int MaxHp { get; init; }
        public int Attack { get; init; }
        public int MoveRange { get; init; }
        public int FireRange { get; init; }
        public bool Acted { get; set; }
    }

    private readonly List<Unit> _units = [];
    private readonly bool[,] _ridge = new bool[Rows, Cols];
    private readonly int[,] _depotOwner = new int[Rows, Cols]; // 0 neutral, 1 player, -1 WOPR
    private readonly bool[,] _hasDepot = new bool[Rows, Cols];

    private int _turn = 1;
    private int _cursorR = 3;
    private int _cursorC = 1;
    private Unit? _selected;
    private bool _gameOver;
    private string _status = "";
    private string _lastAction = "FRONTLINE ESTABLISHED";

    public void Reset()
    {
        _units.Clear();
        Array.Clear(_ridge);
        Array.Clear(_depotOwner);
        Array.Clear(_hasDepot);

        _turn = 1;
        _cursorR = 3;
        _cursorC = 1;
        _selected = null;
        _gameOver = false;

        // Ridges create tactical choke points across the center line
        _ridge[1, 5] = true;
        _ridge[2, 5] = true;
        _ridge[4, 6] = true;
        _ridge[5, 6] = true;

        // Supply depots along the central theater
        PlaceDepot(1, 3, 1);
        PlaceDepot(5, 3, 1);
        PlaceDepot(3, 5, 0);
        PlaceDepot(1, 8, -1);
        PlaceDepot(5, 8, -1);

        // Player combined-arms force (west edge)
        AddUnit(true, 'H', "CMD HQ", 3, 0, hp: 6, atk: 1, move: 0, range: 1);
        AddUnit(true, 'A', "ARMOR", 2, 1, hp: 4, atk: 2, move: 2, range: 1);
        AddUnit(true, 'A', "ARMOR", 4, 1, hp: 4, atk: 2, move: 2, range: 1);
        AddUnit(true, 'R', "ARTILLERY", 3, 1, hp: 3, atk: 2, move: 1, range: 3);
        AddUnit(true, 'I', "INFANTRY", 1, 2, hp: 3, atk: 1, move: 2, range: 1);
        AddUnit(true, 'I', "INFANTRY", 5, 2, hp: 3, atk: 1, move: 2, range: 1);

        // WOPR combined-arms force (east edge)
        AddUnit(false, 'H', "WOPR HQ", 3, 11, hp: 6, atk: 1, move: 0, range: 1);
        AddUnit(false, 'A', "ARMOR", 2, 10, hp: 4, atk: 2, move: 2, range: 1);
        AddUnit(false, 'A', "ARMOR", 4, 10, hp: 4, atk: 2, move: 2, range: 1);
        AddUnit(false, 'R', "ARTILLERY", 3, 10, hp: 3, atk: 2, move: 1, range: 3);
        AddUnit(false, 'I', "INFANTRY", 1, 9, hp: 3, atk: 1, move: 2, range: 1);
        AddUnit(false, 'I', "INFANTRY", 5, 9, hp: 3, atk: 1, move: 2, range: 1);

        _status = "SELECT A UNIT (CLICK OR ENTER), MOVE/ATTACK, [SPACE] END TURN";
        _lastAction = "OBJECTIVE: DESTROY WOPR HQ [H] AT EAST SECTOR";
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

        if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
            _cursorR = Math.Max(0, _cursorR - 1);
        else if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
            _cursorR = Math.Min(Rows - 1, _cursorR + 1);
        else if (Raylib.IsKeyPressed(KeyboardKey.Left) || Raylib.IsKeyPressed(KeyboardKey.A))
            _cursorC = Math.Max(0, _cursorC - 1);
        else if (Raylib.IsKeyPressed(KeyboardKey.Right) || Raylib.IsKeyPressed(KeyboardKey.D))
            _cursorC = Math.Min(Cols - 1, _cursorC + 1);

        if (Raylib.IsKeyPressed(KeyboardKey.Enter))
            HandleCellAction(_cursorR, _cursorC, audio);

        if (Raylib.IsMouseButtonPressed(MouseButton.Left))
        {
            Vector2 mouse = GetVirtualMousePosition();
            int c = (int)Math.Floor((mouse.X - OriginX) / CellW);
            int r = (int)Math.Floor((mouse.Y - OriginY) / CellH);
            if (InBounds(r, c))
            {
                _cursorR = r;
                _cursorC = c;
                HandleCellAction(r, c, audio);
            }
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Space))
            EndPlayerTurn(audio);

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);

        int playerCount = _units.Count(u => u.IsPlayer);
        int woprCount = _units.Count(u => !u.IsPlayer);
        TerminalUi.DrawText(
            $"THEATERWIDE TACTICAL WARFARE // TURN {_turn}   US:{playerCount}  WOPR:{woprCount}",
            42,
            28,
            21,
            TerminalUi.ImsaiGreen,
            TerminalUi.ImsaiDim);

        int playerDepots = CountDepots(1);
        TerminalUi.DrawText(
            $"DEPOTS: {playerDepots}",
            995,
            28,
            21,
            TerminalUi.AmberWarn,
            TerminalUi.ImsaiDim);

        Raylib.DrawRectangleLines(
            OriginX - 2,
            OriginY - 2,
            Cols * CellW + 4,
            Rows * CellH + 4,
            TerminalUi.ImsaiGreen);

        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                int x = OriginX + c * CellW;
                int y = OriginY + r * CellH;

                bool canMove = _selected is not null && CanMoveTo(_selected, r, c);
                bool canAttack = _selected is not null && CanAttackCell(_selected, r, c);

                if (canAttack)
                    Raylib.DrawRectangle(x, y, CellW, CellH, new Color(56, 16, 16, 255));
                else if (canMove)
                    Raylib.DrawRectangle(x, y, CellW, CellH, new Color(12, 42, 22, 255));
                else if (_ridge[r, c])
                    Raylib.DrawRectangle(x, y, CellW, CellH, new Color(14, 28, 18, 255));

                Raylib.DrawRectangleLines(x, y, CellW, CellH, new Color(16, 56, 28, 255));

                if (_ridge[r, c])
                    TerminalUi.DrawMutedText("^^^", x + 14, y + 20, 16, TerminalUi.ImsaiDim);

                if (_hasDepot[r, c])
                {
                    Color depCol = _depotOwner[r, c] switch
                    {
                        1 => TerminalUi.ImsaiGreen,
                        -1 => TerminalUi.AlertRed,
                        _ => TerminalUi.AmberWarn
                    };
                    TerminalUi.DrawMutedText("+", x + 6, y + 4, 15, depCol);
                }

                Unit? unit = GetUnitAt(r, c);
                if (unit is not null)
                {
                    Color col = unit.IsPlayer
                        ? (unit.Acted ? TerminalUi.ImsaiDim : TerminalUi.ImsaiGreen)
                        : TerminalUi.AlertRed;
                    TerminalUi.DrawText(unit.Code.ToString(), x + 22, y + 10, 26, col, TerminalUi.ImsaiDim);
                    TerminalUi.DrawMutedText($"{unit.Hp}", x + CellW - 18, y + CellH - 20, 14, col);
                }

                if (r == _cursorR && c == _cursorC)
                {
                    Raylib.DrawRectangleLinesEx(
                        new Rectangle(x + 2, y + 2, CellW - 4, CellH - 4),
                        2.2f,
                        TerminalUi.AmberWarn);
                }
            }
        }

        // Right-side command inspector
        const int panelX = 892;
        TerminalUi.DrawText("SECTOR STATUS", panelX, 118, 20, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        Unit? hovered = _selected ?? GetUnitAt(_cursorR, _cursorC);
        if (hovered is not null)
        {
            Color col = hovered.IsPlayer ? TerminalUi.ImsaiGreen : TerminalUi.AlertRed;
            TerminalUi.DrawText(hovered.Name, panelX, 158, 19, col, TerminalUi.ImsaiDim);
            TerminalUi.DrawMutedText($"HP: {hovered.Hp}/{hovered.MaxHp}  ATK: {hovered.Attack}", panelX, 190, 16, TerminalUi.ImsaiDim);
            TerminalUi.DrawMutedText($"MOVE: {hovered.MoveRange}  RNG: {hovered.FireRange}", panelX, 216, 16, TerminalUi.ImsaiDim);
            TerminalUi.DrawMutedText(hovered.Acted ? "STATUS: ORDERS DONE" : "STATUS: READY", panelX, 242, 16, TerminalUi.AmberWarn);
        }
        else
        {
            TerminalUi.DrawMutedText("NO UNIT SELECTED", panelX, 158, 16, TerminalUi.ImsaiDim);
        }

        TerminalUi.DrawMutedText("UNIT KEY:", panelX, 304, 16, TerminalUi.ImsaiGreen);
        TerminalUi.DrawMutedText("H  COMMAND HQ", panelX, 332, 15, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("A  ARMOR (MV2 ATK2)", panelX, 356, 15, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("R  ARTILLERY (RNG3)", panelX, 380, 15, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("I  INFANTRY (MV2)", panelX, 404, 15, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("+  SUPPLY DEPOT", panelX, 428, 15, TerminalUi.AmberWarn);
        TerminalUi.DrawMutedText("^^^ RIDGE COVER", panelX, 452, 15, TerminalUi.ImsaiDim);

        TerminalUi.DrawText(_lastAction, 42, 566, 17, TerminalUi.AmberWarn, TerminalUi.ImsaiDim);
        string footer = _gameOver ? _status : $"{_status}{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(footer, 42, 608, 19, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText(
            "[CLICK OR ARROWS+ENTER] COMMAND   [SPACE] END TURN   [R] RESET   [ESC] GAME LIST",
            42,
            648,
            15,
            TerminalUi.ImsaiDim);
    }

    private void HandleCellAction(int r, int c, SynthAudio audio)
    {
        if (_selected is not null)
        {
            if (CanAttackCell(_selected, r, c))
            {
                Unit defender = GetUnitAt(r, c)!;
                ExecuteAttack(_selected, defender, audio);
                _selected.Acted = true;
                _selected = null;
                CheckVictory();
                return;
            }

            if (CanMoveTo(_selected, r, c))
            {
                _selected.Row = r;
                _selected.Col = c;
                if (_hasDepot[r, c])
                    _depotOwner[r, c] = 1;

                _lastAction = $"{_selected.Name} ADVANCED TO ({c + 1},{r + 1})";
                Raylib.PlaySound(audio.KeyClick);

                bool targetInRange = _units.Any(u => !u.IsPlayer && Manhattan(_selected.Row, _selected.Col, u.Row, u.Col) <= _selected.FireRange);
                if (!targetInRange)
                {
                    _selected.Acted = true;
                    _selected = null;
                }
                return;
            }
        }

        Unit? clicked = GetUnitAt(r, c);
        if (clicked is not null && clicked.IsPlayer && !clicked.Acted)
        {
            _selected = clicked;
            _status = $"{clicked.Name} READY -- CLICK GREEN TO MOVE OR RED TO FIRE";
            Raylib.PlaySound(audio.KeyClick);
        }
        else
        {
            _selected = null;
        }
    }

    private void EndPlayerTurn(SynthAudio audio)
    {
        _selected = null;

        // Repair units resting on friendly supply depots
        foreach (Unit u in _units)
        {
            if (_hasDepot[u.Row, u.Col] &&
                ((u.IsPlayer && _depotOwner[u.Row, u.Col] == 1) || (!u.IsPlayer && _depotOwner[u.Row, u.Col] == -1)) &&
                u.Hp < u.MaxHp)
            {
                u.Hp++;
            }
        }

        RunWoprTurn(audio);
        if (_gameOver)
            return;

        _turn++;
        foreach (Unit u in _units)
            u.Acted = false;

        _status = $"TURN {_turn}: ISSUE ORDERS, THEN PRESS [SPACE] TO END TURN";
    }

    private void RunWoprTurn(SynthAudio audio)
    {
        List<Unit> enemies = _units.Where(u => !u.IsPlayer).ToList();
        foreach (Unit enemy in enemies)
        {
            if (!_units.Contains(enemy))
                continue;

            Unit? inRange = _units
                .Where(u => u.IsPlayer && Manhattan(enemy.Row, enemy.Col, u.Row, u.Col) <= enemy.FireRange)
                .OrderBy(u => u.Hp)
                .FirstOrDefault();

            if (inRange is not null)
            {
                ExecuteAttack(enemy, inRange, audio);
                if (CheckVictory())
                    return;
                continue;
            }

            if (enemy.MoveRange <= 0)
                continue;

            Unit? nearestPlayer = _units
                .Where(u => u.IsPlayer)
                .OrderBy(u => Manhattan(enemy.Row, enemy.Col, u.Row, u.Col))
                .FirstOrDefault();

            if (nearestPlayer is null)
                continue;

            (int BestR, int BestC) best = (enemy.Row, enemy.Col);
            int bestDist = Manhattan(enemy.Row, enemy.Col, nearestPlayer.Row, nearestPlayer.Col);

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (!CanMoveTo(enemy, r, c))
                        continue;

                    int d = Manhattan(r, c, nearestPlayer.Row, nearestPlayer.Col);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = (r, c);
                    }
                }
            }

            enemy.Row = best.BestR;
            enemy.Col = best.BestC;
            if (_hasDepot[enemy.Row, enemy.Col])
                _depotOwner[enemy.Row, enemy.Col] = -1;

            Unit? postMoveTarget = _units
                .Where(u => u.IsPlayer && Manhattan(enemy.Row, enemy.Col, u.Row, u.Col) <= enemy.FireRange)
                .OrderBy(u => u.Hp)
                .FirstOrDefault();

            if (postMoveTarget is not null)
            {
                ExecuteAttack(enemy, postMoveTarget, audio);
                if (CheckVictory())
                    return;
            }
        }
    }

    private void ExecuteAttack(Unit attacker, Unit defender, SynthAudio audio)
    {
        defender.Hp -= attacker.Attack;
        if (defender.Hp <= 0)
        {
            _units.Remove(defender);
            _lastAction = $"{attacker.Name} DESTROYED {defender.Name}";
            Raylib.PlaySound(audio.ModemChime);
        }
        else
        {
            _lastAction = $"{attacker.Name} HIT {defender.Name} (-{attacker.Attack} HP)";
            Raylib.PlaySound(audio.LaunchAlarm);
        }
    }

    private bool CheckVictory()
    {
        bool woprHqAlive = _units.Any(u => !u.IsPlayer && u.Code == 'H');
        bool playerHqAlive = _units.Any(u => u.IsPlayer && u.Code == 'H');

        if (!woprHqAlive)
        {
            _gameOver = true;
            _status = $"WOPR HQ CAPTURED ON TURN {_turn} // WINNER: PLAYER";
            return true;
        }

        if (!playerHqAlive)
        {
            _gameOver = true;
            _status = "COMMAND HQ LOST // WINNER: WOPR";
            return true;
        }

        return false;
    }

    private void PlaceDepot(int r, int c, int owner)
    {
        _hasDepot[r, c] = true;
        _depotOwner[r, c] = owner;
    }

    private int CountDepots(int owner)
    {
        int total = 0;
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                if (_hasDepot[r, c] && _depotOwner[r, c] == owner)
                    total++;
        return total;
    }

    private void AddUnit(bool isPlayer, char code, string name, int r, int c, int hp, int atk, int move, int range)
    {
        _units.Add(new Unit
        {
            IsPlayer = isPlayer,
            Code = code,
            Name = name,
            Row = r,
            Col = c,
            Hp = hp,
            MaxHp = hp,
            Attack = atk,
            MoveRange = move,
            FireRange = range
        });
    }

    private bool CanMoveTo(Unit unit, int r, int c)
    {
        if (unit.Acted || unit.MoveRange <= 0 || !InBounds(r, c))
            return false;
        if (_ridge[r, c] || GetUnitAt(r, c) is not null)
            return false;
        return Manhattan(unit.Row, unit.Col, r, c) <= unit.MoveRange;
    }

    private bool CanAttackCell(Unit unit, int r, int c)
    {
        if (unit.Acted || !InBounds(r, c))
            return false;
        Unit? target = GetUnitAt(r, c);
        if (target is null || target.IsPlayer == unit.IsPlayer)
            return false;
        return Manhattan(unit.Row, unit.Col, r, c) <= unit.FireRange;
    }

    private Unit? GetUnitAt(int r, int c) =>
        _units.FirstOrDefault(u => u.Row == r && u.Col == c);

    private static bool InBounds(int r, int c) =>
        r >= 0 && r < Rows && c >= 0 && c < Cols;

    private static int Manhattan(int r1, int c1, int r2, int c2) =>
        Math.Abs(r1 - r2) + Math.Abs(c1 - c2);

    private static Vector2 GetVirtualMousePosition()
    {
        Vector2 raw = Raylib.GetMousePosition();
        float scaleX = TerminalUi.ScreenW / (float)Math.Max(1, Raylib.GetScreenWidth());
        float scaleY = TerminalUi.ScreenH / (float)Math.Max(1, Raylib.GetScreenHeight());
        return new Vector2(raw.X * scaleX, raw.Y * scaleY);
    }
}
