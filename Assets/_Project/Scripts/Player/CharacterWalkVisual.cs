using UnityEngine;

// Visual-only locomotion layer. A future carry pose can own children below these pivots.
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public sealed class CharacterWalkVisual : MonoBehaviour
{
    [SerializeField] private Transform shoulderL, shoulderR, hipL, hipR;
    [SerializeField] private float legAngle = 22f;
    [SerializeField] private float armAngle = 12f;
    [SerializeField] private float strideDistance = 2.2f;
    [SerializeField] private float minimumSpeed = 0.08f;
    [SerializeField] private float poseBlendRate = 8f;
    [SerializeField, Range(0f, 1f)] private float carryingArmScale = 0.2f;

    private Transform motionRoot;
    private PlayerCarry player;
    private InputWorkerAI inputWorker;
    private WorkerAI deliveryWorker;
    private Vector3 previousPosition, hipLRest, hipRRest;
    private Quaternion shoulderLRest, shoulderRRest, hipLRotation, hipRRotation;
    private float phase, weight;

    private void Awake()
    {
        motionRoot = transform.parent != null ? transform.parent : transform;
        player = motionRoot.GetComponent<PlayerCarry>();
        inputWorker = motionRoot.GetComponent<InputWorkerAI>();
        deliveryWorker = motionRoot.GetComponent<WorkerAI>();
        shoulderLRest = shoulderL.localRotation;
        shoulderRRest = shoulderR.localRotation;
        hipLRotation = hipL.localRotation;
        hipRRotation = hipR.localRotation;
        hipLRest = hipL.localPosition;
        hipRRest = hipR.localPosition;
    }

    private void OnEnable()
    {
        previousPosition = motionRoot.position;
        phase = weight = 0f;
    }

    private void LateUpdate()
    {
        Vector3 delta = motionRoot.position - previousPosition;
        previousPosition = motionRoot.position;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        delta.y = 0f; // Gravity, turning in place and small vertical contacts are not steps.
        float distance = delta.magnitude;
        if (distance > Mathf.Max(1f, 12f * dt))
        {
            ResetPose(); // Placement / respawn is not a very fast stride.
            return;
        }
        float speed = distance / dt;
        bool moving = speed > minimumSpeed;
        weight = Mathf.MoveTowards(weight, moving ? Mathf.Clamp01(speed / 1.5f) : 0f,
            poseBlendRate * dt);
        if (moving) phase = Mathf.Repeat(phase + distance / strideDistance * Mathf.PI * 2f,
            Mathf.PI * 2f);
        float swing = Mathf.Sin(phase) * weight;
        bool carrying = (player != null && player.HasBox) ||
            (inputWorker != null && inputWorker.HasBox) ||
            (deliveryWorker != null && deliveryWorker.HasBox);
        float arms = swing * armAngle * (carrying ? carryingArmScale : 1f);
        shoulderL.localRotation = shoulderLRest * Quaternion.Euler(arms, 0, 0);
        shoulderR.localRotation = shoulderRRest * Quaternion.Euler(-arms, 0, 0);
        ApplyHip(hipL, hipLRest, hipLRotation, -swing * legAngle);
        ApplyHip(hipR, hipRRest, hipRRotation, swing * legAngle);
    }

    private static void ApplyHip(Transform hip, Vector3 rest, Quaternion rotation, float angle)
    {
        hip.localRotation = rotation * Quaternion.Euler(angle, 0, 0);
        // The rectangular boot toe would otherwise dip through the floor on a short swing.
        hip.localPosition = rest + Vector3.up * (0.26f * Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)));
    }

    private void ResetPose()
    {
        phase = weight = 0f;
        shoulderL.localRotation = shoulderLRest;
        shoulderR.localRotation = shoulderRRest;
        hipL.localRotation = hipLRotation;
        hipR.localRotation = hipRRotation;
        hipL.localPosition = hipLRest;
        hipR.localPosition = hipRRest;
    }

    private void OnDisable() { ResetPose(); }
}
