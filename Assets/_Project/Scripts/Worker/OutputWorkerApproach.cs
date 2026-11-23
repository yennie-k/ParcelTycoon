using UnityEngine;

// OUTPUT-only access point. Does not control collision or navigate around other obstacles.
public sealed class OutputWorkerApproach : MonoBehaviour
{
    [SerializeField] private Transform outputPoint;
    [SerializeField] private Collider platform;
    [SerializeField] private Collider[] surfaces;
    [SerializeField] private float clearance = 0.05f;
    [SerializeField] private float maximumBoxGap = 0.6f;
    private CapsuleCollider body;

    private void Awake() => body = GetComponent<CapsuleCollider>();

    public bool TryGetGoal(ParcelBox box, out Vector3 goal)
    {
        goal = transform.position;
        if (!isActiveAndEnabled || box == null || outputPoint == null || platform == null ||
            box.transform.parent != outputPoint) return false;
        float outerX = platform.bounds.max.x;
        foreach (var surface in surfaces)
            if (surface != null && surface.enabled) outerX = Mathf.Max(outerX, surface.bounds.max.x);
        float radius = body.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        goal = new Vector3(outerX + radius + clearance, transform.position.y,
            Mathf.Clamp(box.transform.position.z, platform.bounds.min.z + radius, platform.bounds.max.z - radius));
        return true;
    }

    public bool CanReachBox(ParcelBox box, Vector3 goal)
    {
        Physics.SyncTransforms();
        var pickup = box.GetComponent<Collider>();
        if (pickup == null || !pickup.enabled) return false;
        // Predict the same capsule translated to the approach point. A reindexed high
        // box must be retargeted rather than leaving the worker waiting below it.
        var offset = goal - transform.position;
        var point = pickup.ClosestPoint(body.bounds.center + offset);
        var actorPoint = body.ClosestPoint(point - offset) + offset;
        return Vector3.Distance(point, actorPoint) <= maximumBoxGap;
    }

    public bool CanPickUp(ParcelBox box, Vector3 goal) => Time.deltaTime > 0f &&
        (transform.position - goal).sqrMagnitude <= 0.0009f && CanReachBox(box, goal);
}
