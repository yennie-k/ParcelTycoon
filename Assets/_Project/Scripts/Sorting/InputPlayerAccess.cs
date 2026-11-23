using UnityEngine;

public sealed class InputPlayerAccess : MonoBehaviour
{
    [SerializeField] private SortingZone zone;
    [SerializeField] private Collider[] surfaces;
    [SerializeField] private float maximumGap = 0.6f;
    private PlayerCarry player;

    private void Awake() => player = FindFirstObjectByType<PlayerCarry>();

    private void Update()
    {
        if (Time.timeScale <= 0 || player == null || !player.HasBox) return;
        var body = player.GetComponent<Collider>();
        foreach (var surface in surfaces)
        {
            if (surface == null || !surface.enabled) continue;
            var point = surface.ClosestPoint(body.bounds.center);
            if (Vector3.Distance(point, body.ClosestPoint(point)) <= maximumGap)
            {
                zone.TryTransferPlayerBox(player);
                return;
            }
        }
    }
}
