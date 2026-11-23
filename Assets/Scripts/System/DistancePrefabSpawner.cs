using UnityEngine;

public class DistancePrefabSpawner : MonoBehaviour
{
    [Header("Target")]
    public Transform player;

    [Header("Spawn Settings")]
    public GameObject[] prefabs;
    public Transform[] spawnPoints;

    [Header("Distance")]
    public float triggerDistance = 5f;

    private bool hasSpawned = false;

    void Update()
    {
        if (hasSpawned || player == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance <= triggerDistance)
        {
            SpawnPrefabs();
        }
    }

    void SpawnPrefabs()
    {
        hasSpawned = true;

        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] == null)
                continue;

            Vector3 spawnPosition;

            if (spawnPoints.Length > i && spawnPoints[i] != null)
            {
                spawnPosition = spawnPoints[i].position;
            }
            else
            {
                spawnPosition = transform.position;
            }

            Instantiate(
                prefabs[i],
                spawnPosition,
                Quaternion.identity
            );
        }
    }
}