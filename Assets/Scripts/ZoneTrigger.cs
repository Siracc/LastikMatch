using UnityEngine;

public class ZoneTrigger : MonoBehaviour
{
    public BallOwner areaOwner;

    private void OnTriggerEnter2D(Collider2D other)
    {
        BallController ball = other.GetComponent<BallController>();
        if (ball != null)
        {
            UpdateInteractability(ball);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        BallController ball = other.GetComponent<BallController>();
        if (ball != null)
        {
            UpdateInteractability(ball);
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

    private void UpdateInteractability(BallController ball)
    {
        if (ball.owner != areaOwner)
        {
            ball.SetInteractable(false);
        }
        else
        {
            ball.SetInteractable(true);
        }
    }
}
