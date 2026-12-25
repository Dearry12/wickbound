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
    Melt, MeltHow, StoryMelt, Wickline, WicklineHow, StoryWickline, FuseRide, FuseRideHow, StoryFuseRide,

    // Menu One Flame
    ReduceFlashes, Moves, Goal, Practice, StopPractice, Leave, KeepWalking, NotEnoughWick, LearnMore, DefeatLine,
    MoveHow, JumpHow, DashHow, StrikeHow, UpStrikeHow, HeavyStrikeName, HeavyStrikeHow, PlungeStrikeHow,
    Burst, BurstHow, FlashDashUse, EmberThrowHow, WildfireHow, All,

    // Sepuluh ruangan
    Snuffer, FirstTaper, LowFlame, SendLight, SendLightHow, StorySendLight, HoldDark, HoldDarkHow, StoryHoldDark, StoryPass,
    VoiceHigher, VoiceQuick, ComeHome, WarmUp,
    ScratchListen, ScratchBack, HouseMoss, HouseTallis, HouseWenn, HallNames, InteractRest, ReturnCinderHow, MoveTitle,

    // Pembuka
    Story, HoldToSkip, Intro1, Intro2, Intro3, Intro4, Intro5, GoalClimb, GoalRelight,

    // Cara melakukannya, untuk petunjuk yang dulu hanya punya nama
    KnotHow, LampsHow, HomeHow,

    // Menu bilah
    SoundOff, NoMovesYet, Credits, CreditsGame, CreditsMusic, CreditsSound, CreditsTools,

    // Latihan Burst
    PracticeDash, PracticeStrike, NoEmberNear, BurstDamage,

    // Controller
    ControllerName, ControllerNone, ControllerOn, ControllerOff,

    // Burst yang lebih jelas
    BurstShort, NeedsBurst, BossNeedsBurst, BossFinish,

    // Wickline
    LetGo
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
        { TextId.Carving4, "I will not." },
        { TextId.Ending, "THE WICKWELL BURNS AGAIN" },

        { TextId.PassTheFlame, "PASS THE FLAME" },
        { TextId.PassTheFlameHow, "Swap weapons. The old one keeps burning." },
        { TextId.PerfectPass, "PERFECT PASS" },
        { TextId.PerfectPassHow, "Swap right as your strike lands." },

        { TextId.Melt, "MELT" },
        { TextId.MeltHow, "Slide under low gaps." },
        { TextId.StoryMelt, "Wax finds a way through." },
        { TextId.Wickline, "WICKLINE" },
        { TextId.WicklineHow, "Tap to pull. Hold to swing." },
        { TextId.StoryWickline, "Hold on to any light you can find." },
        { TextId.FuseRide, "FUSE RIDE" },
        { TextId.FuseRideHow, "Dash into a fuse to ride it." },
        { TextId.StoryFuseRide, "Become only the flame." },

        { TextId.ReduceFlashes, "REDUCE FLASHES" },
        { TextId.Moves, "MOVES" },
        { TextId.Goal, "Climb the Wickwell. Relight the Spire." },
        { TextId.Practice, "PRACTICE" },
        { TextId.StopPractice, "END PRACTICE" },
        { TextId.Leave, "LEAVE" },
        { TextId.KeepWalking, "STAY A WHILE" },
        { TextId.NotEnoughWick, "Not enough Wick" },
        { TextId.LearnMore, "Learned moves are kept here." },
        { TextId.DefeatLine, "Wax remembers its shape." },

        { TextId.MoveHow, "Walk through the dark." },
        { TextId.JumpHow, "Hold longer to rise higher." },
        { TextId.DashHow, "Pass through blows. Leaves an ember behind." },
        { TextId.StrikeHow, "Three quick cuts. Each hit feeds your Wick." },
        { TextId.UpStrikeHow, "Cut what waits above you." },
        { TextId.HeavyStrikeName, "HEAVY STRIKE" },
        { TextId.HeavyStrikeHow, "Hold, then release. Breaks crusts." },
        { TextId.PlungeStrikeHow, "In the air. Fall blade first." },
        { TextId.Burst, "IGNITION BURST" },
        { TextId.BurstHow, "Strike beside an ember, or strike the ember itself." },
        { TextId.FlashDashUse, "Dash as a blow lands to slow time." },
        { TextId.EmberThrowHow, "Throw it, then strike it. It flies and bursts." },
        { TextId.WildfireHow, "Burn all your Wick at once." },
        { TextId.All, "ALL" },

        { TextId.Snuffer, "The Snuffer" },
        { TextId.FirstTaper, "The First Taper" },
        { TextId.LowFlame, "Low flame. Strike to feed it." },
        { TextId.SendLight, "SEND A LIGHT" },
        { TextId.SendLightHow, "Throw an ember at the cold lamp." },
        { TextId.StorySendLight, "The water keeps what it puts out." },
        { TextId.HoldDark, "HOLD THE DARK" },
        { TextId.HoldDarkHow, "Burst beside a lamp to stop it." },
        { TextId.StoryHoldDark, "It is only afraid of small lights." },
        { TextId.StoryPass, "One hand gives. The other takes." },
        { TextId.VoiceHigher, "Higher. You are almost warm." },
        { TextId.VoiceQuick, "Every one of you learned so quickly." },
        { TextId.ComeHome, "Come home." },
        { TextId.WarmUp, "WARM" },
        { TextId.ScratchListen, "Do not listen." },
        { TextId.ScratchBack, "I turned back. It went dark.\nI am sorry." },
        { TextId.HouseMoss, "HOUSE MOSS\nFive chairs. Four names." },
        { TextId.HouseTallis, "HOUSE TALLIS\nFour chairs. Three names." },
        { TextId.HouseWenn, "HOUSE WENN\nThree chairs. Two names." },
        { TextId.HallNames, "Moss. Tallis. Wenn.\nAll crossed out." },
        { TextId.InteractRest, "Rest here. Swap weapons. Practice." },
        { TextId.ReturnCinderHow, "Knock it back where it came from." },
        { TextId.MoveTitle, "MOVE" },

        { TextId.Story, "STORY" },
        { TextId.HoldToSkip, "HOLD TO SKIP" },
        { TextId.Intro1, "When the sun went out, we built a tower around the last fire." },
        { TextId.Intro2, "Every age, one of us climbed to keep it burning." },
        { TextId.Intro3, "Then someone closed the furnace." },
        { TextId.Intro4, "The city froze, still looking up." },
        { TextId.Intro5, "One drop of wax did not." },
        { TextId.GoalClimb, "CLIMB THE WICKWELL" },
        { TextId.GoalRelight, "Relight the Spire." },

        { TextId.KnotHow, "Dash past it, then strike it." },
        { TextId.LampsHow, "Dash under a lamp, then strike up." },
        { TextId.HomeHow, "Dash into the furnace." },

        { TextId.SoundOff, "Sound effects are off" },
        { TextId.NoMovesYet, "No moves learned yet." },
        { TextId.Credits, "CREDITS" },
        { TextId.CreditsGame, "GAME\nWickbound, made in Unity 6." },
        { TextId.CreditsMusic, "MUSIC\nWritten for this game. Played with the FluidR3 GM\ninstruments by Frank Wen (MIT License)." },
        { TextId.CreditsSound, "SOUND EFFECTS  (CC0, from OpenGameArt)\nKenney, rubberduck, artisticdude, StarNinjas, BMacZero,\nPagDev, JaggedStone, AntumDeluge, dave.des, cyberdevil,\nqubodup, Independent.nu, vehicle, NenadSimic" },
        { TextId.CreditsTools, "Art, sound and code tools were written with AI assistance." },

        { TextId.PracticeDash, "DASH leaves an ember." },
        { TextId.PracticeStrike, "STRIKE an enemy next to an ember." },
        { TextId.NoEmberNear, "No ember nearby. Dash first." },
        { TextId.BurstDamage, "4x damage" },

        { TextId.ControllerName, "Controller: " },
        { TextId.ControllerNone, "Controller: not detected" },
        { TextId.ControllerOn, "Controller connected" },
        { TextId.ControllerOff, "Controller disconnected" },

        { TextId.BurstShort, "BURST" },
        { TextId.NeedsBurst, "NEEDS A BURST" },
        { TextId.BossNeedsBurst, "Only a Burst hurts him now. Every Burst counts, on him or on a lamp." },
        { TextId.BossFinish, "FINISH HIM: Burst, or hold Strike and release." },

        { TextId.LetGo, "LET GO" }
    };

    public static string Get(TextId id) => id == TextId.None ? "" : Texts[id];
}
