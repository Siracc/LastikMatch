using UnityEngine;

public class BallController : MonoBehaviour
{
    public BallOwner owner;
    private Collider2D ballCollider;
    private bool isInteractable = true;

    private void Awake()
    {
        ballCollider = GetComponent<Collider2D>();
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
        //ballCollider.enabled = value; // Collider aç/kapa işlemi burada
    }

    public bool IsInteractable()
    {
        return isInteractable;
    }

    // Bu metodu OnTriggerExit'ten çağırıyoruz, topun kendi bölgesine dönüp dönmediğini anlamak için
    public void CheckZoneStatus()
    {
        // Sahnedeki tüm ZoneTrigger'ları bul ve içindeysek ona göre davran
        ZoneTrigger[] allZones = FindObjectsOfType<ZoneTrigger>();

        foreach (var zone in allZones)
        {
            if (zone.GetComponent<Collider2D>().bounds.Contains(transform.position))
            {
                // İçinde olduğumuz bölge bizim değilse tıklanamaz
                if (zone.areaOwner != owner)
                {
                    SetInteractable(false);
                    return;
                }
                else
                {
                    SetInteractable(true);
                    return;
                }
            }
        }

        // Hiçbir bölgenin içinde değilsek default olarak tıklanabilir bırak
        SetInteractable(true);
    }
}
