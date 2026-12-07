using System.Collections.Generic;
using UnityEngine;

public class InputWorkerAI : MonoBehaviour
{
    private enum WorkerState
    {
        SearchingBox,
        MovingToBox,
        MovingToSorting
    }

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float pickupDistance = 1.2f;

    [Header("Carry Settings")]
    [SerializeField, Min(0.01f)] private float pickupInterval = 0.3f;
    [SerializeField, Range(1, 3)] private int maxCarryCount = 1;
    private const float CollectionDuration = 1.5f;
    private bool collecting;
    private float collectionDeadline;
    private float nextPickupAllowedTime;

    [Header("References")]
    [SerializeField] private Transform carryPoint;

    [SerializeField] private Transform sortingZoneTarget;

    [SerializeField] private Transform waitingPoint;

    [SerializeField] private SortingStation sortingStation;

    [SerializeField] private BoxCollider[] supplyPlatforms;
    private const float SupplyBoxHalfSize = 0.5f;
    private const float PickupFacingTolerance = 4f;
    private const float DepartureFacingTolerance = 45f;
    private readonly SupplyWorkerPath supplyPath = new SupplyWorkerPath();
    private readonly List<SupplyWorkerPath.Obstacle> travelAreas = new List<SupplyWorkerPath.Obstacle>(2);
    private readonly List<SupplyWorkerPath.Obstacle> pickupAreas = new List<SupplyWorkerPath.Obstacle>(2);
    private WorkerState currentState;

    private ParcelBox targetBox;
    [SerializeField] private List<ParcelBox> carriedBoxes = new List<ParcelBox>();

    public int CarryCount => carriedBoxes.Count;
    public int MaxCarryCount => Mathf.Clamp(maxCarryCount, 1, 3);
    public bool HasBox => CarryCount > 0;
    public bool IsFull => CarryCount >= MaxCarryCount;


    // Absolute capacity for a future shared upgrade; existing cargo is never discarded.
    public void SetMaxCarryCount(int capacity)
    {
        maxCarryCount = Mathf.Clamp(capacity, 1, 3);
    }

    public float MoveSpeed => moveSpeed;

    private bool speedBaselineCaptured;
    private float baseMoveSpeed;

    // Independent of Awake/OnEnable so inactive workers can be restored too.
    public void RestoreMoveSpeedBonus(float bonus)
    {
        if (!speedBaselineCaptured)
        {
            baseMoveSpeed = moveSpeed;
            speedBaselineCaptured = true;
        }
        moveSpeed = baseMoveSpeed + bonus;
    }

    public void IncreaseMoveSpeed(float amount)
    {
        moveSpeed += amount;

        Debug.Log(
            $"입고 직원 이동속도: {moveSpeed:F2}"
        );
    }

    private void OnEnable()
    {
        supplyPath.ClearRoute();
        RefreshCarriedBoxes();
        // Recover owned children if a runtime list was lost during a script reload.
        if (carryPoint != null)
            foreach (ParcelBox box in carryPoint.GetComponentsInChildren<ParcelBox>(true))
                if (box.IsCarriedBy(carryPoint) && !carriedBoxes.Contains(box)) carriedBoxes.Add(box);
        collecting = false;
        targetBox = null;
        currentState = HasBox ? WorkerState.MovingToSorting : WorkerState.SearchingBox;
        UpdateCarryPositions();
    }

    private void OnDisable()
    {
        // Resume delivery on enable instead of starting another collection window.
        collecting = false;
        targetBox = null;
    }

    private void RefreshCarriedBoxes()
    {
        if (carriedBoxes == null) carriedBoxes = new List<ParcelBox>();
        if (carriedBoxes.RemoveAll(box => box == null || !box.IsCarriedBy(carryPoint)) > 0)
            UpdateCarryPositions();
        if (!HasBox) collecting = false;
    }

