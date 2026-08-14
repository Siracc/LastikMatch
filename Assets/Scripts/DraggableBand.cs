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
    public LineRenderer lineLeft;
    public LineRenderer lineRight;
    public LineRenderer directionArrow;

    [Header("Ayarlar")]
    public float maxPullDistance = 3f;
    public float returnSpeed = 10f;
    public float launchForce = 10f;
    public float bandWidth = 0.05f;
    public Color bandColor = Color.black;
    public float ballSpawnOffsetY = 0.5f;
    public float arrowLength = 1f;

    private Camera mainCamera;
    private bool isDragging = false;
    private Vector3 pullOrigin;
    private GameObject selectedBall;
    private Coroutine returnCoroutine;

    [Header("Katmanlar")]
    public LayerMask ballLayer;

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

        SetupLine(lineLeft);
        SetupLine(lineRight);
        SetupLine(directionArrow);

        pullOrigin = pullPoint.position;
        UpdateLines();
    }

    void SetupLine(LineRenderer line)
    {
        line.positionCount = 2;
        line.startWidth = bandWidth;
        line.endWidth = bandWidth;
        line.startColor = bandColor;
        line.endColor = bandColor;

        if (!line.sharedMaterial)
        {
            Shader unlit = Shader.Find("Unlit/Color");
            if (unlit != null)
            {
                line.material = new Material(unlit);
                line.material.color = bandColor;
            }
        }
    }

    void Update()
    {
        if (!mainCamera) return;

        Vector3 mousePos = Input.mousePosition;

        // Koruma: Mouse pozisyonu geçersiz mi?
        if (float.IsNaN(mousePos.x) || float.IsNaN(mousePos.y) ||
            float.IsInfinity(mousePos.x) || float.IsInfinity(mousePos.y))
        {
            return;
        }

        mousePos.z = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mousePos);
        mouseWorldPos.z = 0;

        // Tıklama
        if (Input.GetMouseButtonDown(0))
        {
            Collider2D hit = Physics2D.OverlapPoint(mouseWorldPos, ballLayer);
            if (hit != null && hit.CompareTag("Ball"))
            {
                BallController ballController = hit.GetComponent<BallController>();
                if (ballController != null &&
                    ballController.owner == bandOwner &&
                    hit.enabled &&
                    ballController.IsInteractable()) // 🔒 Rakip sahadaysa false olur
                {
                    selectedBall = hit.gameObject;
                    isDragging = true;
                    pullOrigin = pullPoint.position;
                }
            }
        }


        // Germe
        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 direction = mouseWorldPos - pullOrigin;

            if (bandDirection == BandDirection.Up && direction.y > 0) direction.y = 0;
            if (bandDirection == BandDirection.Down && direction.y < 0) direction.y = 0;

            if (direction.magnitude > maxPullDistance)
                direction = direction.normalized * maxPullDistance;

            pullPoint.position = pullOrigin + direction;

            if (selectedBall)
            {
                Vector3 offset = (bandDirection == BandDirection.Up) ? Vector3.up : Vector3.down;
                selectedBall.transform.position = pullPoint.position + offset * ballSpawnOffsetY;
            }
        }

        // Bırakma
        if (isDragging && Input.GetMouseButtonUp(0))
        {
            isDragging = false;

            if (selectedBall != null)
            {
                Rigidbody2D rb = selectedBall.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    Vector3 dirLeft = (pullPoint.position - anchorLeft.position).normalized;
                    Vector3 dirRight = (pullPoint.position - anchorRight.position).normalized;
                    Vector3 middleDir = (dirLeft + dirRight).normalized;

                    float verticalPull = Mathf.Abs(pullPoint.position.y - pullOrigin.y);
                    float pullStrength = Mathf.Clamp01(verticalPull / maxPullDistance);

                    rb.linearVelocity = -middleDir * launchForce * pullStrength;
                }

                selectedBall = null;
            }

            if (returnCoroutine != null) StopCoroutine(returnCoroutine);
            returnCoroutine = StartCoroutine(ReturnPullPoint());
        }

        UpdateLines();
    }

    void UpdateLines()
    {
        lineLeft.SetPosition(0, anchorLeft.position);
        lineLeft.SetPosition(1, pullPoint.position);
        lineRight.SetPosition(0, anchorRight.position);
        lineRight.SetPosition(1, pullPoint.position);

        Vector3 dirLeft = (pullPoint.position - anchorLeft.position).normalized;
        Vector3 dirRight = (pullPoint.position - anchorRight.position).normalized;
        Vector3 middleDir = (dirLeft + dirRight).normalized;

        directionArrow.SetPosition(0, pullPoint.position);
        directionArrow.SetPosition(1, pullPoint.position - middleDir * arrowLength);
    }

    IEnumerator ReturnPullPoint()
    {
        while (Vector3.Distance(pullPoint.position, pullOrigin) > 0.01f)
        {
            pullPoint.position = Vector3.MoveTowards(pullPoint.position, pullOrigin, returnSpeed * Time.deltaTime);
            UpdateLines();
            yield return null;
        }

        pullPoint.position = pullOrigin;
        returnCoroutine = null;
    }
}
