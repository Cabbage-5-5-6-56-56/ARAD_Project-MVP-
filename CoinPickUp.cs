using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    private bool isCollected;

    //Check if player layer touch the coin
    private void OnTriggerEnter(Collider other)
    {
        if (isCollected)
            return;

        if (other.gameObject.layer != LayerMask.NameToLayer("Player"))
            return;

        isCollected = true;

        if (CoinManager.Instance != null)
            CoinManager.Instance.CollectCoin();

        Destroy(gameObject);
    }
}
