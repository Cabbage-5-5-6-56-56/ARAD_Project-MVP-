using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerFallRespawn : MonoBehaviour
{
    [Header("Respawn Settings")]
    [SerializeField] private float fallDistance = 5f;

    private Rigidbody rb;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();

        //Remember the original starting position
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    private void Update()
    {
        if (transform.position.y < spawnPosition.y - fallDistance)
        {
            Respawn();
        }
    }

    public void Respawn()
    {
        Debug.Log("Player fell! Respawning...");

        //Stop existing movement
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        //Restore original position and rotation
        rb.position = spawnPosition;
        rb.rotation = spawnRotation;

        //Make sure physics updates the new position
        Physics.SyncTransforms();
    }
}
