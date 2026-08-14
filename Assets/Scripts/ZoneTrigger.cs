using UnityEngine;

public class ZoneTrigger : MonoBehaviour
{
    public BallOwner areaOwner;

    private void OnTriggerEnter2D(Collider2D other)
    {
        BallController ball = other.GetComponent<BallController>();
        if (ball != null)
        {
            ball.SetCurrentZone(areaOwner);
            if (GameManager.Instance != null) GameManager.Instance.CheckRoundOver();
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        BallController ball = other.GetComponent<BallController>();
        if (ball != null)
        {
            ball.SetCurrentZone(areaOwner);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        BallController ball = other.GetComponent<BallController>();
        if (ball != null)
        {
            ball.CheckZoneStatus();
        }
    }
}


