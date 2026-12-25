using System.Numerics;
using System.Text;
using Raylib_cs;

enum ScreenState
{
    Dialup,
    Logon,
    GamesMenu,
    SideSelect,
    FalkensMaze,
    Checkers,
    Poker,
    DesertWarfare,
    AirToGround,
    FighterCombat,
    GuerrillaEngagement,
    TheaterwideTactical,
    TicTacToe,
    BlackJack,
    WarMap
}

enum SideChoice
{
    UnitedStates,
    SovietUnion
}

readonly record struct CityTarget(string Name, Vector2 Pos);

sealed class MissileArc
{
    public Vector2 Launch { get; init; }
    public Vector2 Peak { get; init; }
    public Vector2 Target { get; init; }
    public string TargetName { get; init; } = "";
    public float Progress { get; set; }
    public float Speed { get; init; }
    public bool IsCounterStrike { get; init; }
    public bool ImpactCounted { get; set; }
    public int CasualtiesMillions { get; init; }
}

static class TerminalUi
{
    public const int ScreenW = 1200;
    public const int ScreenH = 700;

    public static readonly Color ImsaiBlack = new(2, 9, 4, 255);
    public static readonly Color ImsaiGreen = new(95, 255, 130, 255);
    public static readonly Color ImsaiDim = new(38, 155, 68, 255);

    public static readonly Color CrtBlack = new(3, 8, 12, 255);
    public static readonly Color CyanGlow = new(75, 230, 255, 255);
    public static readonly Color CyanDim = new(32, 125, 160, 255);
    public static readonly Color AlertRed = new(255, 80, 70, 255);
    public static readonly Color AmberWarn = new(255, 205, 85, 255);

    private static Font _monoFont;
    private static bool _customFontLoaded;

    public static readonly string[] Games =
    [
        "FALKEN'S MAZE",
        "BLACK JACK",
        "GIN RUMMY",
        "HEARTS",
        "BRIDGE",
        "CHECKERS",
        "CHESS",
        "POKER",
        "TIC-TAC-TOE",
        "FIGHTER COMBAT",
        "GUERRILLA ENGAGEMENT",
        "DESERT WARFARE",
        "AIR-TO-GROUND ACTIONS",
        "THEATERWIDE TACTICAL WARFARE",
        "THEATERWIDE BIOTOXIC AND CHEMICAL WARFARE",
        "GLOBAL THERMONUCLEAR WAR"
    ];

    public static void LoadFont()
    {
        string[] candidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationMono-Bold.ttf",
            "/usr/share/fonts/truetype/ubuntu/UbuntuMono-B.ttf",
            "/usr/share/fonts/truetype/freefont/FreeMonoBold.ttf"
        ];

        foreach (string path in candidates)
        {
            if (!File.Exists(path))
                continue;

            _monoFont = Raylib.LoadFontEx(path, 36, null, 95);
            if (_monoFont.Texture.Id != 0)
            {
                Raylib.SetTextureFilter(_monoFont.Texture, TextureFilter.Bilinear);
                _customFontLoaded = true;
                return;
            }
        }

        _monoFont = Raylib.GetFontDefault();
        _customFontLoaded = false;
    }

    public static void UnloadFont()
    {
        if (_customFontLoaded)
        {
            Raylib.UnloadFont(_monoFont);
            _customFontLoaded = false;
        }
    }

    public static void DrawText(string text, int x, int y, int size, Color core, Color glow)
    {
        float spacing = Math.Max(1f, size * 0.04f);
        Raylib.DrawTextEx(_monoFont, text, new Vector2(x, y), size, spacing, core);
    }

    public static void DrawMutedText(string text, int x, int y, int size, Color color)
    {
        float spacing = Math.Max(1f, size * 0.04f);
        Raylib.DrawTextEx(_monoFont, text, new Vector2(x, y), size, spacing, color);
    }

    public static bool ReadTypedText(StringBuilder buffer)
    {
        bool changed = false;
        int key = Raylib.GetCharPressed();
        while (key > 0)
        {
            if (key >= 32 && key <= 125 && buffer.Length < 48)
            {
                buffer.Append((char)key);
                changed = true;
            }
            key = Raylib.GetCharPressed();
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && buffer.Length > 0)
        {
            buffer.Remove(buffer.Length - 1, 1);
            changed = true;
        }

        return changed;
    }
}
