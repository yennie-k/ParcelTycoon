using UnityEngine;

// A perimeter pickup area for the supply stacks, separate from SortingZone handoff.
public sealed class InboundPickupZone : MonoBehaviour
{
    [SerializeField] private BoxSpawner[] sources;
    [SerializeField] private float maximumGap = 0.6f;

    private void OnTriggerStay(Collider other)
    {
        if (!other.TryGetComponent(out PlayerCarry player) || player.IsFull) return;
        ParcelBox nearest = null;
        float distance = maximumGap;
        foreach (var source in sources)
        {
            if (!source.isActiveAndEnabled) continue;
            foreach (Transform child in source.transform)
            {
                if (!child.TryGetComponent(out ParcelBox box) || !box.IsAvailable ||
                    box.CurrentState != ParcelBox.BoxState.Unsorted ||
                    !box.TryGetComponent(out Collider shape) || !shape.enabled) continue;
                Vector3 surface = shape.ClosestPoint(other.bounds.center);
                float gap = Vector3.Distance(surface, other.ClosestPoint(surface));
                if (gap > distance) continue;
                nearest = box;
                distance = gap;
            }
        }
        if (nearest != null) player.TryPickUpAvailableBox(nearest);
    }
}
