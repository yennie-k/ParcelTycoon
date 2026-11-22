using UnityEngine;

// This yield is the sorting coroutine's clock as well as its visual progress.
// No duplicate box, extra coroutine, collider or independent completion timer.
internal sealed class ConveyorBoxMotion : CustomYieldInstruction
{
    private const float HalfTravel = 0.55f;
    private readonly Vector3 start;
    private readonly Vector3 end;
    private readonly float duration;
    private float elapsed;
    private int lastFrame;

    public ParcelBox Box { get; }

    public ConveyorBoxMotion(ParcelBox box, Transform point, float seconds)
    {
        Box = box;
        lastFrame = Time.frameCount;
        duration = Mathf.Max(0f, seconds); // Snapshot: upgrades affect the next box.
        Vector3 center = point != null ? point.position : box.transform.position;
        start = center + Vector3.left * HalfTravel;
        end = center + Vector3.right * HalfTravel;
        Box.transform.position = start;
    }

    public override bool keepWaiting
    {
        get
        {
            if (Box == null) return false;
            if (lastFrame == Time.frameCount) return elapsed < duration;
            lastFrame = Time.frameCount;
            // Inactive cargo is retained, never completed invisibly or discarded.
            if (!Box.gameObject.activeInHierarchy) return true;
            elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
            Box.transform.position = Vector3.Lerp(start, end,
                duration > 0f ? elapsed / duration : 1f);
            return elapsed < duration;
        }
    }
}
