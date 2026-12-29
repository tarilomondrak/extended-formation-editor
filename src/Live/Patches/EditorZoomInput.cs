using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace ExtendedFormationEditor.Live.Patches;

/// <summary>Keep numpad minus available to Noesis without also zooming the camera.</summary>
[HarmonyPatch]
internal static class EditorZoomInput
{
    internal static FormationEditor Editor { private get; set; }
    internal static bool KeypadMinusMatched { get; private set; }

    // CameraBase polls keypad minus directly, bypassing InputHandler. Replace just that
    // read, not the whole method: zoom damping, Alt+wheel and FOV reset must still run.
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(CameraBase), "handleFOVZoomOverride")]
    private static IEnumerable<CodeInstruction> FilterKeypadMinus(
        IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo getKey = AccessTools.Method(typeof(Input), nameof(Input.GetKey),
            new[] { typeof(KeyCode) });
        MethodInfo readZoomKey = AccessTools.Method(typeof(EditorZoomInput), nameof(ReadZoomKey));
        KeypadMinusMatched = false;
        bool keypadMinus = false;
        foreach (CodeInstruction instruction in instructions)
        {
            if (keypadMinus && instruction.Calls(getKey))
            {
                instruction.operand = readZoomKey;
                KeypadMinusMatched = true;
            }

            keypadMinus = instruction.LoadsConstant((int)KeyCode.KeypadMinus);
            yield return instruction;
        }
    }

    private static bool ReadZoomKey(KeyCode key)
    {
        return Input.GetKey(key) && Editor?.IsEditingText != true;
    }
}
