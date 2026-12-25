#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XInput;

// Controller kabel bertipe Xbox 360 di macOS. Unity hanya mengenali "Controller" yang pembuatnya tertulis Microsoft,
// sedangkan macOS tidak menuliskan pembuat untuk tipe ini. Tanpa script ini controllernya hanya dianggap joystick.
public static class WiredXboxGamepad
{
    private const string LayoutName = "WickboundWiredXbox";
    private const int MicrosoftId = 0x045E;
    private const int Xbox360Id = 0x028E;

    // Susunan tombolnya sama dengan bawaan Unity. Hanya stiknya yang tidak dibalik: dorong ke atas bernilai positif.
    private const string Layout = @"{
        ""name"": """ + LayoutName + @""",
        ""extend"": """ + nameof(XboxGamepadMacOS) + @""",
        ""displayName"": ""Xbox Controller"",
        ""controls"": [
            { ""name"": ""leftStick/y"", ""parameters"": ""invert=false"" },
            { ""name"": ""leftStick/up"", ""parameters"": ""clamp=1,clampMin=0,clampMax=1,invert=false"" },
            { ""name"": ""leftStick/down"", ""parameters"": ""clamp=1,clampMin=-1,clampMax=0,invert=true"" },
            { ""name"": ""rightStick/y"", ""parameters"": ""invert=false"" },
            { ""name"": ""rightStick/up"", ""parameters"": ""clamp=1,clampMin=0,clampMax=1,invert=false"" },
            { ""name"": ""rightStick/down"", ""parameters"": ""clamp=1,clampMin=-1,clampMax=0,invert=true"" }
        ]
    }";

    // Controller yang sudah terpasang sebelum game dibuka ikut dikenali ulang.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        InputSystem.RegisterLayout(Layout, LayoutName, new InputDeviceMatcher()
            .WithInterface("HID")
            .WithCapability("vendorId", MicrosoftId)
            .WithCapability("productId", Xbox360Id));
    }
}
#endif
