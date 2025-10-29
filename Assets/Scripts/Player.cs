
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.SceneManagement;

public class Player : MonoBehaviour
{
    // movement values
    private float playerSpeed = 4.25f;
    private float jump = 2.0f;          // 3 1/2 tiles max double jump height
    private float gravity = -9.81f;

    // player variables
    private CharacterController controller;
    private Vector3 playerVelocity;
    private bool playerGrounded;

    private float damageCooldown = 1.5f; // seconds

    [Header("Animation Settings")]
    public Animator animator;  // player animator

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip jumpSFX;
    public AudioClip hurtSFX;

    [Header("UI")]
    public TextMeshProUGUI healthText;  

    [Header("Shooting Settings")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float shootCooldown = 0.5f;
    private float lastShootTime;

    [Header("Dash Settings")]
    public float dashSpeed = 12f;
    public float dashDistance = 5f;      
    public float dashDuration = 0.2f;    
    private bool isDashing = false;
    private bool canDash = true;      
    private Vector3 dashDirection;

    [Header("Invulnerability Settings")]
    public float invulnerabilityDuration = 1.0f; // seconds
    private bool isInvulnerable = false;
    private float lastDamageTime;

    [Header("Visuals")]
    public SpriteRenderer spriteRenderer;
    public float flashInterval = 0.1f;

    [Header("Health Settings")]
    public int maxHealth = 5;
    private int currentHealth;

    [Header("Input Actions")]
    public InputActionReference moveAction; // vector 2
    public InputActionReference jumpAction; // spacebar

    [Header("Jump Settings")]
    public int maxJumps = 2; // double jumping
    private int jumpCount = 0;  

    [Header("Sprite Settings")]
    public Transform spriteTransform; // player skin
    private bool facingRight = true; 

    void Awake() {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        currentHealth = maxHealth; // set initial player health
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        UpdateHealthUI();
    }

    public void PlayerDamage(int damage = 1) // player takes 1 damage no matter the source, 1 second damage cooldown to prevent instant death
    {
        if (isInvulnerable) return;

        if (Time.time - lastDamageTime < damageCooldown) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);
        lastDamageTime = Time.time;

        if (audioSource && hurtSFX)
            audioSource.PlayOneShot(hurtSFX);

        UpdateHealthUI();

        if (currentHealth <= 0) 
        { 
            PlayerDeath();
        } 
        else 
        {
            StartCoroutine(InvulnerabilityFlash());
        }
    }

    private void UpdateHealthUI()
    {
        if (healthText != null)
        {
            healthText.text = "HP: " + currentHealth;
        }
    }

    private IEnumerator InvulnerabilityFlash()
    {
        isInvulnerable = true;

        float elapsed = 0f;
        Color originalColor = spriteRenderer.color; // remember base color

        while (elapsed < damageCooldown)
        {
            // switch between colors
            spriteRenderer.color = (spriteRenderer.color == originalColor) ? Color.red : originalColor;

            yield return new WaitForSeconds(flashInterval);
            elapsed += flashInterval;
        }

        // return sprite to normal
        spriteRenderer.color = originalColor;
        isInvulnerable = false;
    }

    private IEnumerator Dash() 
    {
        isDashing = true;
        canDash = false;
        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            controller.Move(dashDirection * dashSpeed * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }
        isDashing = false;
    }   

    private void PlayerDeath()
    {
        StartCoroutine(RestartLevel()); // would have added death animation/gameover screen/more if time permitted
    }

    private IEnumerator RestartLevel()
    {
        yield return new WaitForSeconds(1.0f); // death delay
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.CompareTag("Enemy") || hit.collider.CompareTag("Trap"))
        {
            PlayerDamage();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("EnemyProjectile"))
        {
            PlayerDamage();
            Destroy(other.gameObject); // remove projectile
        }
    }

    private void OnDisable() {
        moveAction.action.Disable();
        jumpAction.action.Disable();
    }

    private void OnEnable() {
        moveAction.action.Enable();
        jumpAction.action.Enable();
    }

    private void Flip() // flip sprite
    {
        facingRight = !facingRight;

        Vector3 scale = spriteTransform.localScale;
        scale.x *= -1; // flip
        spriteTransform.localScale = scale;
    }   

    private void Shoot()
    {
        if (projectilePrefab == null || firePoint == null) return;
        var proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        proj.GetComponent<Projectile>().owner = ProjectileOwner.Player;
        Rigidbody rb = proj.GetComponent<Rigidbody>();
        Vector3 shootDir = facingRight ? Vector3.right : Vector3.left;

        // offset projectile to not spawn inside player
        proj.transform.position += shootDir * 0.25f;
        rb.velocity = shootDir * 10f;

        if (!facingRight)
        {
            Vector3 scale = proj.transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            proj.transform.localScale = scale;
        }
        else
        {
            Vector3 scale = proj.transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            proj.transform.localScale = scale;
        }
    }  




    void Update() {
        Vector2 input = moveAction.action.ReadValue<Vector2>();

        // walk/fly animation
        if (animator != null)
        {
        Vector2 moveInput = moveAction.action.ReadValue<Vector2>();
        animator.SetBool("isWalking", moveInput.x != 0);
        animator.SetBool("isFlying", !controller.isGrounded || isDashing);
        }

        if (Keyboard.current.leftCtrlKey.wasPressedThisFrame && Time.time - lastShootTime >= shootCooldown)
        {
            Shoot();
            lastShootTime = Time.time;
        }

        if (!isDashing && canDash && Input.GetKeyDown(KeyCode.LeftShift))
        {
            // dash in player direction
            dashDirection = facingRight ? Vector3.right : Vector3.left;
            StartCoroutine(Dash());
        }

        if (!isDashing) 
        {
            // check if player is on ground
            playerGrounded = controller.isGrounded;
            if (playerGrounded && playerVelocity.y < 0) {
                playerVelocity.y = -2f;
                jumpCount = 0;
                canDash = true;
            }

            // player input
            Vector3 move = new Vector3(input.x, 0, 0);
            move = Vector3.ClampMagnitude(move, 1f);

            if (move != Vector3.zero) {
                transform.forward = move;
            }

            if (jumpAction.action.triggered && jumpCount < maxJumps) { // player jumping
                playerVelocity.y = Mathf.Sqrt(jump * -2.0f * gravity);
                jumpCount++;

                if (audioSource && jumpSFX)
                    audioSource.PlayOneShot(jumpSFX);
            }

            playerVelocity.y += gravity * Time.deltaTime;

            // player movement
            Vector3 finalMove = (move * playerSpeed) + (playerVelocity.y * Vector3.up);
            controller.Move(finalMove * Time.deltaTime); 

            transform.rotation = Quaternion.identity; // always facing forward?
            Vector3 pos = transform.position;
            pos.z = 0f;
            transform.position = pos;

            if (move.x > 0 && !facingRight) // flip sprite when moving left/right
            {
                Flip();
            }
            else if (move.x < 0 && facingRight)
            {
                Flip();
            }
        }
    }
} 



