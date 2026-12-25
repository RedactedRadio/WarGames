using Raylib_cs;

sealed class DialupScreen
{
    private const string DialCommand = "ATDT 311-555-0199";
    private double _startedAt;
    private int _lastBeepIndex = -1;
    private bool _handshakePlayed;

    public void Start()
    {
        _startedAt = Raylib.GetTime();
        _lastBeepIndex = -1;
        _handshakePlayed = false;
    }

    public bool Update(SynthAudio audio)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Enter) ||
            Raylib.IsKeyPressed(KeyboardKey.Space) ||
            Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            return true;
        }

        double elapsed = Raylib.GetTime() - _startedAt;
        int typedChars = Math.Min(DialCommand.Length, (int)(elapsed * 9.5));

        if (typedChars > _lastBeepIndex && typedChars > 0 && typedChars <= DialCommand.Length)
        {
            _lastBeepIndex = typedChars;
            char ch = DialCommand[typedChars - 1];
            if (char.IsDigit(ch))
                Raylib.PlaySound(audio.KeyClick);
        }

        if (elapsed >= 2.35 && !_handshakePlayed)
        {
            _handshakePlayed = true;
            Raylib.PlaySound(audio.ModemChime);
        }

        return elapsed >= 3.85;
    }

    public void Draw(bool cursorOn)
    {
        double elapsed = Raylib.GetTime() - _startedAt;
        int typedChars = Math.Min(DialCommand.Length, (int)(elapsed * 9.5));
        string typed = DialCommand[..typedChars];

        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        TerminalUi.DrawMutedText("IMSAI 8080 // ACOUSTIC COUPLER 300 BAUD", 48, 48, 18, TerminalUi.ImsaiDim);
        TerminalUi.DrawText($"> {typed}{(elapsed < 2.0 && cursorOn ? "_" : "")}", 48, 108, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        if (elapsed >= 2.05)
            TerminalUi.DrawMutedText("DIALING SUNNYVALE, CA...", 48, 162, 20, TerminalUi.ImsaiDim);
        if (elapsed >= 2.45)
            TerminalUi.DrawMutedText("RINGING... CARRIER DETECTED (1200/2200 HZ)", 48, 198, 20, TerminalUi.ImsaiDim);
        if (elapsed >= 3.15)
            TerminalUi.DrawText("CONNECT 300", 48, 246, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);

        TerminalUi.DrawMutedText("[ENTER OR SPACE] SKIP TO LOGON", 48, 645, 16, TerminalUi.ImsaiDim);
    }
}
