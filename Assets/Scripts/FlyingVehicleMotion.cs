using UnityEngine;

[DisallowMultipleComponent]
public class FlyingVehicleMotion : MonoBehaviour
{
    [Header("Motion")]
    [SerializeField] private float moveSpeed = 1.6f;
    [SerializeField] private float turnSpeed = 2f;
    [SerializeField] private float steerAmount = 2f;

    [Header("Flying")]
    [SerializeField] private float flyHeight = 0.18f;
    [SerializeField] private float flyFrequency = 0.7f;
    [SerializeField] private float tiltAmount = 0.8f;
    [SerializeField] private float ySmoothTime = 0.2f;
    [SerializeField] private float rotationLerpSpeed = 5f;

    [Header("Scope")]
    [SerializeField] private bool moveOnlyForward = true;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private float offset;
    private float yVelocity;

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        offset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        float time = Time.time;
        float bob = Mathf.Sin(time * flyFrequency + offset);
        float spin = Mathf.Sin(time * turnSpeed + offset);

        Vector3 forward = moveOnlyForward ? startRotation * Vector3.forward : Vector3.forward;
        transform.position += forward * moveSpeed * Time.deltaTime;

        Vector3 pos = transform.position;
        float targetY = startPosition.y + bob * flyHeight;
        pos.y = Mathf.SmoothDamp(pos.y, targetY, ref yVelocity, ySmoothTime);
        transform.position = pos;

        Quaternion targetRotation = startRotation * Quaternion.Euler(
            bob * tiltAmount,
            spin * steerAmount,
            Mathf.Cos(time * flyFrequency + offset) * tiltAmount * 0.35f
        );
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationLerpSpeed * Time.deltaTime);
    }
}