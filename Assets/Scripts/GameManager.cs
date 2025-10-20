using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : NetworkBehaviour
{
    [Header("Prefabs")]
    public GameObject heroPrefab;
    public GameObject villainPrefab;

    [Header("Spawn Points")]
    public Transform heroSpawnPoint;
    public Transform villainSpawnPoint;

    private Dictionary<ulong, GameObject> playerObjects = new Dictionary<ulong, GameObject>();
    private bool heroAssigned = false;
    private void Awake()
    {
        // Make players not collide with each other
        int playerLayer = LayerMask.NameToLayer("Player");
        Physics2D.IgnoreLayerCollision(playerLayer, playerLayer, true);
    }

    private void Start()
    {
        if (IsServer)
        {
            // Subscribe to client connected event
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;

            // ✅ Manually spawn for host (local client)
            SpawnHostPlayer();
        }
    }

    private void SpawnHostPlayer()
    {
        ulong hostClientId = NetworkManager.Singleton.LocalClientId;

        // Host will always be the Hero (first player)
        SpawnPlayerServerRpc(hostClientId, true);
        heroAssigned = true;

        Debug.Log("Spawned host as Hero!");
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"Client {clientId} connected!");

        // Skip if it's the host (already spawned)
        if (clientId == NetworkManager.Singleton.LocalClientId)
            return;

        // Assign roles: first player is hero, second is villain
        if (!heroAssigned)
        {
            SpawnPlayerServerRpc(clientId, true); // Hero
            heroAssigned = true;
        }
        else
        {
            SpawnPlayerServerRpc(clientId, false); // Villain
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void SpawnPlayerServerRpc(ulong clientId, bool isHero)
    {
        GameObject prefabToSpawn = isHero ? heroPrefab : villainPrefab;
        Transform spawnPoint = isHero ? heroSpawnPoint : villainSpawnPoint;

        GameObject playerObj = Instantiate(prefabToSpawn, spawnPoint.position, Quaternion.identity);
        NetworkObject netObj = playerObj.GetComponent<NetworkObject>();
        netObj.SpawnAsPlayerObject(clientId);

        PlayerController playerController = playerObj.GetComponent<PlayerController>();
        playerController.isHero.Value = isHero;

        playerObjects[clientId] = playerObj;

        Debug.Log($"Spawned {(isHero ? "Hero" : "Villain")} for client {clientId}");
    }

    public void OnPlayerDied(bool heroLost)
    {
        bool heroWon = !heroLost;
        LoadWinnerSceneClientRpc(heroWon);
    }

    [ClientRpc]
    private void LoadWinnerSceneClientRpc(bool heroWon)
    {
        PlayerPrefs.SetInt("HeroWon", heroWon ? 1 : 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene("WinnerScene");
    }

    public override void OnDestroy()
    {
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }

        base.OnDestroy();
    }
}
