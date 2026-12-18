using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ARWorldGenerator : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] private ARPlanePlacementValidator placementValidator;

    [Header("Platform Prefabs")]
    [SerializeField] private GameObject startingPlatformPrefab;
    [SerializeField] private GameObject[] largePlatformPrefabs;
    [SerializeField] private GameObject[] mediumPlatformPrefabs;
    [SerializeField] private GameObject[] smallPlatformPrefabs;

    [Header("Platform Sizes")]
    [SerializeField] private Vector2 startingSize = new Vector2(3, 3);
    [SerializeField] private Vector2 largeSize = new Vector2(4, 4);
    [SerializeField] private Vector2 mediumSize = new Vector2(2.5f, 2.5f);
    [SerializeField] private Vector2 smallSize = new Vector2(1.2f, 1.2f);

    [Header("Platform Counts")]
    [SerializeField] private int minimumLargePlatforms = 1;
    [SerializeField] private int maximumLargePlatforms = 4;
    [SerializeField] private int minimumMediumPlatforms = 2;
    [SerializeField] private int maximumMediumPlatforms = 5;

    [Header("Generation Settings")]
    [SerializeField] private float minimumPlatformSpacing = 2f;
    [SerializeField] private float connectionSpacing = 0.9f;

    [Header("Player")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private float playerSpawnHeight = 0.5f;

    [Header("Player Controls")]
    [SerializeField] private Button jumpButton;
    [SerializeField] private FixedJoystick joystick;

    [Header("Coins")]
    [SerializeField] private CoinSpawner coinSpawner;

    private Transform generatedWorld;

    private readonly List<Vector3> occupiedPositions = new List<Vector3>();
    private readonly List<Vector3> mainPlatformPositions = new List<Vector3>();

    private bool hasGenerated;

    //Generate the complete AR world
    public void GenerateWorld(Transform frozenPlanesRoot)
    {
        if (hasGenerated ||
            frozenPlanesRoot == null ||
            placementValidator == null ||
            startingPlatformPrefab == null ||
            playerPrefab == null ||
            joystick == null ||
            jumpButton == null)
        {
            return;
        }

        placementValidator.SetFrozenPlanes(frozenPlanesRoot);

        generatedWorld = new GameObject("Generated World").transform;

        occupiedPositions.Clear();
        mainPlatformPositions.Clear();

        GenerateStartingPlatform();

        if (mainPlatformPositions.Count == 0)
            return;

        GenerateMainPlatforms();
        GenerateConnections();

        if (coinSpawner != null)
            coinSpawner.SpawnCoins(generatedWorld);

        Physics.SyncTransforms();

        hasGenerated = true;
    }

    //Spawn the starting platform and player
    private void GenerateStartingPlatform()
    {
        if (!placementValidator.TryFindPlacement(
            startingSize,
            Quaternion.identity,
            occupiedPositions,
            0f,
            out Vector3 position))
        {
            return;
        }

        GameObject platform = Instantiate(
            startingPlatformPrefab,
            position,
            Quaternion.identity,
            generatedWorld
        );

        platform.name = "Starting Platform";

        Collider platformCollider = platform.GetComponentInChildren<Collider>();

        if (platformCollider == null)
            return;

        occupiedPositions.Add(position);
        mainPlatformPositions.Add(position);

        Vector3 playerPosition = new Vector3(
            position.x,
            platformCollider.bounds.max.y + playerSpawnHeight,
            position.z
        );

        GameObject player = Instantiate(
            playerPrefab,
            playerPosition,
            Quaternion.identity,
            generatedWorld
        );

        player.name = "Player";

        Playermovement movement = player.GetComponent<Playermovement>();

        if (movement == null)
            movement = player.GetComponentInChildren<Playermovement>();

        if (movement == null)
            return;

        //Connect player controls
        movement.mJoystick = joystick;

        jumpButton.onClick.RemoveListener(movement.Jump);
        jumpButton.onClick.AddListener(movement.Jump);
    }

    //Generate large and medium platforms
    private void GenerateMainPlatforms()
    {
        int largeCount = Random.Range(
            minimumLargePlatforms,
            maximumLargePlatforms + 1
        );

        int mediumCount = Random.Range(
            minimumMediumPlatforms,
            maximumMediumPlatforms + 1
        );

        for (int i = 0; i < largeCount; i++)
        {
            SpawnMainPlatform(
                GetRandomPrefab(largePlatformPrefabs),
                largeSize,
                "Large Platform"
            );
        }

        for (int i = 0; i < mediumCount; i++)
        {
            SpawnMainPlatform(
                GetRandomPrefab(mediumPlatformPrefabs),
                mediumSize,
                "Medium Platform"
            );
        }
    }

    //Find a valid position and spawn a main platform
    private void SpawnMainPlatform(
        GameObject prefab,
        Vector2 size,
        string platformName)
    {
        if (prefab == null)
            return;

        Quaternion rotation = Quaternion.Euler(
            0,
            Random.Range(0f, 360f),
            0
        );

        if (!placementValidator.TryFindPlacement(
            size,
            rotation,
            occupiedPositions,
            minimumPlatformSpacing,
            out Vector3 position))
        {
            return;
        }

        GameObject platform = Instantiate(
            prefab,
            position,
            rotation,
            generatedWorld
        );

        platform.name = platformName;

        occupiedPositions.Add(position);
        mainPlatformPositions.Add(position);
    }

    //Connect the main platforms using smaller platforms
    private void GenerateConnections()
    {
        if (smallPlatformPrefabs == null ||
            smallPlatformPrefabs.Length == 0)
        {
            return;
        }

        float spacing = Mathf.Max(
            0.5f,
            smallSize.x * connectionSpacing
        );

        for (int i = 0; i < mainPlatformPositions.Count - 1; i++)
        {
            Vector3 start = mainPlatformPositions[i];
            Vector3 end = mainPlatformPositions[i + 1];

            Vector3 direction = end - start;
            direction.y = 0;

            float distance = direction.magnitude;

            if (distance < 0.1f)
                continue;

            Quaternion rotation = Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );

            int connectorCount = Mathf.Max(
                0,
                Mathf.CeilToInt(distance / spacing) - 1
            );

            for (int j = 1; j <= connectorCount; j++)
            {
                float t = (float)j / (connectorCount + 1);

                Vector3 position = Vector3.Lerp(start, end, t);

                if (!placementValidator.IsFootprintValid(
                    position,
                    rotation,
                    smallSize))
                {
                    continue;
                }

                GameObject prefab = GetRandomPrefab(smallPlatformPrefabs);

                if (prefab == null)
                    continue;

                GameObject connector = Instantiate(
                    prefab,
                    position,
                    rotation,
                    generatedWorld
                );

                connector.name = "Small Connecting Platform";
            }
        }
    }

    //Pick a random platform prefab
    private GameObject GetRandomPrefab(GameObject[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0)
            return null;

        return prefabs[Random.Range(0, prefabs.Length)];
    }

    //Return the generated world
    public Transform GetGeneratedWorld()
    {
        return generatedWorld;
    }
}
