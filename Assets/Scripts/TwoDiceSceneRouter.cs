using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

[DisallowMultipleComponent]
public class TwoDiceSceneRouter : MonoBehaviour
{
    [System.Serializable]
    public class Die
    {
        public Rigidbody rb;
        public Transform[] faceUpMarkers = new Transform[6];
    }

    [Header("Dice")]
    [SerializeField] private Die die;

    [Header("Roll Trigger")]
    [SerializeField] private KeyCode desktopRollKey = KeyCode.R;

    [Header("Roll Physics")]
    [SerializeField] private Vector3 forceMin = new Vector3(-2f, 5f, -2f);
    [SerializeField] private Vector3 forceMax = new Vector3(2f, 8f, 2f);
    [SerializeField] private Vector3 torqueMin = new Vector3(-10f, -10f, -10f);
    [SerializeField] private Vector3 torqueMax = new Vector3(10f, 10f, 10f);
    [SerializeField] private float offCenterPushMultiplier = 0.7f;
    [SerializeField] private float offCenterRadius = 0.25f;

    [Header("Die Rigidbody Tweaks")]
    [SerializeField] private bool enforceDynamicDieSettings = true;
    [SerializeField] private float dieAngularDrag = 0.05f;
    [SerializeField] private float dieMaxAngularVelocity = 50f;

    [Header("Settling")]
    [SerializeField] private float velocityThreshold = 0.08f;
    [SerializeField] private float settleTime = 1.0f;
    [SerializeField] private float loadDelay = 1.0f;

    [Header("Scene Routing")]
    [SerializeField] private string lowValueScene = "FOREST";
    [SerializeField] private string highValueScene = "Futurescene";
    [SerializeField] private int cutoffValue = 3;

    private bool isRolling;
    private InputDevice leftHand;
    private InputDevice rightHand;

    private void Update()
    {
        EnsureXRDevices();

        bool desktopRoll = Input.GetKeyDown(desktopRollKey);
        bool vrRoll = ReadVRRollButton();

        if (!isRolling && (desktopRoll || vrRoll))
        {
            StartCoroutine(RollAndRoute());
        }
    }

    private void EnsureXRDevices()
    {
        if (!leftHand.isValid)
        {
            leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        }

        if (!rightHand.isValid)
        {
            rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        }
    }

    private bool ReadVRRollButton()
    {
        bool leftPressed = leftHand.isValid &&
                           leftHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool leftValue) &&
                           leftValue;

        bool rightPressed = rightHand.isValid &&
                            rightHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool rightValue) &&
                            rightValue;

        return leftPressed || rightPressed;
    }

    private IEnumerator RollAndRoute()
    {
        isRolling = true;

        RollDie(die);

        yield return WaitUntilSettled();

        int value = ReadDieValue(die);
        string targetScene = value <= cutoffValue ? lowValueScene : highValueScene;
        Debug.Log("Dice result: " + value + ". Loading: " + targetScene);

        yield return new WaitForSeconds(loadDelay);
        SafeSceneLoader.Load(targetScene);
    }

    private void RollDie(Die die)
    {
        if (die == null || die.rb == null)
        {
            return;
        }

        if (enforceDynamicDieSettings)
        {
            die.rb.constraints = RigidbodyConstraints.None;
            die.rb.interpolation = RigidbodyInterpolation.Interpolate;
            die.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            die.rb.angularDamping = dieAngularDrag;
            die.rb.maxAngularVelocity = dieMaxAngularVelocity;
        }

        die.rb.linearVelocity = Vector3.zero;
        die.rb.angularVelocity = Vector3.zero;
        die.rb.WakeUp();

        Vector3 force = new Vector3(
            Random.Range(forceMin.x, forceMax.x),
            Random.Range(forceMin.y, forceMax.y),
            Random.Range(forceMin.z, forceMax.z)
        );

        Vector3 torque = new Vector3(
            Random.Range(torqueMin.x, torqueMax.x),
            Random.Range(torqueMin.y, torqueMax.y),
            Random.Range(torqueMin.z, torqueMax.z)
        );

        Vector3 offCenterPoint = die.rb.worldCenterOfMass + new Vector3(
            Random.Range(-offCenterRadius, offCenterRadius),
            Random.Range(0f, offCenterRadius),
            Random.Range(-offCenterRadius, offCenterRadius)
        );

        die.rb.AddForce(force, ForceMode.Impulse);
        die.rb.AddForceAtPosition(force * offCenterPushMultiplier, offCenterPoint, ForceMode.Impulse);
        die.rb.AddTorque(torque, ForceMode.Impulse);
    }

    private IEnumerator WaitUntilSettled()
    {
        float stableTimer = 0f;

        while (stableTimer < settleTime)
        {
            bool dieStill = IsStill(die != null ? die.rb : null);

            if (dieStill)
            {
                stableTimer += Time.deltaTime;
            }
            else
            {
                stableTimer = 0f;
            }

            yield return null;
        }
    }

    private bool IsStill(Rigidbody rb)
    {
        if (rb == null)
        {
            return true;
        }

        float thresholdSq = velocityThreshold * velocityThreshold;
        return rb.linearVelocity.sqrMagnitude < thresholdSq && rb.angularVelocity.sqrMagnitude < thresholdSq;
    }

    private int ReadDieValue(Die die)
    {
        if (die == null || die.faceUpMarkers == null || die.faceUpMarkers.Length < 6)
        {
            return 1;
        }

        int value = 1;
        float bestDot = float.NegativeInfinity;

        for (int i = 0; i < 6; i++)
        {
            Transform marker = die.faceUpMarkers[i];
            if (marker == null)
            {
                continue;
            }

            float dot = Vector3.Dot(marker.up, Vector3.up);
            if (dot > bestDot)
            {
                bestDot = dot;
                value = i + 1;
            }
        }

        return value;
    }
}