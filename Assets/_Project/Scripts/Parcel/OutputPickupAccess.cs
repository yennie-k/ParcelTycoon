using UnityEngine;

// Only on the OUTPUT platform solid; delegates pickup rules to the existing player handler.
public sealed class OutputPickupAccess : MonoBehaviour
{
    [SerializeField] private Transform outputPoint;
    [SerializeField] private float maximumGap = 0.6f;

    [SerializeField] private Collider[] surfaces;
    [SerializeField] private Collider frontSign;
    [SerializeField] private float frontStandOff = 0.35f;
    [SerializeField] private float frontBoxGap = 1.25f;
    private PlayerCarry player;
    private void Awake() => player = FindFirstObjectByType<PlayerCarry>();
    private void Update()
    {
        if (Time.timeScale <= 0f || player == null || player.IsFull) return;
        var body = player.GetComponent<Collider>();
        foreach (var surface in surfaces)
        {
            if (surface == null || !surface.enabled) continue;
            var point = surface.ClosestPoint(body.bounds.center);
            if (Vector3.Distance(point, body.ClosestPoint(point)) <= maximumGap)
            { TryPickup(player); return; }
        }
    }
    private void OnCollisionEnter(Collision collision) => TryPickup(collision);
    private void OnCollisionStay(Collision collision) => TryPickup(collision);

    private void TryPickup(Collision collision)
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f || outputPoint == null || collision.rigidbody == null) return;
        var carry = collision.rigidbody.GetComponent<PlayerCarry>();
        TryPickup(carry);
    }
    private void TryPickup(PlayerCarry carry)
    {
        if (carry == null || carry.IsFull || outputPoint == null || !isActiveAndEnabled || Time.timeScale <= 0f) return;
        var body = carry.GetComponent<Collider>();
        ParcelBox nearest = null;
        float gap = IsAtFrontSign(body) ? frontBoxGap : maximumGap;
        foreach (var box in outputPoint.GetComponentsInChildren<ParcelBox>())
        {
            if (box.transform.parent != outputPoint || !box.IsAvailable ||
                box.CurrentState != ParcelBox.BoxState.Sorted) continue;
            var pickup = box.GetComponent<Collider>();
            if (pickup == null || !pickup.enabled) continue;
            Vector3 boxSurface = pickup.ClosestPoint(body.bounds.center);
            float distance = Vector3.Distance(boxSurface, body.ClosestPoint(boxSurface));
            if (distance <= gap) { nearest = box; gap = distance; }
        }
        if (nearest != null) carry.TryPickUpAvailableBox(nearest);
    }

    private bool IsAtFrontSign(Collider body)
    {
        if (frontSign == null || !frontSign.enabled) return false;
        Bounds sign = frontSign.bounds;
        Vector3 playerCenter = body.bounds.center;
        // Extra reach only in the strip directly in front of the sign.
        if (playerCenter.z >= sign.min.z || playerCenter.x < sign.min.x || playerCenter.x > sign.max.x)
            return false;
        Vector3 signSurface = frontSign.ClosestPoint(playerCenter);
        return Vector3.Distance(signSurface, body.ClosestPoint(signSurface)) <= frontStandOff;
    }
}
