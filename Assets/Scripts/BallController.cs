using UnityEngine;

public class BallController : MonoBehaviour
{
    public BallOwner owner; // Topun orijinal sahibi (Mavi / Kırmızı)
    public BallOwner currentZoneOwner; // Topun şu an içinde durduğu saha

    private Collider2D ballCollider;
    private Rigidbody2D rb;
    private bool isInteractable = true;
    private bool isLaunched = false;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private bool hasSavedInitialPosition = false;

    private void Awake()
    {
        ballCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();

        SaveInitialTransform();

        if (rb != null)
        {
            rb.linearDamping = 0.6f;  // Masa sürtünmesi (süzülme ve yavaşlama)
            rb.angularDamping = 0.4f; // Dönme direnci
        }
    }

    private void SaveInitialTransform()
    {
        if (!hasSavedInitialPosition)
        {
            initialLocalPosition = transform.localPosition;
            initialLocalRotation = transform.localRotation;
            hasSavedInitialPosition = true;
        }
    }

    private void Start()
    {
        SaveInitialTransform();
        currentZoneOwner = owner;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterBall(this);
        }
    }

    public void ResetToInitialPosition()
    {
        SaveInitialTransform();

        transform.localPosition = initialLocalPosition;
        transform.localRotation = initialLocalRotation;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        isLaunched = false;
        currentZoneOwner = owner;
        SetInteractable(true);
    }

    public void OnLaunched()
    {
        isLaunched = true;
    }

    public bool WasLaunched()
    {
        return isLaunched;
    }

    public void SetCurrentZone(BallOwner zoneOwner)
    {
        currentZoneOwner = zoneOwner;
    }

    public bool IsInteractableFor(BallOwner player)
    {
        // Sahasında duran HERHANGİ bir topu (kendi veya rakip topu) fırlatabilir!
        return isInteractable && (currentZoneOwner == player);
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
    }

    public bool IsInteractable()
    {
        return isInteractable;
    }

    public void CheckZoneStatus()
    {
        if (GameManager.Instance != null)
        {
            ZoneTrigger z1 = GameManager.Instance.player1Zone;
            ZoneTrigger z2 = GameManager.Instance.player2Zone;

            if (z1 != null && z1.GetComponent<Collider2D>() != null && z1.GetComponent<Collider2D>().bounds.Contains(transform.position))
            {
                SetCurrentZone(z1.areaOwner);
                GameManager.Instance.CheckRoundOver();
                return;
            }

            if (z2 != null && z2.GetComponent<Collider2D>() != null && z2.GetComponent<Collider2D>().bounds.Contains(transform.position))
            {
                SetCurrentZone(z2.areaOwner);
                GameManager.Instance.CheckRoundOver();
                return;
            }
        }
    }
}



