using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Input;

namespace SampleKit;

/// <summary>
/// Reads the letters and the digits by their position on the keyboard, and names them as a US keyboard does.
/// MonoGame reads what a key types, which scatters WASD on an AZERTY keyboard.
/// </summary>
public static class KeyPositions
{
    // follows the numbers of SDL, where the letters come first, then 1 to 9 and 0
    private const int FirstLetter = 4;
    private const int FirstDigit = 30;
    private const int Zero = 39;

    private static readonly GetKeyboardState? s_getState;
    private static readonly GetKeyFromScancode? s_getKey;

    static KeyPositions()
    {
        // uses the library that MonoGame has loaded, under its name on each system
        var name = OperatingSystem.IsWindows() ? "SDL2.dll" : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
        if (NativeLibrary.TryLoad(name, typeof(KeyPositions).Assembly, null, out var library)
            && NativeLibrary.TryGetExport(library, "SDL_GetKeyboardState", out var getState)
            && NativeLibrary.TryGetExport(library, "SDL_GetKeyFromScancode", out var getKey))
        {
            s_getState = Marshal.GetDelegateForFunctionPointer<GetKeyboardState>(getState);
            s_getKey = Marshal.GetDelegateForFunctionPointer<GetKeyFromScancode>(getKey);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint GetKeyboardState(out int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetKeyFromScancode(int scancode);

    public static KeyboardState Read()
    {
        var keyboard = Keyboard.GetState();
        if (s_getState is null)
        {
            return keyboard;
        }

        var keys = s_getState(out var count);
        return Translate(keyboard, scancode => scancode < count && Marshal.ReadByte(keys, scancode) != 0);
    }

    /// <summary>
    /// Replaces the letters and the digits of a keyboard by the ones at the positions that are down.
    /// </summary>
    public static KeyboardState Translate(KeyboardState keyboard, Func<int, bool> isDown)
    {
        var others = keyboard.GetPressedKeys().Where(key => GetScancode(key) is null);
        var moved = Enumerable.Range((int)Keys.D0, 10).Concat(Enumerable.Range((int)Keys.A, 26))
            .Select(key => (Keys)key).Where(key => isDown(GetScancode(key)!.Value));
        return new KeyboardState([.. others, .. moved]);
    }

    /// <summary>
    /// Gets what is written on the keys at some positions, for example ZQSD for WASD on an AZERTY keyboard.
    /// </summary>
    public static string GetLabel(params ReadOnlySpan<Keys> keys)
    {
        var label = "";
        foreach (var key in keys)
        {
            var typed = s_getKey is not null && GetScancode(key) is { } scancode ? (char)s_getKey(scancode) : ' ';
            label += char.IsAsciiLetterOrDigit(typed) ? char.ToUpperInvariant(typed) : key.ToString()[^1];
        }

        return label;
    }

    private static int? GetScancode(Keys key)
    {
        return key switch
        {
            >= Keys.A and <= Keys.Z => FirstLetter + (key - Keys.A),
            Keys.D0 => Zero,
            > Keys.D0 and <= Keys.D9 => FirstDigit + (key - Keys.D1),
            _ => null
        };
    }
}
