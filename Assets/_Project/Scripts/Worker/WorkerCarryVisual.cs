using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(300)]
public sealed class WorkerCarryVisual : MonoBehaviour
{
    [SerializeField] private Transform leftPose;
    [SerializeField] private Transform rightPose;
    private const float TransitionSeconds = 0.2f;
    private InputWorkerAI input;
    private WorkerAI delivery;
    private float blend;

    private bool HasBox => (input != null && input.HasBox) || (delivery != null && delivery.HasBox);

    private void Awake()
    {
        input = GetComponentInParent<InputWorkerAI>();
        delivery = GetComponentInParent<WorkerAI>();
    }

    private void OnEnable()
    {
        blend = HasBox ? 1f : 0f;
        ApplyPose();
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        blend = Mathf.MoveTowards(blend, HasBox ? 1f : 0f, Time.deltaTime / TransitionSeconds);
        ApplyPose();
    }

    private void ApplyPose()
    {
        float amount = Mathf.SmoothStep(0f, 1f, blend);
        ApplyArm(leftPose, 0.06f, amount);
        ApplyArm(rightPose, -0.06f, amount);
    }

    private static void ApplyArm(Transform pose, float inward, float amount)
    {
        // The extra pivot is identity at rest, leaving the existing walk swing intact.
        Quaternion shoulder = pose.parent.localRotation;
        Quaternion support = Quaternion.Euler(-124f, 0f, 0f);
        pose.localRotation = Quaternion.Inverse(shoulder) * Quaternion.Slerp(shoulder, support, amount);
        Vector3 offset = new Vector3(inward, 0.045f, 0.025f) * amount;
        pose.localPosition = Quaternion.Inverse(shoulder) * offset;
    }

    private void OnDisable()
    {
        leftPose.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        rightPose.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
