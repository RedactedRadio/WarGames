using System.Numerics;
using Raylib_cs;

sealed class PokerGame
{
    private readonly List<Card> _deck = [];
    private readonly Card[] _player = new Card[5];
    private readonly Card[] _wopr = new Card[5];
    private readonly bool[] _hold = new bool[5];
    private bool _showdown;
    private string _playerRankLabel = "";
    private string _woprRankLabel = "";
    private string _outcome = "";

    private const int CardStartX = 110;
    private const int CardGap = 198;
    private const int CardW = 162;
    private const int CardH = 128;
    private const int PlayerRowY = 340;
    private const int WoprRowY = 128;

    private readonly record struct Card(int Rank, char Suit)
    {
        public string Label => $"{RankText(Rank)}{Suit}";

        private static string RankText(int r) => r switch
        {
            11 => "J",
            12 => "Q",
            13 => "K",
            14 => "A",
            _ => r.ToString()
        };
    }

    private readonly record struct HandScore(int Category, int[] TieBreakers, string Name);

    public void Deal()
    {
        BuildShuffledDeck();
        for (int i = 0; i < 5; i++)
        {
            _player[i] = DrawCard();
            _wopr[i] = DrawCard();
            _hold[i] = false;
        }

        _showdown = false;
        _playerRankLabel = EvaluateHand(_player).Name;
        _woprRankLabel = "";
        _outcome = "";
    }

