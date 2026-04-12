using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class CoinEscapeTrigger : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string coinGrabSceneName = "SampleScene";
    [SerializeField] private float loadDelay = 0.2f;

    [Header("Coin")]
    [SerializeField] private bool hideCoinOnGrab = true;

    private bool isCollected;

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected || !IsPlayerCollider(other))
        {
            return;
        }

        isCollected = true;
        if (hideCoinOnGrab)
        {
            gameObject.SetActive(false);
        }

        Invoke(nameof(LoadEscapeScene), loadDelay);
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

    private void LoadEscapeScene()
    {
        SafeSceneLoader.Load(coinGrabSceneName);
    }
}