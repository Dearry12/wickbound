using System.Collections.Generic;

// Semua teks yang dilihat pemain ada di file ini, dalam bahasa Inggris.
// Nomornya tersimpan di scene, jadi teks baru ditambahkan di akhir enum, bukan di tengah.
public enum TextId
{
    None,

    // Menu
    Continue, NewGame, Settings, Quit, Paused, Resume, ReturnToTitle, Back,
    StartOverQuestion, StartOverWarning, StartOver, Cancel,
    Music, SoundEffects, Vibration, On, Off, Controls, ControllerLost,

    // Halaman Controls
    Action, Keyboard, Controller,
    Move, Jump, Dash, Strike, UpStrike, PlungeStrike, HeavyStrike, Interact, EmberThrow, Wildfire, Pause,

    // Petunjuk di dalam level
    Rest, Ignite, DashFromSoot, StrikeWhileEmberBurns,

    // Ukiran dan akhir cerita
    Carving1, Carving2, Carving3, Carving4, Ending
}

public static class GameText
{
    private static readonly Dictionary<TextId, string> Texts = new Dictionary<TextId, string>
    {
        { TextId.Continue, "CONTINUE" },
        { TextId.NewGame, "NEW GAME" },
        { TextId.Settings, "SETTINGS" },
        { TextId.Quit, "QUIT" },
        { TextId.Paused, "PAUSED" },
        { TextId.Resume, "RESUME" },
        { TextId.ReturnToTitle, "RETURN TO TITLE" },
        { TextId.Back, "BACK" },

        { TextId.StartOverQuestion, "Start over?" },
        { TextId.StartOverWarning, "Your current progress will be replaced." },
        { TextId.StartOver, "START OVER" },
        { TextId.Cancel, "CANCEL" },

        { TextId.Music, "MUSIC" },
        { TextId.SoundEffects, "SOUND EFFECTS" },
        { TextId.Vibration, "VIBRATION" },
        { TextId.On, "ON" },
        { TextId.Off, "OFF" },
        { TextId.Controls, "CONTROLS" },
        { TextId.ControllerLost, "CONTROLLER DISCONNECTED" },

        { TextId.Action, "ACTION" },
        { TextId.Keyboard, "KEYBOARD" },
        { TextId.Controller, "CONTROLLER" },
        { TextId.Move, "MOVE" },
        { TextId.Jump, "JUMP" },
        { TextId.Dash, "DASH" },
        { TextId.Strike, "STRIKE" },
        { TextId.UpStrike, "UP STRIKE" },
        { TextId.PlungeStrike, "PLUNGE STRIKE" },
        { TextId.HeavyStrike, "HEAVY STRIKE (HOLD)" },
        { TextId.Interact, "INTERACT" },
        { TextId.EmberThrow, "EMBER THROW" },
        { TextId.Wildfire, "WILDFIRE" },
        { TextId.Pause, "PAUSE" },

        { TextId.Rest, "REST" },
        { TextId.Ignite, "IGNITE" },
        { TextId.DashFromSoot, "DASH FROM THE SOOT" },
        { TextId.StrikeWhileEmberBurns, "STRIKE WHILE THE EMBER BURNS" },

        { TextId.Carving1, "Those who climb carry the light." },
        { TextId.Carving2, "Those who climb need nothing for the way back." },
        { TextId.Carving3, "The wax is melted down again.\nNothing is wasted." },
        { TextId.Carving4, "I won't." },
        { TextId.Ending, "THE WICKWELL BURNS AGAIN" }
    };

    public static string Get(TextId id) => id == TextId.None ? "" : Texts[id];
}
