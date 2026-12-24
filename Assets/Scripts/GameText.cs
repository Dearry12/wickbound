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
    Rest, Ignite, StrikeNearEmber, StrikeCinder, FlashDash, FlashDashHow, LightTheLamps, TutorialHints,

    Weapons, Taper, TwinSparks, LongMatch, WaxLadle, TraitTaper, TraitTwinSparks, TraitLongMatch, TraitWaxLadle,
    StoryTwinSparks, StoryLongMatch, StoryWaxLadle,

    // Suara menara
    StoryMove, StoryJump, StoryDash, StoryStrike, StoryEmber, StoryRest, StoryKnot, StoryEmberThrow, StoryUpStrike,
    StoryCinder, StoryPlunge, StoryHeavy, StoryFlashDash, StoryWildfire, StoryLightsOut,

    // Ukiran dan akhir cerita
    Carving1, Carving2, Carving3, Carving4, Ending,

    // Pass the Flame
    PassTheFlame, PassTheFlameHow, PerfectPass, PerfectPassHow,

    // Melt, Wickline, dan Fuse Ride
    Melt, MeltHow, StoryMelt, Wickline, WicklineHow, StoryWickline, FuseRide, FuseRideHow, StoryFuseRide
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
        { TextId.StrikeNearEmber, "DASH, THEN STRIKE NEAR THE EMBER" },
        { TextId.StrikeCinder, "STRIKE THE CINDER" },
        { TextId.FlashDash, "FLASH DASH" },
        { TextId.FlashDashHow, "DASH JUST BEFORE THE BLOW" },
        { TextId.LightTheLamps, "LIGHT THE LAMPS" },
        { TextId.TutorialHints, "TUTORIAL HINTS" },

        { TextId.Weapons, "WEAPONS" },
        { TextId.Taper, "TAPER" },
        { TextId.TwinSparks, "TWIN SPARKS" },
        { TextId.LongMatch, "LONG MATCH" },
        { TextId.WaxLadle, "WAX LADLE" },
        { TextId.TraitTaper, "One steady flame. It does what you ask." },
        { TextId.TraitTwinSparks, "Very fast. A Dash leaves two small embers." },
        { TextId.TraitLongMatch, "Long and narrow. Its Burst runs straight ahead." },
        { TextId.TraitWaxLadle, "Slow and wide. Its wax pulls embers to enemies." },
        { TextId.StoryTwinSparks, "Two small flames, for two small hands." },
        { TextId.StoryLongMatch, "Made to burn once. It waited for you." },
        { TextId.StoryWaxLadle, "It poured the molds that hang below." },

        { TextId.StoryMove, "A drop of wax refuses to stay down." },
        { TextId.StoryJump, "The way out is up." },
        { TextId.StoryDash, "Leave a little of yourself behind." },
        { TextId.StoryStrike, "They were people once. Now they hunger for light." },
        { TextId.StoryEmber, "What you left behind still burns." },
        { TextId.StoryRest, "Even a flame must rest." },
        { TextId.StoryKnot, "Soot remembers. Make it forget." },
        { TextId.StoryEmberThrow, "Some lights must be sent ahead." },
        { TextId.StoryUpStrike, "They do not hate you. They only want the flame." },
        { TextId.StoryCinder, "Give the ash back." },
        { TextId.StoryPlunge, "Fall like wax. Rise like flame." },
        { TextId.StoryHeavy, "Some shells open only to patience." },
        { TextId.StoryFlashDash, "Between the blow and the dark, a spark." },
        { TextId.StoryWildfire, "All of it. At once." },
        { TextId.StoryLightsOut, "He put out every light but one." },

        { TextId.Carving1, "Those who climb carry the light." },
        { TextId.Carving2, "Those who climb need nothing for the way back." },
        { TextId.Carving3, "The wax is melted down again.\nNothing is wasted." },
        { TextId.Carving4, "I won't." },
        { TextId.Ending, "THE WICKWELL BURNS AGAIN" },

        { TextId.PassTheFlame, "PASS THE FLAME" },
        { TextId.PassTheFlameHow, "Swap weapons. The old one keeps burning." },
        { TextId.PerfectPass, "PERFECT PASS" },
        { TextId.PerfectPassHow, "Swap right as your strike lands." },

        { TextId.Melt, "MELT" },
        { TextId.MeltHow, "Slide under low gaps." },
        { TextId.StoryMelt, "Wax finds a way through." },
        { TextId.Wickline, "WICKLINE" },
        { TextId.WicklineHow, "Swing from any flame." },
        { TextId.StoryWickline, "Hold on to any light you can find." },
        { TextId.FuseRide, "FUSE RIDE" },
        { TextId.FuseRideHow, "Dash into a fuse to ride it." },
        { TextId.StoryFuseRide, "Become only the flame." }
    };

    public static string Get(TextId id) => id == TextId.None ? "" : Texts[id];
}
