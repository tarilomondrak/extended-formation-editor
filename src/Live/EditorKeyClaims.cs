using System;
using System.Collections.Generic;
using SeaPower;
using UnityEngine;

namespace ExtendedFormationEditor.Live;

/// <summary>Keep shortcuts consumed before focus loss out of Sea Power's key bindings.</summary>
internal sealed class EditorKeyClaims
{
    private readonly Dictionary<KeyCode, int> pressFrames = new();
    private Func<KeyCode, bool> previous;
    private Func<KeyCode, bool> installed;

    internal void ClaimEnter()
    {
        // Noesis reports both physical Enter keys as Return.
        ClaimIfPressed(KeyCode.Return);
        ClaimIfPressed(KeyCode.KeypadEnter);
    }

    private void ClaimIfPressed(KeyCode key)
    {
        if (Input.GetKeyDown(key))
        {
            Claim(key);
        }
    }

    internal void Claim(KeyCode key)
    {
        if (installed == null)
        {
            previous = InputHandler.ToolClaimsKey;
            // Capture the original delegate so a later wrapper can still forward to it.
            var prior = previous;
            installed = code => prior?.Invoke(code) == true || IsConsumedPress(code);
            InputHandler.ToolClaimsKey = installed;
        }

        pressFrames[key] = Time.frameCount;
    }

    private bool IsConsumedPress(KeyCode key)
    {
        // Game input can run before our Update on the next press.
        return pressFrames.TryGetValue(key, out int frame) &&
            (frame == Time.frameCount || (Input.GetKey(key) && !Input.GetKeyDown(key)));
    }

    internal void Update()
    {
        if (installed == null)
        {
            return;
        }

        foreach (KeyCode key in pressFrames.Keys)
        {
            if (IsConsumedPress(key))
            {
                return;
            }
        }

        Clear();
    }

    internal void Clear()
    {
        if (installed != null && InputHandler.ToolClaimsKey == installed)
        {
            InputHandler.ToolClaimsKey = previous;
        }

        pressFrames.Clear();
        installed = null;
        previous = null;
    }
}
