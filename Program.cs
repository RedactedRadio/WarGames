using System.Text;
using Raylib_cs;

Raylib.SetConfigFlags(ConfigFlags.ResizableWindow);
Raylib.InitWindow(TerminalUi.ScreenW, TerminalUi.ScreenH, "WOPR // IMSAI 8080");
Raylib.SetExitKey(KeyboardKey.Null);
Raylib.SetTargetFPS(60);
Raylib.InitAudioDevice();
TerminalUi.LoadFont();

RenderTexture2D crtTarget = Raylib.LoadRenderTexture(TerminalUi.ScreenW, TerminalUi.ScreenH);
const string crtFragmentShader = """
#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
uniform sampler2D texture0;
uniform float time;
out vec4 finalColor;

void main()
{
    vec2 uv = fragTexCoord * 2.0 - 1.0;
    vec2 sampleUv = fragTexCoord;

    vec2 px = vec2(1.0 / 1200.0, 1.0 / 700.0);
    vec3 core = texture(texture0, sampleUv).rgb;
    vec3 bloom = (
        texture(texture0, sampleUv + vec2(px.x, 0.0)).rgb +
        texture(texture0, sampleUv - vec2(px.x, 0.0)).rgb +
        texture(texture0, sampleUv + vec2(0.0, px.y)).rgb +
        texture(texture0, sampleUv - vec2(0.0, px.y)).rgb
    ) * 0.25;

    vec3 col = core + bloom * 0.14;
    float scan = 0.96 + 0.04 * sin(sampleUv.y * 700.0 * 3.14159 + time * 2.0);
    float vignette = 1.0 - 0.10 * dot(uv, uv);
    finalColor = vec4(col * scan * vignette, 1.0);
}
""";
Shader crtShader = Raylib.LoadShaderFromMemory(null, crtFragmentShader);
int shaderTimeLoc = Raylib.GetShaderLocation(crtShader, "time");

var audio = new SynthAudio();
var dialup = new DialupScreen();
dialup.Start();
var falkensMaze = new FalkensMazeGame();
var checkers = new CheckersGame();
var poker = new PokerGame();
var desertWarfare = new DesertWarfareGame();
var airToGround = new AirToGroundGame();
var fighterCombat = new FighterCombatGame();
var guerrillaEngagement = new GuerrillaEngagementGame();
var theaterwideTactical = new TheaterwideTacticalGame();
var ticTacToe = new TicTacToeGame();
var blackJack = new BlackJackGame();
var warMap = new WarMapScreen();

var state = ScreenState.Dialup;
var input = new StringBuilder();
string statusMessage = "";
double stateEnteredAt = Raylib.GetTime();

