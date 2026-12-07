using System.Collections.Generic;
using UnityEngine;

public class BoxSpawner : MonoBehaviour
{
    [Header("Box Settings")]
    [SerializeField] private GameObject boxPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private int maxBoxCount = 5;
    [SerializeField] private float spawnDelay = 2f;
    [SerializeField] private float stackSpacing = 1.05f;
    [SerializeField] private WorkerSpeedUpgradeZone workerSpeedUpgrade;
    [SerializeField] private BoxSpawner prioritySupply;

    private readonly List<ParcelBox> spawnedBoxes =
        new List<ParcelBox>();

    private float nextSpawnTime;
    private int totalSpawned;
    private BoxSpawner overflowSupply;

    private void OnEnable()
    {
        if (prioritySupply != null) prioritySupply.overflowSupply = this;
    }

    private void OnDisable()
    {
        if (prioritySupply != null && prioritySupply.overflowSupply == this)
            prioritySupply.overflowSupply = null;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || Time.deltaTime <= 0f) return;
        if (prioritySupply != null && prioritySupply.isActiveAndEnabled) return;

        if (overflowSupply != null && totalSpawned >= maxBoxCount &&
            overflowSupply.totalSpawned < overflowSupply.maxBoxCount)
        {
            // Finish the left deck's initial allocation before servicing right-side refills.
            // Allocation counts successful spawns, including boxes that were already collected.
            if (Time.time < nextSpawnTime) return;
            overflowSupply.TrySpawnDueBox();
            if (overflowSupply.totalSpawned >= overflowSupply.maxBoxCount)
                nextSpawnTime = Mathf.Max(nextSpawnTime, overflowSupply.nextSpawnTime);
            return;
        }

        TrySpawnDueBox();
        if (totalSpawned >= maxBoxCount && overflowSupply != null &&
            overflowSupply.totalSpawned >= overflowSupply.maxBoxCount)
            overflowSupply.TrySpawnDueBox();
    }

    private void TrySpawnDueBox()
    {
        if (Time.time < nextSpawnTime || spawnedBoxes.Count >= maxBoxCount || PlayerOccupiesSpawnSlot()) return;
        nextSpawnTime = Time.time + spawnDelay / SpawnRateMultiplier;
        SpawnBox();
    }

    private float SpawnRateMultiplier => workerSpeedUpgrade?.WorkerSpeedLevel switch
    {
        2 => 1.15f,
        3 => 1.30f,
        >= 4 => 1.50f,
        _ => 1f
    };

    private Vector3 NextSpawnPosition => GetStackPosition(spawnedBoxes.Count);

    private Vector3 GetStackPosition(int index) => transform.position + Vector3.up * (index * stackSpacing);

    private bool PlayerOccupiesSpawnSlot()
    {
        int playerLayer = LayerMask.NameToLayer("PlayerBody");
        if (playerLayer < 0 || boxPrefab == null || !boxPrefab.TryGetComponent(out BoxCollider shape)) return false;
        Vector3 size = Vector3.Scale(shape.size, boxPrefab.transform.localScale);
        Vector3 center = NextSpawnPosition + Vector3.Scale(shape.center, boxPrefab.transform.localScale);
        return Physics.CheckBox(center, size * 0.5f, Quaternion.identity, 1 << playerLayer, QueryTriggerInteraction.Ignore);
    }

    private void SpawnBox()
    {
        if (boxPrefab == null)
        {
            return;
        }

        Vector3 spawnPosition = NextSpawnPosition;

        GameObject boxObject =
            Instantiate(
                boxPrefab,
                spawnPosition,
                Quaternion.identity,
                transform
            );

        ParcelBox box =
            boxObject.GetComponent<ParcelBox>();

        if (box == null)
        {
            Destroy(boxObject);
            return;
        }

        box.Initialize(this);

        spawnedBoxes.Add(box);
        totalSpawned++;
    }

    public void RequestNewBox()
    {
        RefreshSpawnStack();
    }

    private void RefreshSpawnStack()
    {
        // 플레이어나 다른 시스템이 가져간 상자는
        // 더 이상 이 SpawnPoint의 자식이 아니므로 목록에서 제거
        spawnedBoxes.RemoveAll(
            box =>
                box == null ||
                box.transform.parent != transform
        );

        // 남아 있는 상자를 아래부터 다시 정렬
        for (int i = 0; i < spawnedBoxes.Count; i++)
            spawnedBoxes[i].transform.position = GetStackPosition(i);
    }
}
