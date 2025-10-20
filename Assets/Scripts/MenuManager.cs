using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("UI Buttons")]
    public Button hostButton;
    public Button joinButton;

    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    private void Start()
    {
        hostButton.onClick.AddListener(OnHostClicked);
        joinButton.onClick.AddListener(OnJoinClicked);
    }

    private void OnHostClicked()
    {
        Debug.Log("Host button clicked!");

        // Start as host (server + client)
        if (NetworkManager.Singleton.StartHost())
        {
            Debug.Log("Host started successfully!");

            // Load the game scene
            NetworkManager.Singleton.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);

            // Spawn the host's player object manually
            SpawnPlayer(NetworkManager.Singleton.LocalClientId);
        }
        else
        {
            Debug.LogError("Failed to start host!");
        }
    }

    private void OnJoinClicked()
    {
        Debug.Log("Join button clicked!");
        NetworkManager.Singleton.StartClient();
    }

    private void SpawnPlayer(ulong clientId)
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Player Prefab not assigned in MainMenuManager!");
            return;
        }

        GameObject playerInstance = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
        var networkObject = playerInstance.GetComponent<NetworkObject>();
        if (networkObject != null)
        {
            networkObject.SpawnAsPlayerObject(clientId, true);
            Debug.Log("Spawned player for Host!");
        }
        else
        {
            Debug.LogError("Player prefab has no NetworkObject component!");
        }
    }

    private void OnDestroy()
    {
        if (hostButton != null)
            hostButton.onClick.RemoveListener(OnHostClicked);
        if (joinButton != null)
            joinButton.onClick.RemoveListener(OnJoinClicked);
    }
}