while (!Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();
    float now = (float)Raylib.GetTime();
    bool cursorOn = ((int)(now * 2f) % 2) == 0;
    Raylib.SetShaderValue(crtShader, shaderTimeLoc, now, ShaderUniformDataType.Float);

    if (state == ScreenState.Dialup)
    {
        if (dialup.Update(audio))
        {
            state = ScreenState.Logon;
            stateEnteredAt = Raylib.GetTime();
        }
    }
    else if (state is ScreenState.Logon or ScreenState.GamesMenu or ScreenState.SideSelect)
    {
        if (TerminalUi.ReadTypedText(input))
            Raylib.PlaySound(audio.KeyClick);

        if (state == ScreenState.SideSelect && Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            input.Clear();
            state = ScreenState.GamesMenu;
            stateEnteredAt = Raylib.GetTime();
            statusMessage = "SHALL WE PLAY A GAME?";
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            string cmd = input.ToString().Trim().ToUpperInvariant();
            input.Clear();

            if (state == ScreenState.Logon)
            {
                if (cmd == "JOSHUA")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    SynthAudio.SpeakJoshua("Greetings Professor Falken. Shall we play a game?");
                    state = ScreenState.GamesMenu;
                    stateEnteredAt = Raylib.GetTime();
                    statusMessage = "GREETINGS PROFESSOR FALKEN. SHALL WE PLAY A GAME?";
                }
                else if (cmd == "HELP LOGON")
                {
                    Raylib.PlaySound(audio.KeyClick);
                    statusMessage = "HELP NOT AVAILABLE";
                }
                else if (cmd.Length > 0)
                {
                    Raylib.PlaySound(audio.LaunchAlarm);
                    statusMessage = "IDENTIFICATION NOT RECOGNIZED BY SYSTEM -- CONNECTION TERMINATED";
                }
            }
            else if (state == ScreenState.GamesMenu)
            {
                if (cmd == "GLOBAL THERMONUCLEAR WAR")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    state = ScreenState.SideSelect;
                    stateEnteredAt = Raylib.GetTime();
                    statusMessage = "";
                }
                else if (cmd is "FALKEN'S MAZE" or "FALKENS MAZE")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    falkensMaze.Reset();
                    state = ScreenState.FalkensMaze;
                }
                else if (cmd == "CHECKERS")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    checkers.Reset();
                    state = ScreenState.Checkers;
                }
                else if (cmd == "POKER")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    poker.Deal();
                    state = ScreenState.Poker;
                }
                else if (cmd is "DESERT WARFARE" or "DESERT WAREFARE")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    desertWarfare.Reset();
                    state = ScreenState.DesertWarfare;
                }
                else if (cmd is "AIR-TO-GROUND ACTIONS" or "AIR TO GROUND ACTIONS" or "AIR TO GROUND")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    airToGround.Reset();
                    state = ScreenState.AirToGround;
                }
                else if (cmd is "FIGHTER COMBAT" or "FIGHER COMBAT")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    fighterCombat.Reset();
                    state = ScreenState.FighterCombat;
                }
                else if (cmd is "GUERRILLA ENGAGEMENT" or "GUERILLA ENGAGEMENT")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    guerrillaEngagement.Reset();
                    state = ScreenState.GuerrillaEngagement;
                }
                else if (cmd is "THEATERWIDE TACTICAL WARFARE" or "TACTICAL WARFARE")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    theaterwideTactical.Reset();
                    state = ScreenState.TheaterwideTactical;
                }
                else if (cmd is "TIC-TAC-TOE" or "TIC TAC TOE")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    ticTacToe.StartSinglePlayer();
                    state = ScreenState.TicTacToe;
                }
                else if (cmd is "BLACK JACK" or "BLACKJACK")
                {
                    Raylib.PlaySound(audio.ModemChime);
                    blackJack.Deal();
                    state = ScreenState.BlackJack;
                }
                else if (cmd == "LIST GAMES")
                {
                    Raylib.PlaySound(audio.KeyClick);
                    stateEnteredAt = Raylib.GetTime();
                    statusMessage = "GAMES:";
                }
                else if (TerminalUi.Games.Contains(cmd))
                {
                    Raylib.PlaySound(audio.KeyClick);
                    statusMessage = $"{cmd} IS OFFLINE. SELECT A HIGHLIGHTED GAME.";
                }
                else if (cmd.Length > 0)
                {
                    Raylib.PlaySound(audio.KeyClick);
                    statusMessage = "GAME NOT FOUND. TYPE THE EXACT TITLE FROM THE LIST.";
                }
            }
            else if (state == ScreenState.SideSelect)
            {
                if (cmd is "1" or "UNITED STATES" or "US" or "USA")
                {
                    warMap.Start(SideChoice.UnitedStates, audio);
                    state = ScreenState.WarMap;
                }
                else if (cmd is "2" or "SOVIET UNION" or "USSR")
                {
                    warMap.Start(SideChoice.SovietUnion, audio);
                    state = ScreenState.WarMap;
                }
                else if (cmd.Length > 0)
                {
                    Raylib.PlaySound(audio.KeyClick);
                    statusMessage = "PLEASE CHOOSE ONE: 1. UNITED STATES  OR  2. SOVIET UNION";
                }
            }
        }
    }
    else if (state == ScreenState.FalkensMaze && falkensMaze.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.Checkers && checkers.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.Poker && poker.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.DesertWarfare && desertWarfare.Update(dt, audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.AirToGround && airToGround.Update(dt, audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.FighterCombat && fighterCombat.Update(dt, audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.GuerrillaEngagement && guerrillaEngagement.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.TheaterwideTactical && theaterwideTactical.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.TicTacToe && ticTacToe.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.BlackJack && blackJack.Update(audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }
    else if (state == ScreenState.WarMap && warMap.Update(dt, audio))
    {
        state = ScreenState.GamesMenu;
        stateEnteredAt = Raylib.GetTime();
        statusMessage = "SHALL WE PLAY A GAME?";
    }

    Raylib.BeginTextureMode(crtTarget);
    if (state == ScreenState.Dialup)
    {
        dialup.Draw(cursorOn);
    }
    else if (state == ScreenState.Logon)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        TerminalUi.DrawText("LOGON:", 48, 56, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawText($"{input}{(cursorOn ? "_" : "")}", 168, 56, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        if (statusMessage.Length > 0)
            TerminalUi.DrawMutedText(statusMessage, 48, 112, 20, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("HINT: TYPE JOSHUA (OR HELP LOGON) AND PRESS ENTER", 48, 645, 16, TerminalUi.ImsaiDim);
    }
    else if (state == ScreenState.GamesMenu)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        int visibleGames = Math.Min(TerminalUi.Games.Length, (int)((Raylib.GetTime() - stateEnteredAt) * 18));
        TerminalUi.DrawText(statusMessage, 48, 34, 22, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("GAMES:", 48, 72, 20, TerminalUi.ImsaiDim);

        for (int i = 0; i < visibleGames; i++)
        {
            string title = TerminalUi.Games[i];
            bool playable = title is
                "FALKEN'S MAZE" or
                "BLACK JACK" or
                "CHECKERS" or
                "POKER" or
                "TIC-TAC-TOE" or
                "FIGHTER COMBAT" or
                "GUERRILLA ENGAGEMENT" or
                "DESERT WARFARE" or
                "AIR-TO-GROUND ACTIONS" or
                "THEATERWIDE TACTICAL WARFARE" or
                "GLOBAL THERMONUCLEAR WAR";
            if (playable)
                TerminalUi.DrawText(title, 68, 104 + (i * 27), 20, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
            else
                TerminalUi.DrawMutedText(title, 68, 104 + (i * 27), 20, TerminalUi.ImsaiDim);
        }

        TerminalUi.DrawText($"> {input}{(cursorOn ? "_" : "")}", 48, 588, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("HIGHLIGHTED TITLES ARE PLAYABLE -- TYPE NAME AND PRESS ENTER", 48, 638, 16, TerminalUi.ImsaiDim);
    }
    else if (state == ScreenState.SideSelect)
    {
        Raylib.ClearBackground(TerminalUi.ImsaiBlack);
        TerminalUi.DrawText("WHICH SIDE DO YOU WANT?", 48, 84, 26, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawText("  1. UNITED STATES", 48, 152, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawText("  2. SOVIET UNION", 48, 198, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        if (statusMessage.Length > 0)
            TerminalUi.DrawMutedText(statusMessage, 48, 264, 20, TerminalUi.ImsaiDim);
        TerminalUi.DrawText($"PLEASE CHOOSE ONE: {input}{(cursorOn ? "_" : "")}", 48, 326, 24, TerminalUi.ImsaiGreen, TerminalUi.ImsaiDim);
        TerminalUi.DrawMutedText("TYPE 1, 2, UNITED STATES, OR SOVIET UNION    [ESC] GAME LIST", 48, 645, 16, TerminalUi.ImsaiDim);
    }
    else if (state == ScreenState.FalkensMaze)
    {
        falkensMaze.Draw(cursorOn);
    }
    else if (state == ScreenState.Checkers)
    {
        checkers.Draw(cursorOn);
    }
    else if (state == ScreenState.Poker)
    {
        poker.Draw(cursorOn);
    }
    else if (state == ScreenState.DesertWarfare)
    {
        desertWarfare.Draw(cursorOn);
    }
    else if (state == ScreenState.AirToGround)
    {
        airToGround.Draw(cursorOn);
    }
    else if (state == ScreenState.FighterCombat)
    {
        fighterCombat.Draw(cursorOn);
    }
    else if (state == ScreenState.GuerrillaEngagement)
    {
        guerrillaEngagement.Draw(cursorOn);
    }
    else if (state == ScreenState.TheaterwideTactical)
    {
        theaterwideTactical.Draw(cursorOn);
    }
    else if (state == ScreenState.TicTacToe)
    {
        ticTacToe.Draw(cursorOn);
    }
    else if (state == ScreenState.BlackJack)
    {
        blackJack.Draw(cursorOn);
    }
    else
    {
        warMap.Draw(now);
    }
    Raylib.EndTextureMode();

    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);
    Raylib.BeginShaderMode(crtShader);
    var src = new Rectangle(0, 0, crtTarget.Texture.Width, -crtTarget.Texture.Height);
    var dst = new Rectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
    Raylib.DrawTexturePro(crtTarget.Texture, src, dst, System.Numerics.Vector2.Zero, 0f, Color.White);
    Raylib.EndShaderMode();
    Raylib.EndDrawing();
}

audio.Dispose();
TerminalUi.UnloadFont();
Raylib.UnloadShader(crtShader);
Raylib.UnloadRenderTexture(crtTarget);
Raylib.CloseWindow();
Environment.Exit(0);
