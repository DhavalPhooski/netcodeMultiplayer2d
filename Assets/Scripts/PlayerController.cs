using UnityEngine;
using Unity.Netcode;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;

    [Header("Ground Check")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.1f;

    [Header("Combat Settings")]
    public float attackRange = 1.5f;
    public int attackDamage = 10;
    public float attackCooldown = 1f;

    [Header("Health")]
    public NetworkVariable<int> health = new NetworkVariable<int>(100);

    private Rigidbody2D rb;
    private float lastAttackTime;
    private bool isDead = false;

    // Network variable to track if this is Hero or Villain
    public NetworkVariable<bool> isHero = new NetworkVariable<bool>(false);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        // Ensure gravity is off
        //if (rb != null)
        //{
        //    rb.gravityScale = 5;
        //}
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"Player spawned! IsOwner: {IsOwner}, IsServer: {IsServer}, ClientId: {OwnerClientId}");

        // Only the owner can control this player
        if (!IsOwner)
        {
            Debug.Log("Not owner, disabling input");
            return;
        }

        Debug.Log("I am the owner! Enabling controls");

        // Set camera to follow this player
        Camera.main.transform.position = new Vector3(transform.position.x, transform.position.y, -10);
    }

    private void Update()
    {
        // Debug log to check if Update is being called
        if (IsOwner && Input.GetKeyDown(KeyCode.A))
        {
            Debug.Log("A key pressed! IsOwner: " + IsOwner);
        }

        // Only owner can control
        if (!IsOwner || isDead) return;

        HandleMovement();
        HandleAttack();
    }

    private void HandleMovement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal"); // A/D or Arrow keys

        if (horizontal != 0)
        {
            Debug.Log($"Moving! Horizontal: {horizontal}, IsOwner: {IsOwner}, Position: {transform.position}");
        }

        Vector2 movement = new Vector2(horizontal * moveSpeed, 0);
        rb.linearVelocity = movement;

        // Keep rotation locked
        transform.rotation = Quaternion.identity;

        // Manual sync if not server
        if (IsOwner && !IsServer)
        {
            SyncPositionServerRpc(transform.position);
        }
    }

    [ServerRpc]
    private void SyncPositionServerRpc(Vector2 position)
    {
        // Server updates position and syncs to all clients
        transform.position = position;
    }

    private void HandleAttack()
    {
        // Attack with Space key
        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= lastAttackTime + attackCooldown)
        {
            lastAttackTime = Time.time;
            PerformAttackServerRpc();
        }
    }

    [ServerRpc]
    private void PerformAttackServerRpc()
    {
        // Use Physics2D.OverlapCircle to detect enemies
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, attackRange);

        foreach (Collider2D hit in hits)
        {
            // Don't hit ourselves
            if (hit.gameObject == gameObject) continue;

            // Check if it's another player
            PlayerController otherPlayer = hit.GetComponent<PlayerController>();
            if (otherPlayer != null && otherPlayer.isHero.Value != isHero.Value)
            {
                // Deal damage
                otherPlayer.TakeDamage(attackDamage);
                Debug.Log($"Player attacked for {attackDamage} damage!");
            }
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        health.Value -= damage;
        Debug.Log($"Player took {damage} damage. Health: {health.Value}");

        if (health.Value <= 0)
        {
            health.Value = 0;
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        Debug.Log("Player died!");

        // Notify game manager about death
        if (IsServer)
        {
            GameManager gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null)
            {
                gameManager.OnPlayerDied(isHero.Value);
            }
        }
    }

    // Visualize attack range in editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}