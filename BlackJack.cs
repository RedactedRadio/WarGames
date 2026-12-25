using Raylib_cs;

sealed class BlackJackGame
{
    private readonly List<string> _deck = [];
    private readonly List<string> _player = [];
    private readonly List<string> _dealer = [];
    private bool _roundOver;
    private string _outcome = "";

    public void Deal()
    {
        BuildShuffledDeck();
        _player.Clear();
        _dealer.Clear();
        _roundOver = false;
        _outcome = "";

        _player.Add(DrawCard());
        _dealer.Add(DrawCard());
        _player.Add(DrawCard());
        _dealer.Add(DrawCard());

        if (HandValue(_player) == 21)
            FinishDealerTurn();
    }

    public bool Update(SynthAudio audio)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            return true;

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            Raylib.PlaySound(audio.KeyClick);
            Deal();
        }
        else if (!_roundOver && Raylib.IsKeyPressed(KeyboardKey.H))
        {
            Raylib.PlaySound(audio.KeyClick);
            _player.Add(DrawCard());
            if (HandValue(_player) >= 21)
                FinishDealerTurn();
        }
        else if (!_roundOver && Raylib.IsKeyPressed(KeyboardKey.S))
        {
            Raylib.PlaySound(audio.ModemChime);
            FinishDealerTurn();
        }

        return false;
    }

    public void Draw(bool cursorOn)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        TerminalUi.DrawText("BLACK JACK // PLAYER VS WPOR", 48, 48, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        string dealerCards = _roundOver
            ? string.Join("   ", _dealer)
            : $"{_dealer[0]}   [??]";
        string dealerLabel = _roundOver ? $"WPOR ({HandValue(_dealer)}):" : "WPOR:";

        TerminalUi.DrawText(dealerLabel, 48, 145, 22, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawText(dealerCards, 68, 190, 32, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        TerminalUi.DrawText($"PLAYER ({HandValue(_player)}):", 48, 305, 22, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawText(string.Join("   ", _player), 68, 350, 32, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        string prompt = _roundOver
            ? _outcome
            : $"ACTION: [H] HIT  OR  [S] STAND{(cursorOn ? "_" : "")}";
        TerminalUi.DrawText(prompt, 48, 515, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        Raylib.DrawText("[H] HIT    [S] STAND    [R] DEAL NEW HAND    [ESC] GAME LIST", 48, 645, 16, TerminalUi.ImsaiDim);
    }

    private void FinishDealerTurn()
    {
        _roundOver = true;
        int playerVal = HandValue(_player);

        if (playerVal > 21)
        {
            _outcome = "BUST. WINNER: WPOR";
            return;
        }

        while (HandValue(_dealer) < 17)
            _dealer.Add(DrawCard());

        int dealerVal = HandValue(_dealer);
        if (dealerVal > 21 || playerVal > dealerVal)
            _outcome = "WINNER: PLAYER";
        else if (dealerVal > playerVal)
            _outcome = "WINNER: WPOR";
        else
            _outcome = "PUSH // WINNER: NONE";
    }

    private void BuildShuffledDeck()
    {
        string[] ranks = ["A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K"];
        string[] suits = ["S", "H", "D", "C"];
        _deck.Clear();

        foreach (string s in suits)
            foreach (string r in ranks)
                _deck.Add($"{r}{s}");

        for (int i = _deck.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }

    private string DrawCard()
    {
        if (_deck.Count == 0)
            BuildShuffledDeck();
        string card = _deck[^1];
        _deck.RemoveAt(_deck.Count - 1);
        return card;
    }

    private static int HandValue(List<string> hand)
    {
        int total = 0;
        int aces = 0;

        foreach (string card in hand)
        {
            string rank = card[..^1];
            if (rank == "A")
            {
                total += 11;
                aces++;
            }
            else if (rank is "J" or "Q" or "K")
            {
                total += 10;
            }
            else
            {
                total += int.Parse(rank);
            }
        }

        while (total > 21 && aces > 0)
        {
            total -= 10;
            aces--;
        }

        return total;
    }
}
