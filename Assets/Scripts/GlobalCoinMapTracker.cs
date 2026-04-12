using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GlobalCoinMapTracker : MonoBehaviour
{
    [Header("Minimap")]
    [SerializeField] private bool showMinimap = true;
    [SerializeField] private float minimapHeight = 35f;
    [SerializeField] private float minimapSize = 180f;
    [SerializeField] private float minimapFollowSpeed = 10f;
    [SerializeField] private LayerMask minimapCullingMask = ~0;
    [SerializeField] private bool showOriginDestinationMarkers = true;
    [SerializeField] private float markerEdgePadding = 10f;

    [Header("Live Tracking")]
    [SerializeField] private bool showLiveTracker = true;
    [SerializeField] private float arrowEdgePadding = 40f;
    [SerializeField] private float trackerHeightOffset = 0.5f;

    private static GlobalCoinMapTracker instance;

    private Camera playerCamera;
    private Transform playerTransform;
    private CoinEscapeTrigger trackedCoin;

    private Canvas hudCanvas;
    private RectTransform trackerArrowRect;
    private Text trackerArrowText;
    private Text distanceText;
    private RawImage minimapImage;
    private RectTransform minimapRect;
    private RectTransform originMarkerRect;
    private RectTransform destinationMarkerRect;

    private Camera minimapCamera;
    private RenderTexture minimapTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            instance.HandleSceneChanged();
            return;
        }

        GameObject go = new GameObject("GlobalCoinMapTracker");
        instance = go.AddComponent<GlobalCoinMapTracker>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        BuildHudIfNeeded();
        BuildMinimapCameraIfNeeded();
        HandleSceneChanged();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (minimapTexture != null)
        {
            minimapTexture.Release();
            Destroy(minimapTexture);
            minimapTexture = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HandleSceneChanged();
    }

    private void HandleSceneChanged()
    {
        playerCamera = Camera.main;
        playerTransform = playerCamera != null ? playerCamera.transform : null;
        trackedCoin = FindObjectOfType<CoinEscapeTrigger>();

        BuildHudIfNeeded();
        BuildMinimapCameraIfNeeded();
        EnsureMinimapTexture();
        RefreshVisibility();
    }

    private void Update()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            playerTransform = playerCamera != null ? playerCamera.transform : null;
        }

        if (trackedCoin == null)
        {
            trackedCoin = FindObjectOfType<CoinEscapeTrigger>();
        }

        RefreshVisibility();
        UpdateMinimapCamera();
        UpdateLiveTracker();
        UpdateMapMarkers();
    }

    private void BuildHudIfNeeded()
    {
        if (hudCanvas != null)
        {
            return;
        }

        GameObject canvasGo = new GameObject("CoinTrackerCanvas");
        canvasGo.transform.SetParent(transform, false);

        hudCanvas = canvasGo.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        Font font = LoadBuiltInFont();

        GameObject arrowGo = new GameObject("TrackerArrow");
        arrowGo.transform.SetParent(canvasGo.transform, false);
        trackerArrowRect = arrowGo.AddComponent<RectTransform>();
        trackerArrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        trackerArrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        trackerArrowRect.sizeDelta = new Vector2(48f, 48f);

        trackerArrowText = arrowGo.AddComponent<Text>();
        trackerArrowText.font = font;
        trackerArrowText.fontSize = 40;
        trackerArrowText.alignment = TextAnchor.MiddleCenter;
        trackerArrowText.color = new Color(1f, 0.85f, 0.1f, 1f);
        trackerArrowText.text = "^";

        GameObject distanceGo = new GameObject("TrackerDistance");
        distanceGo.transform.SetParent(canvasGo.transform, false);
        RectTransform distanceRect = distanceGo.AddComponent<RectTransform>();
        distanceRect.anchorMin = new Vector2(1f, 1f);
        distanceRect.anchorMax = new Vector2(1f, 1f);
        distanceRect.pivot = new Vector2(1f, 1f);
        distanceRect.anchoredPosition = new Vector2(-18f, -18f);
        distanceRect.sizeDelta = new Vector2(320f, 40f);

        distanceText = distanceGo.AddComponent<Text>();
        distanceText.font = font;
        distanceText.fontSize = 24;
        distanceText.alignment = TextAnchor.UpperRight;
        distanceText.color = Color.white;
        distanceText.text = "";

        GameObject mapGo = new GameObject("MiniMap");
        mapGo.transform.SetParent(canvasGo.transform, false);
        minimapRect = mapGo.AddComponent<RectTransform>();
        minimapRect.anchorMin = new Vector2(1f, 0f);
        minimapRect.anchorMax = new Vector2(1f, 0f);
        minimapRect.pivot = new Vector2(1f, 0f);
        minimapRect.anchoredPosition = new Vector2(-18f, 18f);
        minimapRect.sizeDelta = new Vector2(minimapSize, minimapSize);

        minimapImage = mapGo.AddComponent<RawImage>();
        minimapImage.color = new Color(1f, 1f, 1f, 0.95f);

        originMarkerRect = CreateMapMarker(mapGo.transform, "OriginMarker", "O", new Color(0.12f, 0.53f, 0.95f, 0.95f));
        destinationMarkerRect = CreateMapMarker(mapGo.transform, "DestinationMarker", "D", new Color(0.95f, 0.17f, 0.2f, 0.95f));
    }

    private RectTransform CreateMapMarker(Transform parent, string markerName, string label, Color color)
    {
        Font font = LoadBuiltInFont();

        GameObject markerGo = new GameObject(markerName);
        markerGo.transform.SetParent(parent, false);

        RectTransform markerRect = markerGo.AddComponent<RectTransform>();
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = new Vector2(22f, 22f);

        Image markerBg = markerGo.AddComponent<Image>();
        markerBg.color = color;

        GameObject labelGo = new GameObject(markerName + "Label");
        labelGo.transform.SetParent(markerGo.transform, false);
        RectTransform labelRect = labelGo.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Text markerText = labelGo.AddComponent<Text>();
        markerText.font = font;
        markerText.fontSize = 14;
        markerText.alignment = TextAnchor.MiddleCenter;
        markerText.color = Color.white;
        markerText.text = label;

        return markerRect;
    }

    private void BuildMinimapCameraIfNeeded()
    {
        if (minimapCamera != null)
        {
            return;
        }

        GameObject mapCamGo = new GameObject("CoinTrackerMinimapCamera");
        mapCamGo.transform.SetParent(transform, false);
        minimapCamera = mapCamGo.AddComponent<Camera>();
        minimapCamera.orthographic = true;
        minimapCamera.orthographicSize = minimapHeight;
        minimapCamera.clearFlags = CameraClearFlags.SolidColor;
        minimapCamera.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
        minimapCamera.cullingMask = minimapCullingMask;
        minimapCamera.depth = -10f;
    }

    private static Font LoadBuiltInFont()
    {
        try
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }

    private void EnsureMinimapTexture()
    {
        if (minimapCamera == null || minimapImage == null)
        {
            return;
        }

        if (minimapTexture == null)
        {
            minimapTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            minimapTexture.Create();
            minimapCamera.targetTexture = minimapTexture;
            minimapImage.texture = minimapTexture;
        }
    }

    private void RefreshVisibility()
    {
        bool hasCoin = trackedCoin != null && trackedCoin.gameObject.activeInHierarchy;

        if (trackerArrowText != null)
        {
            trackerArrowText.enabled = showLiveTracker && hasCoin;
        }

        if (distanceText != null)
        {
            distanceText.enabled = showLiveTracker && hasCoin;
        }

        if (minimapImage != null)
        {
            minimapImage.enabled = showMinimap;
        }

        bool showMarkers = showMinimap && showOriginDestinationMarkers;
        if (originMarkerRect != null)
        {
            originMarkerRect.gameObject.SetActive(showMarkers && playerTransform != null);
        }

        if (destinationMarkerRect != null)
        {
            destinationMarkerRect.gameObject.SetActive(showMarkers && hasCoin);
        }

        if (minimapCamera != null)
        {
            minimapCamera.enabled = showMinimap;
        }
    }

    private void UpdateMinimapCamera()
    {
        if (!showMinimap || minimapCamera == null || playerTransform == null)
        {
            return;
        }

        Vector3 targetPos = playerTransform.position + Vector3.up * minimapHeight;
        minimapCamera.transform.position = Vector3.Lerp(
            minimapCamera.transform.position,
            targetPos,
            minimapFollowSpeed * Time.deltaTime
        );

        minimapCamera.transform.rotation = Quaternion.Euler(90f, playerTransform.eulerAngles.y, 0f);
    }

    private void UpdateLiveTracker()
    {
        if (!showLiveTracker || playerCamera == null || playerTransform == null || trackedCoin == null)
        {
            return;
        }

        Vector3 coinWorld = trackedCoin.transform.position + Vector3.up * trackerHeightOffset;
        Vector3 viewport = playerCamera.WorldToViewportPoint(coinWorld);

        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 coinScreen = new Vector2(viewport.x * Screen.width, viewport.y * Screen.height);
        Vector2 direction = coinScreen - screenCenter;

        if (viewport.z < 0f)
        {
            direction = -direction;
        }

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector2.up;
        }

        Vector2 dirNorm = direction.normalized;
        float halfWidth = (Screen.width * 0.5f) - arrowEdgePadding;
        float halfHeight = (Screen.height * 0.5f) - arrowEdgePadding;

        Vector2 clamped = new Vector2(
            Mathf.Clamp(direction.x, -halfWidth, halfWidth),
            Mathf.Clamp(direction.y, -halfHeight, halfHeight)
        );

        trackerArrowRect.anchoredPosition = clamped;

        float angle = Mathf.Atan2(dirNorm.y, dirNorm.x) * Mathf.Rad2Deg - 90f;
        trackerArrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);

        float distance = Vector3.Distance(playerTransform.position, trackedCoin.transform.position);
        distanceText.text = "Coin: " + Mathf.RoundToInt(distance) + " m";
    }

    private void UpdateMapMarkers()
    {
        if (!showMinimap || !showOriginDestinationMarkers || minimapRect == null)
        {
            return;
        }

        if (originMarkerRect != null)
        {
            originMarkerRect.anchoredPosition = Vector2.zero;
        }

        if (destinationMarkerRect == null || playerTransform == null || trackedCoin == null)
        {
            return;
        }

        Vector3 delta = trackedCoin.transform.position - playerTransform.position;
        delta.y = 0f;

        Quaternion yaw = Quaternion.Euler(0f, playerTransform.eulerAngles.y, 0f);
        Vector3 local = Quaternion.Inverse(yaw) * delta;

        float pixelsPerWorldUnit = (minimapSize * 0.5f) / Mathf.Max(0.1f, minimapHeight);
        Vector2 marker = new Vector2(local.x, local.z) * pixelsPerWorldUnit;

        float half = (minimapSize * 0.5f) - markerEdgePadding;
        marker.x = Mathf.Clamp(marker.x, -half, half);
        marker.y = Mathf.Clamp(marker.y, -half, half);

        destinationMarkerRect.anchoredPosition = marker;
    }
}