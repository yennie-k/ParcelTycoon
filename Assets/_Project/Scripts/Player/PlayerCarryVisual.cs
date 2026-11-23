using UnityEngine;

// Player-only pose layer below the shared walk shoulders. Never owns boxes or physics.
[DisallowMultipleComponent]
[DefaultExecutionOrder(300)]
public sealed class PlayerCarryVisual : MonoBehaviour
{
    [SerializeField] private Transform leftPose, rightPose;
    [SerializeField] private float forwardPitch = -155f;
    [SerializeField] private float transitionSeconds = 0.2f;
    [SerializeField] private float supportLift = 0.169f;
    [SerializeField] private float supportForward = 0.07f;
    private Vector3 leftPosition, rightPosition;
    private PlayerCarry carry;
    private Quaternion leftRest, rightRest;
    private float blend;

    private void Awake()
    {
        carry = GetComponentInParent<PlayerCarry>();
        leftPosition = leftPose.localPosition;
        rightPosition = rightPose.localPosition;
        leftRest = leftPose.localRotation;
        rightRest = rightPose.localRotation;
    }

    private void OnEnable()
    {
        blend = carry != null && carry.HasBox ? 1f : 0f;
        ApplyPose();
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        blend = Mathf.MoveTowards(blend, carry != null && carry.HasBox ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.01f, transitionSeconds));
        ApplyPose();
    }

    private void ApplyPose()
    {
        float t = Mathf.SmoothStep(0f, 1f, blend);
        leftPose.localPosition = leftPosition + new Vector3(0.12f, supportLift, supportForward) * t;
        rightPose.localPosition = rightPosition + new Vector3(-0.12f, supportLift, supportForward) * t;
        ApplyArm(leftPose, leftRest, t);
        ApplyArm(rightPose, rightRest, t);
    }

    private void ApplyArm(Transform pose, Quaternion rest, float t)
    {
        // Fade out only this player's walk shoulder swing; the shared worker gait is untouched.
        Quaternion cancelWalk = Quaternion.Slerp(Quaternion.identity,
            Quaternion.Inverse(pose.parent.localRotation), t);
        pose.localRotation = cancelWalk * rest *
            Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(forwardPitch, 0f, 0f), t);
    }

    private void OnDisable()
    {
        leftPose.localPosition = leftPosition;
        rightPose.localPosition = rightPosition;
        leftPose.localRotation = leftRest;
        rightPose.localRotation = rightRest;
    }
}