    private void UpdateCarryPositions()
    {
        for (int i = 0; i < carriedBoxes.Count; i++)
            carriedBoxes[i].transform.localPosition = Vector3.up * (i * 1.05f);
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f || !HasActiveStation) return;
        RefreshSupplyClearance();
        RefreshCarriedBoxes();
        FinishCollectionIfNeeded();
        switch (currentState)
        {
            case WorkerState.SearchingBox:
                SearchForBox();
                break;

            case WorkerState.MovingToBox:
                MoveToBox();
                break;

            case WorkerState.MovingToSorting:
                MoveToSortingZone();
                break;
        }
    }

    private bool HasActiveStation => sortingStation != null && sortingStation.gameObject.activeInHierarchy;

    private bool FinishCollectionIfNeeded()
    {
        if (HasBox && (CarryCount >= MaxCarryCount ||
            (collecting && Time.time >= collectionDeadline)))
        {
            collecting = false;
            targetBox = null;
            currentState = WorkerState.MovingToSorting;
            return true;
        }
        return false;
    }

    private void SearchForBox()
    {
        ParcelBox[] boxes =
            FindObjectsByType<ParcelBox>(
                FindObjectsSortMode.None
            );

        ParcelBox nearestBox = null;
        float nearestDistance = Mathf.Infinity;
        float nearestBoxToPickup = Mathf.Infinity;

        foreach (ParcelBox box in boxes)
        {
            if (!box.IsAvailable)
            {
                continue;
            }

            // 미분류 상자만 찾는다.
            if (box.CurrentState !=
                ParcelBox.BoxState.Unsorted)
            {
                continue;
            }

            if (!TryGetPickupDestination(box, out Vector3 destination, out _)) continue;
            float distance = HorizontalDistance(transform.position, destination);
            float boxToPickup = HorizontalDistance(box.transform.position, destination);
            if (distance < nearestDistance || (distance == nearestDistance && boxToPickup < nearestBoxToPickup))
            {
                nearestDistance = distance;
                nearestBoxToPickup = boxToPickup;
                nearestBox = box;
            }
        }

        if (nearestBox == null)
        {
            return;
        }

        targetBox = nearestBox;

        currentState =
            WorkerState.MovingToBox;
    }

    private void MoveToBox()
    {
        if (FinishCollectionIfNeeded()) return;
        if (targetBox == null ||
            !targetBox.IsAvailable ||
            targetBox.CurrentState !=
            ParcelBox.BoxState.Unsorted)
        {
            targetBox = null;

            currentState =
                WorkerState.SearchingBox;

            return;
        }

        if (!TryGetPickupDestination(targetBox, out Vector3 destination, out bool supplyPickup))
        {
            targetBox = null;
            currentState = WorkerState.SearchingBox;
            return;
        }

        if (supplyPickup && HorizontalDistance(transform.position, destination) <= SupplyWorkerPath.Margin * 0.5f &&
            CanStandForPickup(transform.position))
        {
            // Stop first, then align with the target stack before reparenting the parcel.
            Vector3 facing = targetBox.transform.position - transform.position;
            facing.y = 0f;
            FaceDirection(facing);
            if (Vector3.Angle(transform.forward, facing) <= PickupFacingTolerance) PickUpBox();
            return;
        }

        if (!MoveTowards(destination))
        {
            targetBox = null;
            currentState = WorkerState.SearchingBox;
            return;
        }
        if (!supplyPickup && HorizontalDistance(transform.position, destination) <= pickupDistance)
            PickUpBox();
    }

    private bool TryGetPickupDestination(ParcelBox box, out Vector3 destination, out bool supplyPickup)
    {
        destination = box.transform.position;
        supplyPickup = false;
        Transform parent = box.transform.parent;
        if (supplyPlatforms != null && parent != null && parent.TryGetComponent(out BoxSpawner spawner))
        {
            Vector3 spawn = spawner.transform.position;
            foreach (BoxCollider platform in supplyPlatforms)
            {
                if (!TryGetDeckBounds(platform, out Bounds deck)) continue;
                spawn.y = 0f;
                if (!deck.Contains(spawn)) continue;
                supplyPickup = true;
                return TryGetSupplyDock(GetSupplyClearance(deck, true).Bounds, out destination);
            }
        }
        return supplyPath.CanStandAt(destination);
    }

    private void RefreshSupplyClearance()
    {
        travelAreas.Clear();
        pickupAreas.Clear();
        if (supplyPlatforms != null)
        {
            foreach (BoxCollider platform in supplyPlatforms)
            {
                if (!TryGetDeckBounds(platform, out Bounds deck)) continue;
                SupplyWorkerPath.Obstacle carryingArea = GetSupplyClearance(deck, true);
                pickupAreas.Add(carryingArea);
                travelAreas.Add(HasBox ? carryingArea : GetSupplyClearance(deck, false));
            }
        }
        supplyPath.SetAreas(travelAreas);
    }

    private static bool TryGetDeckBounds(BoxCollider platform, out Bounds deck)
    {
        deck = default;
        if (platform == null || !platform.enabled || !platform.gameObject.activeInHierarchy) return false;

        // Read the current transform, including moves before the next physics sync.
        Transform deckTransform = platform.transform;
        Vector3 half = platform.size * 0.5f;
        Vector3 x = deckTransform.TransformVector(half.x, 0f, 0f);
        Vector3 y = deckTransform.TransformVector(0f, half.y, 0f);
        Vector3 z = deckTransform.TransformVector(0f, 0f, half.z);
        Vector3 extent = new Vector3(
            Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), 0.5f,
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        Vector3 center = deckTransform.TransformPoint(platform.center);
        center.y = 0f;
        deck = new Bounds(center, extent * 2f);
        return true;
    }

    private SupplyWorkerPath.Obstacle GetSupplyClearance(Bounds deck, bool carrying)
    {
        float radius = TryGetComponent(out CapsuleCollider body) ? body.radius : 0f;
        float bodyRadius = radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        float x = deck.extents.x + bodyRadius;
        float z = deck.extents.z + bodyRadius;
        float diagonal = deck.extents.x + deck.extents.z + bodyRadius * SupplyWorkerPath.DiagonalScale;
        if (carrying)
        {
            // The turning parcel sweeps a circle. Reserve that sweep around the stack without
            // extending it into the empty diagonal corners of a square.
            Vector3 offset = carryPoint != null ? carryPoint.localPosition : Vector3.zero;
            float cargoRadius = new Vector2(
                Mathf.Abs(offset.x) + SupplyBoxHalfSize,
                Mathf.Abs(offset.z) + SupplyBoxHalfSize).magnitude;
            float stackClearance = SupplyBoxHalfSize + cargoRadius;
            x = Mathf.Max(x, stackClearance);
            z = Mathf.Max(z, stackClearance);
            diagonal = Mathf.Max(diagonal, SupplyBoxHalfSize * 2f + cargoRadius * SupplyWorkerPath.DiagonalScale);
        }
        return new SupplyWorkerPath.Obstacle(new Bounds(deck.center, new Vector3(2f * x, 1f, 2f * z)), diagonal);
    }

    private bool CanStandForPickup(Vector3 position)
    {
        foreach (SupplyWorkerPath.Obstacle area in pickupAreas)
            if (area.Contains(position)) return false;
        return true;
    }

    private bool TryGetSupplyDock(Bounds clearance, out Vector3 point)
    {
        const float margin = SupplyWorkerPath.Margin;
        Vector3 center = clearance.center;
        point = new Vector3(center.x, 0f, clearance.min.z - margin);
        if (CanStandForPickup(point)) return true;

        // Use an exposed side if the front becomes obstructed by a neighboring deck.
        point = new Vector3(clearance.max.x + margin, 0f, center.z);
        if (CanStandForPickup(point)) return true;
        point = new Vector3(clearance.min.x - margin, 0f, center.z);
        if (CanStandForPickup(point)) return true;
        point = new Vector3(center.x, 0f, clearance.max.z + margin);
        return CanStandForPickup(point);
    }

    private void OnDrawGizmosSelected()
    {
        RefreshSupplyClearance();
        Gizmos.color = Color.cyan;
        foreach (SupplyWorkerPath.Obstacle area in pickupAreas)
            if (TryGetSupplyDock(area.Bounds, out Vector3 point)) Gizmos.DrawWireSphere(point, 0.22f);
    }

    private void PickUpBox()
    {
        if (FinishCollectionIfNeeded()) return;
        if (targetBox == null || !targetBox.IsAvailable ||
            targetBox.CurrentState != ParcelBox.BoxState.Unsorted)
        {
            targetBox = null;
            currentState = WorkerState.SearchingBox;
            return;
        }
        // Capacity may have changed while walking to this box.
        if (CarryCount >= MaxCarryCount)
        {
            targetBox = null;
            currentState = HasBox ? WorkerState.MovingToSorting : WorkerState.SearchingBox;
            return;
        }
        // Gate only acquisition; movement and collection exit checks still run during cooldown.
        float now = Time.time;
        if (HasBox && now < nextPickupAllowedTime) return;
        if (!targetBox.TryPickUp(carryPoint, Vector3.up * (CarryCount * 1.05f)))
        {
            targetBox = null;
            currentState = WorkerState.SearchingBox;
            return;
        }
        nextPickupAllowedTime = now + Mathf.Max(0.01f, pickupInterval);
        bool firstBox = !HasBox;
        carriedBoxes.Add(targetBox);
        UpdateCarryPositions();
        targetBox = null;
        if (firstBox)
        {
            collecting = true;
            collectionDeadline = now + CollectionDuration;
        }
        currentState = WorkerState.SearchingBox;
        FinishCollectionIfNeeded();
    }

    private void MoveToSortingZone()
    {
        if (!HasBox)
        {
            currentState =
                WorkerState.SearchingBox;

            return;
        }

        if (sortingZoneTarget == null ||
            sortingStation == null)
        {
            return;
        }

        // 분류대에 공간이 없다면
        // 중앙까지 가지 않고 대기 위치로 이동
        bool canDeliver = sortingStation.CanAcceptInput;
        Transform destination = canDeliver ? sortingZoneTarget : waitingPoint;
        if (destination == null || MoveTowards(destination.position)) return;

        // A relocated deck can cover the usual target. Keep delivery inside the existing
        // trigger if an exposed part remains. A fully blocked handoff retains its cargo.
        if (canDeliver && sortingZoneTarget.TryGetComponent(out BoxCollider trigger) && trigger.isTrigger &&
            TryGetDeckBounds(trigger, out Bounds triggerArea) &&
            supplyPath.TryGetClearPoint(destination.position, out Vector3 access, triggerArea))
        {
            MoveTowards(access);
            return;
        }
        Vector3 wait = waitingPoint != null ? waitingPoint.position : destination.position;
        if (!MoveTowards(wait) && supplyPath.TryGetClearPoint(wait, out Vector3 outside)) MoveTowards(outside);

        // 실제 상자 전달은
        // SortingZone Trigger가 담당한다.
    }

    // Commit removal only after the station accepted and reparented the box.
    public bool TryTransferCarriedBox(SortingStation station)
    {
        RefreshCarriedBoxes();
        if (Time.timeScale <= 0f || !isActiveAndEnabled || !HasActiveStation ||
            currentState != WorkerState.MovingToSorting || station != sortingStation || !HasBox) return false;
        ParcelBox box = carriedBoxes[carriedBoxes.Count - 1];
        if (!station.TryAddInputBox(box)) return false;
        // Guard the station's early-return placement path if its input reference is missing.
        if (box.IsCarriedBy(carryPoint)) return false;
        carriedBoxes.Remove(box);
        UpdateCarryPositions();
        currentState = HasBox ? WorkerState.MovingToSorting : WorkerState.SearchingBox;
        return true;
    }

    private bool MoveTowards(
        Vector3 targetPosition)
    {
        if (!supplyPath.TryGetWaypoint(transform.position, targetPosition, out Vector3 waypoint)) return false;
        Vector3 flatTarget =
            new Vector3(
                waypoint.x,
                transform.position.y,
                waypoint.z
            );

        Vector3 direction = flatTarget - transform.position;
        FaceDirection(direction);
        if (currentState == WorkerState.MovingToSorting && travelAreas.Count > 0 &&
            Vector3.Angle(transform.forward, direction) > DepartureFacingTolerance) return true;

        transform.position =
            Vector3.MoveTowards(
                transform.position,
                flatTarget,
                moveSpeed *
                Time.deltaTime
            );
        return true;
    }

    private void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(
                    direction.normalized,
                    Vector3.up
                );

            transform.rotation =
                Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed *
                    Time.deltaTime
                );
        }
    }

    private float HorizontalDistance(
        Vector3 a,
        Vector3 b)
    {
        Vector2 pointA =
            new Vector2(a.x, a.z);

        Vector2 pointB =
            new Vector2(b.x, b.z);

        return Vector2.Distance(
            pointA,
            pointB
        );
    }
}
