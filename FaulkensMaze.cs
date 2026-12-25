using Raylib_cs;

sealed class FalkensMazeGame
{
    private static readonly string[] Layout =
    [
        "######################### ",
        "#@  #       #           # ",
        "# # # ##### # ######### # ",
        "# #   #   # # #       # # ",
        "# ##### # # # # ##### # # ",
        "#       # #   # #   #   # ",
        "######### ##### # # ##### ",
        "#       #       # #     # ",
        "# ##### ######### ##### # ",
        "# #   # #       #     # # ",
        "# # # # # ##### ##### # # ",
        "#   #   #     #       #E# ",
        "######################### "
    ];

    private int _playerRow = 1;
    private int _playerCol = 1;
    private int _steps;
    private bool _solved;

    public void Reset()
    {
        _playerRow = 1;
        _playerCol = 1;
        _steps = 0;
        _solved = false;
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

        if (_solved)
            return false;

        int dRow = 0;
        int dCol = 0;

        if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
            dRow = -1;
        else if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
            dRow = 1;
        else if (Raylib.IsKeyPressed(KeyboardKey.Left) || Raylib.IsKeyPressed(KeyboardKey.A))
            dCol = -1;
        else if (Raylib.IsKeyPressed(KeyboardKey.Right) || Raylib.IsKeyPressed(KeyboardKey.D))
            dCol = 1;

        if (dRow == 0 && dCol == 0)
            return false;

        int nextRow = _playerRow + dRow;
        int nextCol = _playerCol + dCol;

        if (nextRow < 0 || nextRow >= Layout.Length || nextCol < 0 || nextCol >= Layout[nextRow].Length)
            return false;

        char tile = Layout[nextRow][nextCol];
        if (tile == '#')
            return false;

        _playerRow = nextRow;
        _playerCol = nextCol;
        _steps++;
        Raylib.PlaySound(audio.KeyClick);

        if (tile == 'E')
        {
            _solved = true;
            Raylib.PlaySound(audio.ModemChime);
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        TerminalUi.DrawText($"FALKEN'S MAZE // MOVES: {_steps}", 48, 42, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        const int startX = 140;
        const int startY = 112;
        const int cellW = 34;
        const int cellH = 32;

        for (int r = 0; r < Layout.Length; r++)
        {
            for (int c = 0; c < Layout[r].Length; c++)
            {
                int x = startX + c * cellW;
                int y = startY + r * cellH;

                if (r == _playerRow && c == _playerCol)
                {
                    TerminalUi.DrawText("@", x, y, 26, TerminalUi.AmberWarn, TerminalUi.ImsaiDim);
                }
                else
                {
                    char ch = Layout[r][c];
                    if (ch == '#')
                        TerminalUi.DrawMutedText("#", x, y, 24, TerminalUi.ImsaiDim);
                    else if (ch == 'E')
                        TerminalUi.DrawText("E", x, y, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
                }
            }
        }

        string status = _solved
            ? $"MAZE COMPLETE IN {_steps} MOVES. PRESS [R] TO PLAY AGAIN."
            : $"LOCATE EXIT [E]{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(status, 48, 565, 22, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("[ARROWS OR WASD] MOVE    [R] RESET    [ESC] GAME LIST", 48, 642, 16, TerminalUi.ImsaiDim);
    }
}
