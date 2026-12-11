using System.Collections.Generic;
using UnityEngine;

/// Global "which way is forward" register used by StoryModeAssist.
/// HintDirectionZones push/pop themselves as the player enters/exits.
/// The most recently pushed zone wins, so overlapping zones still resolve.
public static class StoryModeHintDirection
{
    static readonly List<HintDirectionZone> stack = new List<HintDirectionZone>();
    static Vector2 topDirection = Vector2.right;

    public static Vector2 Current => topDirection;

    public static void Push(HintDirectionZone zone, Vector2 dir)
    {
        if (zone == null) return;
        stack.Remove(zone);
        stack.Add(zone);
        topDirection = dir;
    }

    public static void Pop(HintDirectionZone zone)
    {
        if (zone == null) return;
        stack.Remove(zone);

        // Fall back to whatever zone is still active, or default right.
        for (int i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i] == null) { stack.RemoveAt(i); continue; }
            topDirection = stack[i] != null ? ResolveDirection(stack[i]) : Vector2.right;
            return;
        }
        topDirection = Vector2.right;
    }

    static Vector2 ResolveDirection(HintDirectionZone zone)
    {
        // HintDirectionZone is a MonoBehaviour; we re-derive its direction here
        // without exposing a public method (keeps that component self-contained).
        switch (zone.direction)
        {
            case HintDirectionZone.Dir.Right:     return Vector2.right;
            case HintDirectionZone.Dir.Left:      return Vector2.left;
            case HintDirectionZone.Dir.Up:        return Vector2.up;
            case HintDirectionZone.Dir.Down:      return Vector2.down;
            case HintDirectionZone.Dir.UpRight:   return new Vector2( 1f,  1f).normalized;
            case HintDirectionZone.Dir.UpLeft:    return new Vector2(-1f,  1f).normalized;
            case HintDirectionZone.Dir.DownRight: return new Vector2( 1f, -1f).normalized;
            case HintDirectionZone.Dir.DownLeft:  return new Vector2(-1f, -1f).normalized;
            case HintDirectionZone.Dir.Custom:
                return zone.customDirection.sqrMagnitude > 0.001f ? zone.customDirection.normalized : Vector2.right;
        }
        return Vector2.right;
    }

    // Called on scene unload so we don't keep dangling refs
    public static void Clear()
    {
        stack.Clear();
        topDirection = Vector2.right;
    }
}
