using UnityEngine;

/// Place a 2D trigger collider in areas where the "forward" direction for the
/// assist arrow is not the default +X. When the player enters, this zone
/// overrides the Story Mode arrow direction. When they leave (or enter another
/// zone), it reverts or hands off.
///
/// Set `direction` to Right / Left / Up / Down, or Custom for an arbitrary
/// Vector2. Uses a priority-based stack so overlapping zones still work: the
/// most recently entered zone wins.
[RequireComponent(typeof(Collider2D))]
public class HintDirectionZone : MonoBehaviour
{
    public enum Dir { Right, Left, Up, Down, UpRight, UpLeft, DownRight, DownLeft, Custom }

    public Dir direction = Dir.Right;
    public Vector2 customDirection = Vector2.right;

    void Reset()
    {
        // Make sure the collider is set to trigger by default when dropped in the scene
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        StoryModeHintDirection.Push(this, Resolve());
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        StoryModeHintDirection.Pop(this);
    }

    Vector2 Resolve()
    {
        switch (direction)
        {
            case Dir.Right:     return Vector2.right;
            case Dir.Left:      return Vector2.left;
            case Dir.Up:        return Vector2.up;
            case Dir.Down:      return Vector2.down;
            case Dir.UpRight:   return new Vector2( 1f,  1f).normalized;
            case Dir.UpLeft:    return new Vector2(-1f,  1f).normalized;
            case Dir.DownRight: return new Vector2( 1f, -1f).normalized;
            case Dir.DownLeft:  return new Vector2(-1f, -1f).normalized;
            case Dir.Custom:    return customDirection.sqrMagnitude > 0.001f ? customDirection.normalized : Vector2.right;
        }
        return Vector2.right;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        Vector3 center = transform.position;
        Vector3 dir3 = (Vector3)Resolve() * 1.5f;
        Gizmos.DrawLine(center, center + dir3);
        Gizmos.DrawWireSphere(center + dir3, 0.15f);
    }
}
