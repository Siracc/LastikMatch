using UnityEngine;
using System.Collections;

public class DraggableBand : MonoBehaviour
{
    public enum BandDirection { Up, Down }
    public BandDirection bandDirection = BandDirection.Up;
    public BallOwner bandOwner;

    [Header("Referanslar")]
    public Transform anchorLeft;
    public Transform anchorRight;
    public Transform pullPoint;
    public LineRenderer lineLeft;  // Ana Lastik Gövdesi
    public LineRenderer lineRight; // Lastik Üstü 3D Işık Yansıması (Highlight Line)
    public LineRenderer directionArrow;

    [Header("Lastik Ayarları")]
    [SerializeField] private float maxPullDistance = 3f;
    [SerializeField] private float launchForce = 18f;
    [SerializeField] private float bandWidth = 0.08f;
    [SerializeField] private float minBandWidth = 0.04f;
    [SerializeField] private Color bandColor = Color.black;
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 1f, 0.4f); // Işık Yansıması Rengi
    [SerializeField] private float ballSpawnOffsetY = 0.4f;
    [SerializeField] private float arrowLength = 1f;
    [SerializeField] private float spinFactor = 300f; // Spin/Tork çarpanı

    [Header("Titreşim & Salınım Ayarları")]
    [SerializeField] private float springFrequency = 25f; // Titreşim hızı
    [SerializeField] private float springDamping = 6f;    // Sönümlenme miktarı

    [Header("Eşik ve Sınır Ayarları")]
    [SerializeField] private float cancelReleaseThreshold = 0.08f; // Fırlatma iptal eşiği
    [SerializeField] private float pullBehindDeadzone = 0.05f;     // Lastik arkası ölü bölge eşiği
    [SerializeField] private float anchorClampMargin = 0.3f;       // Ankraj kenar payı

    [Header("Katmanlar")]
    [SerializeField] private LayerMask ballLayer;

    private Camera mainCamera;
    private bool isDragging = false;
    private Vector3 pullOrigin;
    private GameObject selectedBall;
    private Coroutine returnCoroutine;
    private int activeFingerId = -1;

    private const int BEZIER_SEGMENTS = 32;
    private static Material sharedBandMaterial;

    void Start()
    {
        mainCamera = Camera.main;
        if (!mainCamera) { Debug.LogError("Main Camera bulunamadı."); enabled = false; return; }

        if (!anchorLeft || !anchorRight || !pullPoint || !lineLeft || !lineRight || !directionArrow)
        {
            Debug.LogError("Tüm referansları atadığınızdan emin olun.");
            enabled = false;
            return;
        }

        SetupSharedMaterial();

        SetupLine(lineLeft, BEZIER_SEGMENTS + 1, bandWidth, bandColor, 5);
        SetupLine(lineRight, BEZIER_SEGMENTS + 1, bandWidth * 0.35f, highlightColor, 6);
        SetupLine(directionArrow, 2, bandWidth * 0.5f, bandColor, 7);

        pullOrigin = pullPoint.position;
        UpdateLines(0f);
    }

    private void SetupSharedMaterial()
    {
        if (sharedBandMaterial == null)
        {
            Shader spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (spriteShader == null) spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null) spriteShader = Shader.Find("Unlit/Color");

            if (spriteShader != null)
            {
                sharedBandMaterial = new Material(spriteShader);
            }
        }
    }

    private void SetupLine(LineRenderer line, int posCount, float width, Color color, int sortingOrder)
    {
        line.positionCount = posCount;
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = color;
        line.endColor = color;

        line.numCornerVertices = 10;
        line.numCapVertices = 10;

        line.sortingLayerName = "Default";
        line.sortingOrder = sortingOrder;

        if (sharedBandMaterial != null)
        {
            line.sharedMaterial = sharedBandMaterial;
        }
    }

    void Update()
    {
        if (!mainCamera) return;

        if (GameManager.Instance != null && !GameManager.Instance.IsGamePlaying())
        {
            if (isDragging) CancelDrag();
            return;
        }

        if (Input.touchCount > 0)
        {
            HandleTouchInput();
        }
        else
        {
            HandleMouseInput();
        }
    }

    private void HandleTouchInput()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            Vector3 touchWorldPos = GetWorldPos(touch.position);

            if (touch.phase == TouchPhase.Began && !isDragging)
            {
                TrySelectBall(touchWorldPos, touch.fingerId);
            }
            else if (isDragging && touch.fingerId == activeFingerId)
            {
                if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    UpdateDrag(touchWorldPos);
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    ReleaseDrag();
                }
            }
        }
    }

    private void HandleMouseInput()
    {
        Vector3 mouseWorldPos = GetWorldPos(Input.mousePosition);

        if (Input.GetMouseButtonDown(0) && !isDragging)
        {
            TrySelectBall(mouseWorldPos, -1);
        }
        else if (isDragging && activeFingerId == -1 && Input.GetMouseButton(0))
        {
            UpdateDrag(mouseWorldPos);
        }
        else if (isDragging && activeFingerId == -1 && Input.GetMouseButtonUp(0))
        {
            ReleaseDrag();
        }
    }

    private Vector3 GetWorldPos(Vector3 screenPos)
    {
        if (float.IsNaN(screenPos.x) || float.IsNaN(screenPos.y) ||
            float.IsInfinity(screenPos.x) || float.IsInfinity(screenPos.y))
        {
            return Vector3.zero;
        }

        screenPos.z = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
        worldPos.z = 0;
        return worldPos;
    }

    private void TrySelectBall(Vector3 worldPos, int fingerId)
    {
        Collider2D hit = Physics2D.OverlapPoint(worldPos, ballLayer);
        if (hit != null && hit.CompareTag("Ball"))
        {
            BallController ballController = hit.GetComponent<BallController>();
            if (ballController != null &&
                hit.enabled &&
                ballController.IsInteractableFor(bandOwner))
            {
                selectedBall = hit.gameObject;
                isDragging = true;
                activeFingerId = fingerId;
                pullOrigin = pullPoint.position;

                // Sürükleme esnasında fizik çakışması ve sekmesini önlemek için Kinematic'e al
                Rigidbody2D rb = selectedBall.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                }

                if (returnCoroutine != null) StopCoroutine(returnCoroutine);
            }
        }
    }

    private bool IsPullingBehindBand(Vector3 targetWorldPos)
    {
        if (bandDirection == BandDirection.Up)
            return targetWorldPos.y < pullOrigin.y - pullBehindDeadzone;
        else
            return targetWorldPos.y > pullOrigin.y + pullBehindDeadzone;
    }

    private void UpdateDrag(Vector3 currentWorldPos)
    {
        float minX = Mathf.Min(anchorLeft.position.x, anchorRight.position.x) + anchorClampMargin;
        float maxX = Mathf.Max(anchorLeft.position.x, anchorRight.position.x) - anchorClampMargin;
        float clampedX = Mathf.Clamp(currentWorldPos.x, minX, maxX);

        Vector3 targetWorldPos = new Vector3(clampedX, currentWorldPos.y, 0f);

        bool isBehindBand = IsPullingBehindBand(targetWorldPos);

        if (isBehindBand)
        {
            Vector3 direction = targetWorldPos - pullOrigin;

            if (bandDirection == BandDirection.Up && direction.y > 0) direction.y = 0;
            if (bandDirection == BandDirection.Down && direction.y < 0) direction.y = 0;

            float pullDist = direction.magnitude;
            if (pullDist > maxPullDistance)
            {
                direction = direction.normalized * maxPullDistance;
                pullDist = maxPullDistance;
            }

            pullPoint.position = pullOrigin + direction;

            if (selectedBall)
            {
                Vector3 offset = (bandDirection == BandDirection.Up) ? Vector3.up : Vector3.down;
                selectedBall.transform.position = pullPoint.position + offset * ballSpawnOffsetY;
            }

            float pullRatio = Mathf.Clamp01(pullDist / maxPullDistance);
            UpdateLines(pullRatio);
        }
        else
        {
            // Lastik hizasının arkasına geçilmediyse top parmağı takip eder, lastik gerilmez
            pullPoint.position = pullOrigin;

            if (selectedBall)
            {
                selectedBall.transform.position = targetWorldPos;
            }

            UpdateLines(0f);
        }
    }

    private void ReleaseDrag()
    {
        if (!isDragging) return;

        bool isBehindBand = IsPullingBehindBand(pullPoint.position);
        float pullDist = Vector3.Distance(pullPoint.position, pullOrigin);
        float pullRatio = Mathf.Clamp01(pullDist / maxPullDistance);

        // Lastik arkasına gerilmemişse veya eşik altındaysa fırlatma yapma, iptal et
        if (!isBehindBand || pullRatio < cancelReleaseThreshold)
        {
            CancelDrag();
            return;
        }

        if (selectedBall != null)
        {
            Rigidbody2D rb = selectedBall.GetComponent<Rigidbody2D>();
            BallController ballCtrl = selectedBall.GetComponent<BallController>();

            if (rb != null)
            {
                // Fırlatma anında tekrar Dynamic fiziğe geç
                rb.bodyType = RigidbodyType2D.Dynamic;

                Vector3 dirLeft = (pullPoint.position - anchorLeft.position).normalized;
                Vector3 dirRight = (pullPoint.position - anchorRight.position).normalized;
                Vector3 middleDir = (dirLeft + dirRight).normalized;

                float quadraticStrength = Mathf.Pow(pullRatio, 2f);
                float finalForce = launchForce * quadraticStrength;

                rb.linearVelocity = -middleDir * finalForce;

                float horizontalOffset = pullPoint.position.x - pullOrigin.x;
                rb.angularVelocity = -horizontalOffset * spinFactor * pullRatio;

                if (ballCtrl != null) ballCtrl.OnLaunched();
            }

            selectedBall = null;
        }

        isDragging = false;
        activeFingerId = -1;

        if (returnCoroutine != null) StopCoroutine(returnCoroutine);
        returnCoroutine = StartCoroutine(DampedSpringReturn());
    }

    private void CancelDrag()
    {
        if (selectedBall != null)
        {
            Rigidbody2D rb = selectedBall.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
            }
        }

        isDragging = false;
        activeFingerId = -1;
        selectedBall = null;

        if (returnCoroutine != null) StopCoroutine(returnCoroutine);
        returnCoroutine = StartCoroutine(DampedSpringReturn());
    }

    private void UpdateLines(float pullRatio)
    {
        float currentWidth = Mathf.Lerp(bandWidth, minBandWidth, pullRatio);
        float currentHighlightWidth = currentWidth * 0.35f;

        // Lastik gerildikçe hafif renk solması / ton açılması (Stretch Color Gradient)
        Color stretchedColor = Color.Lerp(bandColor, new Color(bandColor.r * 1.3f, bandColor.g * 1.3f, bandColor.b * 1.3f, bandColor.a * 0.9f), pullRatio);

        lineLeft.startWidth = currentWidth;
        lineLeft.endWidth = currentWidth;
        lineLeft.startColor = stretchedColor;
        lineLeft.endColor = stretchedColor;

        lineRight.startWidth = currentHighlightWidth;
        lineRight.endWidth = currentHighlightWidth;

        Vector3 p0 = anchorLeft.position;
        Vector3 p2 = anchorRight.position;
        Vector3 p1 = 2f * pullPoint.position - 0.5f * (p0 + p2);

        Vector3 highlightOffset = (bandDirection == BandDirection.Up) ? new Vector3(0, 0.015f, 0) : new Vector3(0, -0.015f, 0);

        lineLeft.positionCount = BEZIER_SEGMENTS + 1;
        lineRight.positionCount = BEZIER_SEGMENTS + 1;

        for (int i = 0; i <= BEZIER_SEGMENTS; i++)
        {
            float t = (float)i / BEZIER_SEGMENTS;
            Vector3 pointOnCurve = CalculateQuadraticBezierPoint(t, p0, p1, p2);

            lineLeft.SetPosition(i, pointOnCurve);
            // lineRight'ı 3D Işık Yansıması (Highlight Overlay) olarak aynı eğriye hafif offset ile çiziyoruz:
            lineRight.SetPosition(i, pointOnCurve + highlightOffset);
        }

        Vector3 dirLeft = (pullPoint.position - anchorLeft.position).normalized;
        Vector3 dirRight = (pullPoint.position - anchorRight.position).normalized;
        Vector3 middleDir = (dirLeft + dirRight).normalized;

        directionArrow.SetPosition(0, pullPoint.position);
        directionArrow.SetPosition(1, pullPoint.position - middleDir * (arrowLength * pullRatio));
    }

    private Vector3 CalculateQuadraticBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t;
        return u * u * p0 + 2 * u * t * p1 + t * t * p2;
    }

    // Sapan Titreşimi ve Salınımı (Damped Spring - Sub-Stepping Güvenlikli)
    IEnumerator DampedSpringReturn()
    {
        Vector3 displacement = pullPoint.position - pullOrigin;
        Vector3 velocity = Vector3.zero;

        while (displacement.magnitude > 0.005f || velocity.magnitude > 0.05f)
        {
            float dt = Time.deltaTime;
            const float maxStep = 0.008f; // Düşük FPS'te yay patlamasını önleyen sabit küçük adımlar

            while (dt > 0)
            {
                float step = Mathf.Min(dt, maxStep);
                Vector3 force = -springFrequency * springFrequency * displacement - 2f * springDamping * velocity;
                velocity += force * step;
                displacement += velocity * step;
                dt -= step;
            }

            pullPoint.position = pullOrigin + displacement;

            float remainingRatio = Mathf.Clamp01(displacement.magnitude / maxPullDistance);
            UpdateLines(remainingRatio);
            yield return null;
        }

        pullPoint.position = pullOrigin;
        UpdateLines(0f);
        returnCoroutine = null;
    }
}


