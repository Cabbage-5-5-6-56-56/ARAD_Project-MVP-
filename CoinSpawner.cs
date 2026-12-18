using System.Collections.Generic;
using UnityEngine;

public class CoinSpawner : MonoBehaviour
{
    [Header("Coin Settings")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private CoinManager coinManager;
    [SerializeField] private int minimumCoins = 3;
    [SerializeField] private int maximumCoins = 6;

    [Header("Spawn Settings")]
    [SerializeField] private float coinHeight = 0.5f;
    [SerializeField] private float randomOffset = 0.3f;

    private readonly List<GameObject> availablePlatforms =
        new List<GameObject>();

    //Spawn coins on randomly selected platforms
    public void SpawnCoins(Transform generatedWorld)
    {
        if (generatedWorld == null || coinPrefab == null || coinManager == null)
            return;

        coinManager.ResetCoins();
        availablePlatforms.Clear();

        foreach (Transform child in generatedWorld)
        {
            if (child.name.Contains("Platform") &&
                child.GetComponentInChildren<Collider>() != null)
            {
                availablePlatforms.Add(child.gameObject);
            }
        }

        if (availablePlatforms.Count == 0)
            return;

        int coinCount = Random.Range(minimumCoins, maximumCoins + 1);
        coinCount = Mathf.Min(coinCount, availablePlatforms.Count);

        for (int i = 0; i < coinCount; i++)
        {
            int index = Random.Range(0, availablePlatforms.Count);

            GameObject platform = availablePlatforms[index];
            availablePlatforms.RemoveAt(index);

            SpawnCoinOnPlatform(platform);
        }
    }

    //Spawn a coin on top of a platform
    private void SpawnCoinOnPlatform(GameObject platform)
    {
        Collider platformCollider =
            platform.GetComponentInChildren<Collider>();

        if (platformCollider == null)
            return;

        Bounds bounds = platformCollider.bounds;

        Vector3 position = new Vector3(
            Random.Range(bounds.min.x + randomOffset, bounds.max.x - randomOffset),
            bounds.max.y + coinHeight,
            Random.Range(bounds.min.z + randomOffset, bounds.max.z - randomOffset)
        );

        GameObject coin = Instantiate(
            coinPrefab,
            position,
            Quaternion.identity,
            platform.transform
        );

        coin.name = "Collectible Coin";

        coinManager.RegisterCoin();
    }
}
