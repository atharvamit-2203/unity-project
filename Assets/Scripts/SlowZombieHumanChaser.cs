using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class SlowZombieHumanChaser : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Motion")]
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] private float rotationSpeed = 7f;
    [SerializeField] private float stopDistance = 0.6f;
    [SerializeField] private bool keepOwnYLevel = true;

    [Header("Out Condition")]
    [SerializeField] private float catchDistance = 0.8f;
    [SerializeField] private float reloadDelay = 0.6f;
    [SerializeField] private string caughtSceneName = "FOREST";

    private static bool gameOverTriggered;
    private bool localTriggered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetStaticState()
    {
        gameOverTriggered = false;
    }

    private void Start()
    {
        ResolveTarget();
    }

    private void Update()
    {
        if (gameOverTriggered)
        {
            return;
        }

        ResolveTarget();
        if (target == null)
        {
            return;
        }

        MoveTowardsTarget();
        if (IsWithinCatchDistance(target.position))
        {
            TriggerPlayerOut();
        }
    }

    private bool IsWithinCatchDistance(Vector3 targetPosition)
    {
        Vector3 delta = targetPosition - transform.position;
        delta.y = 0f;
        return delta.sqrMagnitude <= catchDistance * catchDistance;
    }

    private void ResolveTarget()
    {
        if (target != null)
        {
            return;
        }

        if (Camera.main != null)
        {
            target = Camera.main.transform;
        }
    }

    private void MoveTowardsTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        if (keepOwnYLevel)
        {
            toTarget.y = 0f;
        }

        if (toTarget.sqrMagnitude <= stopDistance * stopDistance)
        {
            return;
        }

        Vector3 direction = toTarget.normalized;
        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);
        }

        transform.position += direction * moveSpeed * Time.deltaTime;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (IsPlayerCollider(collision.collider))
        {
            TriggerPlayerOut();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayerCollider(other))
        {
            TriggerPlayerOut();
        }
    }

    private bool IsPlayerCollider(Collider other)
    {
        if (other == null)
        {
            return false;
        }

        if (other.GetComponent<MainCameraVRJoystickMover>() != null)
        {
            return true;
        }

        if (other.GetComponentInParent<MainCameraVRJoystickMover>() != null)
        {
            return true;
        }

        if (other.CompareTag("Player") || other.CompareTag("MainCamera"))
        {
            return true;
        }

        if (Camera.main == null)
        {
            return false;
        }

        Transform cam = Camera.main.transform;
        return other.transform == cam || other.transform.IsChildOf(cam) || cam.IsChildOf(other.transform);
    }

    private void TriggerPlayerOut()
    {
        if (gameOverTriggered || localTriggered)
        {
            return;
        }

        gameOverTriggered = true;
        localTriggered = true;
        StartCoroutine(ReloadSceneAfterDelay());
    }

    private IEnumerator ReloadSceneAfterDelay()
    {
        yield return new WaitForSeconds(reloadDelay);
        SafeSceneLoader.Load(caughtSceneName);
    }
}