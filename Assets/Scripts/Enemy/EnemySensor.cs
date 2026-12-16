using UnityEngine;

public class EnemySensor : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 12f;

    public Transform Target => target;
    public void SetTarget(Transform newTarget) => target = newTarget;
    public float DetectionRange => detectionRange;
    public float DistanceToTarget =>
        target == null
            ? Mathf.Infinity
            : Vector2.Distance(transform.position, target.position);

    public float HorizontalDistance =>
        target == null
            ? Mathf.Infinity
            : Mathf.Abs(transform.position.x - target.position.x);

    public bool IsTargetInRange =>
        target != null && DistanceToTarget <= detectionRange;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );
    }
}