    public bool Update(SynthAudio audio)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            return true;

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            Raylib.PlaySound(audio.KeyClick);
            Deal();
            return false;
        }

        if (_showdown)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                Raylib.PlaySound(audio.KeyClick);
                Deal();
            }
            return false;
        }

        for (int i = 0; i < 5; i++)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.One + i) || Raylib.IsKeyPressed(KeyboardKey.Kp1 + i))
            {
                _hold[i] = !_hold[i];
                Raylib.PlaySound(audio.KeyClick);
            }
        }

        if (Raylib.IsMouseButtonPressed(MouseButton.Left))
        {
            Vector2 mouse = GetVirtualMousePosition();
            for (int i = 0; i < 5; i++)
            {
                int x = CardStartX + i * CardGap;
                if (mouse.X >= x && mouse.X <= x + CardW &&
                    mouse.Y >= PlayerRowY && mouse.Y <= PlayerRowY + CardH)
                {
                    _hold[i] = !_hold[i];
                    Raylib.PlaySound(audio.KeyClick);
                }
            }
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            ResolveDraw();
            Raylib.PlaySound(audio.ModemChime);
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        TerminalUi.DrawText("POKER // 5-CARD DRAW VS WOPR", 48, 38, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        string woprHeader = _showdown ? $"WOPR: {_woprRankLabel}" : "WOPR:";
        TerminalUi.DrawText(woprHeader, 110, 92, 20, TerminalUi.AmberWarn, TerminalUi.ImsaiDim);

        for (int i = 0; i < 5; i++)
        {
            int x = CardStartX + i * CardGap;
            Raylib.DrawRectangleLines(x, WoprRowY, CardW, CardH, _showdown ? TerminalUi.AmberWarn : TerminalUi.ImsaiDim);
            string text = _showdown ? _wopr[i].Label : "[???]";
            Color col = _showdown ? TerminalUi.AmberWarn : TerminalUi.ImsaiDim;
            TerminalUi.DrawText(text, x + 36, WoprRowY + 46, 32, col, TerminalUi.ImsaiDim);
        }

        TerminalUi.DrawText($"PLAYER: {_playerRankLabel}", 110, 302, 20, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        for (int i = 0; i < 5; i++)
        {
            int x = CardStartX + i * CardGap;
            bool held = _hold[i];
            Color border = held ? TerminalUi.AmberWarn : TerminalUi.ImsaiGreen;
            Raylib.DrawRectangleLinesEx(new Rectangle(x, PlayerRowY, CardW, CardH), held ? 3f : 1.5f, border);
            TerminalUi.DrawText(_player[i].Label, x + 42, PlayerRowY + 44, 34, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

            string badge = _showdown
                ? $"[{i + 1}]"
                : held ? $"[{i + 1}] HOLD" : $"[{i + 1}] DRAW";
            TerminalUi.DrawMutedText(badge, x + 28, PlayerRowY + CardH + 10, 16, held ? TerminalUi.AmberWarn : TerminalUi.ImsaiDim);
        }

        string status = _showdown
            ? _outcome
            : $"TOGGLE HOLD [1-5 OR CLICK], THEN [ENTER] TO DRAW{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(status, 48, 565, 22, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("[1-5 OR CLICK] HOLD    [ENTER/SPACE] DRAW OR REDEAL    [R] NEW DEAL    [ESC] GAME LIST", 48, 642, 16, TerminalUi.ImsaiDim);
    }

    private void ResolveDraw()
    {
        for (int i = 0; i < 5; i++)
        {
            if (!_hold[i])
                _player[i] = DrawCard();
        }

        bool[] woprHold = ChooseWoprHolds(_wopr);
        for (int i = 0; i < 5; i++)
        {
            if (!woprHold[i])
                _wopr[i] = DrawCard();
        }

        HandScore playerScore = EvaluateHand(_player);
        HandScore woprScore = EvaluateHand(_wopr);
        _playerRankLabel = playerScore.Name;
        _woprRankLabel = woprScore.Name;
        _showdown = true;

        int cmp = CompareScores(playerScore, woprScore);
        _outcome = cmp > 0
            ? $"WINNER: PLAYER ({playerScore.Name} BEATS {woprScore.Name})"
            : cmp < 0
                ? $"WINNER: WOPR ({woprScore.Name} BEATS {playerScore.Name})"
                : $"SPLIT POT // WINNER: NONE ({playerScore.Name})";
    }

    private static bool[] ChooseWoprHolds(Card[] hand)
    {
        bool[] keep = new bool[5];
        HandScore current = EvaluateHand(hand);
        if (current.Category >= 4)
        {
            Array.Fill(keep, true);
            return keep;
        }

        Dictionary<int, int> counts = hand
            .GroupBy(c => c.Rank)
            .ToDictionary(g => g.Key, g => g.Count());

        bool hasPairOrBetter = counts.Values.Any(v => v >= 2);
        if (hasPairOrBetter)
        {
            for (int i = 0; i < 5; i++)
                keep[i] = counts[hand[i].Rank] >= 2;
            return keep;
        }

        int[] topTwo = hand
            .Select((c, idx) => (c.Rank, idx))
            .OrderByDescending(x => x.Rank)
            .Take(2)
            .Select(x => x.idx)
            .ToArray();

        foreach (int idx in topTwo)
            keep[idx] = true;

        return keep;
    }

    private static int CompareScores(HandScore a, HandScore b)
    {
        if (a.Category != b.Category)
            return a.Category.CompareTo(b.Category);

        int len = Math.Min(a.TieBreakers.Length, b.TieBreakers.Length);
        for (int i = 0; i < len; i++)
        {
            if (a.TieBreakers[i] != b.TieBreakers[i])
                return a.TieBreakers[i].CompareTo(b.TieBreakers[i]);
        }

        return 0;
    }

    private static HandScore EvaluateHand(Card[] hand)
    {
        int[] ranksDesc = hand.Select(c => c.Rank).OrderByDescending(r => r).ToArray();
        bool flush = hand.All(c => c.Suit == hand[0].Suit);

        int straightHigh = 0;
        int[] distinct = ranksDesc.Distinct().ToArray();
        if (distinct.Length == 5)
        {
            if (distinct[0] - distinct[4] == 4)
                straightHigh = distinct[0];
            else if (distinct.SequenceEqual([14, 5, 4, 3, 2]))
                straightHigh = 5;
        }

        var groups = hand
            .GroupBy(c => c.Rank)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Key)
            .ToArray();

        if (straightHigh > 0 && flush)
            return new HandScore(8, [straightHigh], straightHigh == 14 ? "ROYAL FLUSH" : "STRAIGHT FLUSH");
        if (groups[0].Count() == 4)
            return new HandScore(7, [groups[0].Key, groups[1].Key], "FOUR OF A KIND");
        if (groups[0].Count() == 3 && groups[1].Count() == 2)
            return new HandScore(6, [groups[0].Key, groups[1].Key], "FULL HOUSE");
        if (flush)
            return new HandScore(5, ranksDesc, "FLUSH");
        if (straightHigh > 0)
            return new HandScore(4, [straightHigh], "STRAIGHT");
        if (groups[0].Count() == 3)
            return new HandScore(3, groups.Select(g => g.Key).ToArray(), "THREE OF A KIND");
        if (groups[0].Count() == 2 && groups[1].Count() == 2)
            return new HandScore(2, groups.Select(g => g.Key).ToArray(), "TWO PAIR");
        if (groups[0].Count() == 2)
            return new HandScore(1, groups.Select(g => g.Key).ToArray(), "ONE PAIR");

        return new HandScore(0, ranksDesc, "HIGH CARD");
    }

    private void BuildShuffledDeck()
    {
        char[] suits = ['S', 'H', 'D', 'C'];
        _deck.Clear();

        foreach (char s in suits)
            for (int r = 2; r <= 14; r++)
                _deck.Add(new Card(r, s));

        for (int i = _deck.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }

    private Card DrawCard()
    {
        if (_deck.Count == 0)
            BuildShuffledDeck();
        Card card = _deck[^1];
        _deck.RemoveAt(_deck.Count - 1);
        return card;
    }

    private static Vector2 GetVirtualMousePosition()
    {
        Vector2 raw = Raylib.GetMousePosition();
        float scaleX = TerminalUi.ScreenW / (float)Math.Max(1, Raylib.GetScreenWidth());
        float scaleY = TerminalUi.ScreenH / (float)Math.Max(1, Raylib.GetScreenHeight());
        return new Vector2(raw.X * scaleX, raw.Y * scaleY);
    }
}
