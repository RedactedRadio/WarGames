using System.Numerics;
using Raylib_cs;

sealed class TicTacToeGame
{
    private readonly char[] _board = Enumerable.Repeat(' ', 9).ToArray();
    private bool _joshuaTurn;
    private double _nextMoveAt;
    private string _result = "";
    private bool _zeroPlayerMode;
    private char _autoTurn = 'X';
    private int _simCount;
    private const int MaxSims = 14;

    public void StartSinglePlayer()
    {
        _zeroPlayerMode = false;
        ResetBoard();
    }

    public bool Update(SynthAudio audio)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            return true;

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            Raylib.PlaySound(audio.KeyClick);
            StartSinglePlayer();
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Zero) || Raylib.IsKeyPressed(KeyboardKey.Kp0) || Raylib.IsKeyPressed(KeyboardKey.Z))
        {
            Raylib.PlaySound(audio.ModemChime);
            _zeroPlayerMode = true;
            ResetBoard();
            _nextMoveAt = Raylib.GetTime() + 0.32;
        }
        else if (_zeroPlayerMode)
        {
            UpdateZeroPlayer(audio);
        }
        else if (_result.Length == 0)
        {
            if (!_joshuaTurn)
            {
                int pressed = ReadCellKey();
                if (pressed >= 0 && _board[pressed] == ' ')
                {
                    _board[pressed] = 'X';
                    Raylib.PlaySound(audio.KeyClick);
                    _result = EvaluateStatus();
                    if (_result.Length == 0)
                    {
                        _joshuaTurn = true;
                        _nextMoveAt = Raylib.GetTime() + 0.45;
                    }
                }
            }
            else if (Raylib.GetTime() >= _nextMoveAt)
            {
                int best = FindBestMove('O');
                if (best >= 0)
                {
                    _board[best] = 'O';
                    Raylib.PlaySound(audio.KeyClick);
                }

                _result = EvaluateStatus();
                _joshuaTurn = false;
            }
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        string header = _zeroPlayerMode
            ? $"TIC-TAC-TOE // ZERO PLAYERS (SIMULATION {Math.Min(_simCount + 1, MaxSims)}/{MaxSims})"
            : "TIC-TAC-TOE // ONE PLAYER (X) VS WPOR (O)";
        TerminalUi.DrawText(header, 48, 46, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        const int originX = 435;
        const int originY = 155;
        const int cell = 110;

        for (int i = 1; i <= 2; i++)
        {
            Raylib.DrawLineEx(
                new Vector2(originX + i * cell, originY),
                new Vector2(originX + i * cell, originY + 3 * cell),
                3f,
                TerminalUi.ImsaiGreen);
            Raylib.DrawLineEx(
                new Vector2(originX, originY + i * cell),
                new Vector2(originX + 3 * cell, originY + i * cell),
                3f,
                TerminalUi.ImsaiGreen);
        }

        for (int idx = 0; idx < 9; idx++)
        {
            int cx = originX + (idx % 3) * cell;
            int cy = originY + (idx / 3) * cell;

            if (_board[idx] == ' ')
                Raylib.DrawText($"{idx + 1}", cx + 10, cy + 8, 18, TerminalUi.ImsaiDim);
            else
                TerminalUi.DrawText($"{_board[idx]}", cx + 34, cy + 26, 58, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        }

        string footer = _result.Length > 0
            ? _result
            : _zeroPlayerMode
                ? "WOPR SELF-PLAY IN PROGRESS..."
                : _joshuaTurn ? "WPOR IS COMPUTING..." : $"YOUR MOVE (PRESS 1-9){(cursorOn ? "_" : "")}";

        TerminalUi.DrawText(footer, 48, 555, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        Raylib.DrawText("[1-9] PLACE X    [0] ZERO PLAYERS    [R] 1-PLAYER RESET    [ESC] GAME LIST", 48, 645, 16, TerminalUi.ImsaiDim);
    }

    private void ResetBoard()
    {
        Array.Fill(_board, ' ');
        _joshuaTurn = false;
        _nextMoveAt = 0;
        _result = "";
        _autoTurn = 'X';
        _simCount = 0;
    }

    private void UpdateZeroPlayer(SynthAudio audio)
    {
        if (_simCount >= MaxSims || Raylib.GetTime() < _nextMoveAt)
            return;

        double stepDelay = Math.Max(0.03, 0.30 - (_simCount * 0.022));

        if (_result.Length > 0)
        {
            _simCount++;
            if (_simCount >= MaxSims)
            {
                _result = "A STRANGE GAME. THE ONLY WINNING MOVE IS NOT TO PLAY.";
                SynthAudio.SpeakJoshua("A strange game. The only winning move is not to play.");
            }
            else
            {
                Array.Fill(_board, ' ');
                _autoTurn = (_simCount % 2 == 0) ? 'X' : 'O';
                _result = "";
                _nextMoveAt = Raylib.GetTime() + stepDelay;
            }
            return;
        }

        bool isEmpty = !_board.Any(c => c != ' ');
        int move = isEmpty ? Random.Shared.Next(0, 9) : FindBestMove(_autoTurn);
        if (move >= 0)
        {
            _board[move] = _autoTurn;
            Raylib.PlaySound(audio.KeyClick);
        }

        _autoTurn = _autoTurn == 'X' ? 'O' : 'X';
        string eval = EvaluateStatus();
        _result = eval;
        _nextMoveAt = Raylib.GetTime() + (eval.Length > 0 ? stepDelay * 1.8 : stepDelay);
    }

    private static int ReadCellKey()
    {
        for (int i = 0; i < 9; i++)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.One + i) || Raylib.IsKeyPressed(KeyboardKey.Kp1 + i))
                return i;
        }
        return -1;
    }

    private char CheckWinner()
    {
        int[][] lines =
        [
            [0, 1, 2], [3, 4, 5], [6, 7, 8],
            [0, 3, 6], [1, 4, 7], [2, 5, 8],
            [0, 4, 8], [2, 4, 6]
        ];

        foreach (int[] line in lines)
        {
            char c = _board[line[0]];
            if (c != ' ' && c == _board[line[1]] && c == _board[line[2]])
                return c;
        }
        return ' ';
    }

    private string EvaluateStatus()
    {
        char w = CheckWinner();
        if (w == 'X') return "WINNER: X";
        if (w == 'O') return "WINNER: O";
        if (!_board.Contains(' ')) return "WINNER: NONE";
        return "";
    }

    private int FindBestMove(char aiMark)
    {
        char opponent = aiMark == 'X' ? 'O' : 'X';
        int bestScore = int.MinValue;
        int bestMove = -1;

        for (int i = 0; i < 9; i++)
        {
            if (_board[i] != ' ') continue;
            _board[i] = aiMark;
            int score = Minimax(aiMark, opponent, isMaximizing: false, depth: 0);
            _board[i] = ' ';

            if (score > bestScore)
            {
                bestScore = score;
                bestMove = i;
            }
        }
        return bestMove;
    }

    private int Minimax(char aiMark, char opponent, bool isMaximizing, int depth)
    {
        char w = CheckWinner();
        if (w == aiMark) return 10 - depth;
        if (w == opponent) return depth - 10;
        if (!_board.Contains(' ')) return 0;

        int best = isMaximizing ? int.MinValue : int.MaxValue;
        for (int i = 0; i < 9; i++)
        {
            if (_board[i] != ' ') continue;
            _board[i] = isMaximizing ? aiMark : opponent;
            int score = Minimax(aiMark, opponent, !isMaximizing, depth + 1);
            _board[i] = ' ';
            best = isMaximizing ? Math.Max(best, score) : Math.Min(best, score);
        }
        return best;
    }
}
