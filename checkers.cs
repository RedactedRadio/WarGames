using System.Numerics;
using Raylib_cs;

sealed class CheckersGame
{
    private const int BoardSize = 8;
    private const int Cell = 60;
    private const int OriginX = 360;
    private const int OriginY = 112;

    // ' ' empty, 'x'/'X' player man/king, 'o'/'O' Joshua man/king
    private readonly char[,] _board = new char[BoardSize, BoardSize];
    private (int Row, int Col)? _selected;
    private (int Row, int Col)? _chainPiece;
    private bool _joshuaTurn;
    private double _nextAiMoveAt;
    private string _status = "";
    private bool _gameOver;

    private readonly record struct Move(int FromR, int FromC, int ToR, int ToC, bool IsJump)
    {
        public int CapR => (FromR + ToR) / 2;
        public int CapC => (FromC + ToC) / 2;
    }

    public void Reset()
    {
        for (int r = 0; r < BoardSize; r++)
        {
            for (int c = 0; c < BoardSize; c++)
            {
                _board[r, c] = ' ';
                if ((r + c) % 2 == 1)
                {
                    if (r < 3)
                        _board[r, c] = 'o';
                    else if (r > 4)
                        _board[r, c] = 'x';
                }
            }
        }

        _selected = null;
        _chainPiece = null;
        _joshuaTurn = false;
        _nextAiMoveAt = 0;
        _status = "YOUR MOVE: CLICK A FRONT-ROW PIECE (X)";
        _gameOver = false;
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

        if (_joshuaTurn)
        {
            if (Raylib.GetTime() >= _nextAiMoveAt)
                RunJoshuaStep(audio);
            return false;
        }

        if (!Raylib.IsMouseButtonPressed(MouseButton.Left))
            return false;

        Vector2 mouse = GetVirtualMousePosition();
        int col = (int)Math.Floor((mouse.X - OriginX) / Cell);
        int row = (int)Math.Floor((mouse.Y - OriginY) / Cell);
        if (row < 0 || row >= BoardSize || col < 0 || col >= BoardSize)
            return false;

        List<Move> legal = GetLegalMoves(_board, playerIsX: true, _chainPiece);

        if (_selected is var (selR, selC))
        {
            int matchIdx = legal.FindIndex(m =>
                m.FromR == selR && m.FromC == selC && m.ToR == row && m.ToC == col);

            if (matchIdx >= 0)
            {
                Move chosen = legal[matchIdx];
                bool promoted = ApplyMove(_board, chosen);
                Raylib.PlaySound(chosen.IsJump ? audio.ModemChime : audio.KeyClick);

                if (chosen.IsJump && !promoted && GetJumpsForPiece(_board, chosen.ToR, chosen.ToC, playerIsX: true).Count > 0)
                {
                    _chainPiece = (chosen.ToR, chosen.ToC);
                    _selected = (chosen.ToR, chosen.ToC);
                    _status = "MULTI-JUMP AVAILABLE";
                    return false;
                }

                _chainPiece = null;
                _selected = null;

                if (GetLegalMoves(_board, playerIsX: false, null).Count == 0)
                {
                    _gameOver = true;
                    _status = "WINNER: PLAYER";
                    Raylib.PlaySound(audio.ModemChime);
                    return false;
                }

                _joshuaTurn = true;
                _nextAiMoveAt = Raylib.GetTime() + 0.42;
                _status = "JOSHUA IS COMPUTING...";
                return false;
            }
        }

        if (_chainPiece is null && IsOwnedBy(_board[row, col], playerIsX: true))
        {
            bool hasMove = legal.Any(m => m.FromR == row && m.FromC == col);
            _selected = hasMove ? (row, col) : null;
            _status = hasMove
                ? "CLICK A YELLOW RING (DIAGONAL MOVE)"
                : legal.Any(m => m.IsJump)
                    ? "JUMP REQUIRED WITH ANOTHER PIECE"
                    : "BLOCKED: PICK A FRONT-ROW PIECE";
            Raylib.PlaySound(audio.KeyClick);
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        int playerPieces = CountPieces(playerIsX: true);
        int joshuaPieces = CountPieces(playerIsX: false);

        TerminalUi.DrawText(
            $"CHECKERS // PLAYER (X:{playerPieces}) VS WPOR (O:{joshuaPieces})",
            48,
            38,
            24,
            TerminalUi.ImsaiGreen,
            TerminalUi.ImsaiDim);

        List<Move> highlights = !_gameOver && !_joshuaTurn && _selected is var (sr, sc)
            ? GetLegalMoves(_board, playerIsX: true, _chainPiece)
                .Where(m => m.FromR == sr && m.FromC == sc)
                .ToList()
            : [];

        Raylib.DrawRectangleLines(OriginX - 2, OriginY - 2, BoardSize * Cell + 4, BoardSize * Cell + 4, TerminalUi.ImsaiGreen);

        for (int r = 0; r < BoardSize; r++)
        {
            for (int c = 0; c < BoardSize; c++)
            {
                int x = OriginX + c * Cell;
                int y = OriginY + r * Cell;

                if ((r + c) % 2 == 1)
                {
                    Raylib.DrawRectangle(x, y, Cell, Cell, new Color(10, 34, 17, 255));
                    if (_board[r, c] == ' ')
                        Raylib.DrawPixel(x + Cell / 2, y + Cell / 2, TerminalUi.ImsaiDim);
                }

                if (_selected == (r, c))
                    Raylib.DrawRectangleLinesEx(new Rectangle(x + 2, y + 2, Cell - 4, Cell - 4), 2.5f, TerminalUi.AmberWarn);

                if (highlights.Any(m => m.ToR == r && m.ToC == c))
                    Raylib.DrawCircleLines(x + Cell / 2, y + Cell / 2, 11, TerminalUi.AmberWarn);

                char piece = _board[r, c];
                if (piece != ' ')
                {
                    bool isPlayer = IsOwnedBy(piece, playerIsX: true);
                    bool isKing = char.IsUpper(piece);
                    Color ringColor = isPlayer ? TerminalUi.ImsaiGreen : TerminalUi.AmberWarn;
                    int cx = x + Cell / 2;
                    int cy = y + Cell / 2;

                    Raylib.DrawCircleLines(cx, cy, 20, ringColor);
                    if (isKing)
                        Raylib.DrawCircleLines(cx, cy, 15, ringColor);

                    string label = isKing ? "K" : (isPlayer ? "X" : "O");
                    TerminalUi.DrawText(label, cx - 7, cy - 11, 22, ringColor, TerminalUi.ImsaiDim);
                }
            }
        }

        string footer = _gameOver ? _status : $"{_status}{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(footer, 48, 608, 20, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("[CLICK] SELECT & MOVE DIAGONALLY    [R] NEW GAME    [ESC] GAME LIST", 48, 648, 16, TerminalUi.ImsaiDim);
    }

    private static Vector2 GetVirtualMousePosition()
    {
        Vector2 raw = Raylib.GetMousePosition();
        float scaleX = TerminalUi.ScreenW / (float)Math.Max(1, Raylib.GetScreenWidth());
        float scaleY = TerminalUi.ScreenH / (float)Math.Max(1, Raylib.GetScreenHeight());
        return new Vector2(raw.X * scaleX, raw.Y * scaleY);
    }

    private void RunJoshuaStep(SynthAudio audio)
    {
        List<Move> moves = GetLegalMoves(_board, playerIsX: false, _chainPiece);
        if (moves.Count == 0)
        {
            _gameOver = true;
            _status = "WINNER: PLAYER";
            return;
        }

        Move best = moves[0];
        int bestScore = int.MinValue;

        foreach (Move move in moves)
        {
            char[,] copy = (char[,])_board.Clone();
            bool promoted = ApplyMove(copy, move);
            bool chainAgain = move.IsJump && !promoted && GetJumpsForPiece(copy, move.ToR, move.ToC, playerIsX: false).Count > 0;
            int score = EvaluateBoard(copy) + (chainAgain ? 35 : 0) + (promoted ? 45 : 0) + Random.Shared.Next(0, 6);

            if (!chainAgain)
            {
                List<Move> replies = GetLegalMoves(copy, playerIsX: true, null);
                if (replies.Count == 0)
                {
                    score = 10000;
                }
                else
                {
                    int worstReply = int.MaxValue;
                    foreach (Move reply in replies)
                    {
                        char[,] afterReply = (char[,])copy.Clone();
                        ApplyMove(afterReply, reply);
                        worstReply = Math.Min(worstReply, EvaluateBoard(afterReply));
                    }
                    score = worstReply + Random.Shared.Next(0, 5);
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = move;
            }
        }

        bool didPromote = ApplyMove(_board, best);
        Raylib.PlaySound(best.IsJump ? audio.ModemChime : audio.KeyClick);

        if (best.IsJump && !didPromote && GetJumpsForPiece(_board, best.ToR, best.ToC, playerIsX: false).Count > 0)
        {
            _chainPiece = (best.ToR, best.ToC);
            _nextAiMoveAt = Raylib.GetTime() + 0.32;
            return;
        }

        _chainPiece = null;
        _joshuaTurn = false;

        if (GetLegalMoves(_board, playerIsX: true, null).Count == 0)
        {
            _gameOver = true;
            _status = "WINNER: WPOR";
            return;
        }

        _status = "YOUR MOVE: CLICK A PIECE (X)";
    }

    private int CountPieces(bool playerIsX)
    {
        int count = 0;
        for (int r = 0; r < BoardSize; r++)
            for (int c = 0; c < BoardSize; c++)
                if (IsOwnedBy(_board[r, c], playerIsX))
                    count++;
        return count;
    }

    private static bool IsOwnedBy(char piece, bool playerIsX) =>
        playerIsX ? piece is 'x' or 'X' : piece is 'o' or 'O';

    private static bool ApplyMove(char[,] board, Move move)
    {
        char piece = board[move.FromR, move.FromC];
        board[move.FromR, move.FromC] = ' ';
        if (move.IsJump)
            board[move.CapR, move.CapC] = ' ';

        bool promoted = false;
        if (piece == 'x' && move.ToR == 0)
        {
            piece = 'X';
            promoted = true;
        }
        else if (piece == 'o' && move.ToR == BoardSize - 1)
        {
            piece = 'O';
            promoted = true;
        }

        board[move.ToR, move.ToC] = piece;
        return promoted;
    }

    private static List<Move> GetLegalMoves(char[,] board, bool playerIsX, (int Row, int Col)? forcedPiece)
    {
        if (forcedPiece is var (fr, fc))
            return GetJumpsForPiece(board, fr, fc, playerIsX);

        List<Move> jumps = [];
        List<Move> steps = [];

        for (int r = 0; r < BoardSize; r++)
        {
            for (int c = 0; c < BoardSize; c++)
            {
                if (!IsOwnedBy(board[r, c], playerIsX))
                    continue;

                jumps.AddRange(GetJumpsForPiece(board, r, c, playerIsX));
                foreach (int dr in GetRowDirections(board[r, c]))
                {
                    foreach (int dc in new[] { -1, 1 })
                    {
                        int nr = r + dr;
                        int nc = c + dc;
                        if (InBounds(nr, nc) && board[nr, nc] == ' ')
                            steps.Add(new Move(r, c, nr, nc, IsJump: false));
                    }
                }
            }
        }

        return jumps.Count > 0 ? jumps : steps;
    }

    private static List<Move> GetJumpsForPiece(char[,] board, int r, int c, bool playerIsX)
    {
        List<Move> jumps = [];
        char piece = board[r, c];

        foreach (int dr in GetRowDirections(piece))
        {
            foreach (int dc in new[] { -1, 1 })
            {
                int midR = r + dr;
                int midC = c + dc;
                int landR = r + dr * 2;
                int landC = c + dc * 2;

                if (InBounds(landR, landC) &&
                    IsOwnedBy(board[midR, midC], !playerIsX) &&
                    board[landR, landC] == ' ')
                {
                    jumps.Add(new Move(r, c, landR, landC, IsJump: true));
                }
            }
        }

        return jumps;
    }

    private static int[] GetRowDirections(char piece) => piece switch
    {
        'x' => [-1],
        'o' => [1],
        'X' or 'O' => [-1, 1],
        _ => []
    };

    private static bool InBounds(int r, int c) =>
        r >= 0 && r < BoardSize && c >= 0 && c < BoardSize;

    private static int EvaluateBoard(char[,] board)
    {
        int score = 0;
        for (int r = 0; r < BoardSize; r++)
        {
            for (int c = 0; c < BoardSize; c++)
            {
                score += board[r, c] switch
                {
                    'o' => 100 + r * 4,
                    'O' => 175,
                    'x' => -(100 + (BoardSize - 1 - r) * 4),
                    'X' => -175,
                    _ => 0
                };
            }
        }
        return score;
    }
}
