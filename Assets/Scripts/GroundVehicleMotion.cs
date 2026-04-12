using UnityEngine;

[DisallowMultipleComponent]
public class GroundVehicleMotion : MonoBehaviour
{
    [Header("Motion")]
    [SerializeField] private float moveSpeed = 2.6f;
    [SerializeField] private bool lockYToStartHeight = true;

    private float startY;

    private void Awake()
    {
        startY = transform.position.y;
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * moveSpeed * Time.deltaTime, Space.Self);

        if (lockYToStartHeight)
        {
            Vector3 pos = transform.position;
            pos.y = startY;
            transform.position = pos;
        }
    }
}