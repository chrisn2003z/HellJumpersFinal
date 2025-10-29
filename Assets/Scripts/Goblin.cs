using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Goblin : MonoBehaviour
{

    private void MeleeAttack() // attacks player at given distance
    {
        animator.SetTrigger("Attack");

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance <= meleeRange)
        {
            player.GetComponent<Player>().PlayerDamage(1);
        }
    }

    public void ShootProjectile() // unused
    {
        if (projectilePrefab != null && firePoint != null)
        {
            GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            Vector3 direction = (player.position - firePoint.position).normalized;
            proj.GetComponent<Rigidbody2D>().velocity = direction * 5f;
        }
    }

    public void TakeDamage(int damage = 1) // takes 1 damage per hit and dies when 0 health
    {
        if (currentState == GoblinState.Dead) return;

        currentHealth -= damage;
        if (currentState != GoblinState.Attacking && currentState != GoblinState.Dead)
        {
            animator.SetTrigger("Hit");
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die() // goblin death animation + removed
    {
        currentState = GoblinState.Dead;
        animator.SetTrigger("Death");
        rb.velocity = Vector2.zero;
        Destroy(gameObject, 1.5f);
    }

    public enum GoblinState
    {
    Idle,
    Chasing,
    Attacking,
    Dead
    }

    [Header("General Settings")]
    public int maxHealth = 3;
    private int currentHealth;
    public GoblinState currentState = GoblinState.Idle; // set default state to idle

    [Header("Detection & Attack")]
    public float detectionRange = 8f;       // distance to start chasing
    public float meleeRange = 3f;           // distance for melee attack
    public float attackCooldown = 0.5f;       // time between attacks
    private float lastAttackTime;

    [Header("Movement")]
    public float moveSpeed = 15f;
    private Rigidbody rb;
    private Vector2 moveDirection;

    [Header("Projectile")]
    public GameObject projectilePrefab;
    public Transform firePoint;

    [Header("Player Reference")]
    public Transform player;

    [Header("Animation")]
    public Animator animator; 


    void Start()
    {
        rb = GetComponent<Rigidbody>();
        currentHealth = maxHealth;
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        if (currentState == GoblinState.Dead) return;

        float distance = Vector3.Distance(transform.position, player.position);

        switch (currentState)
        {
            case GoblinState.Idle:
                if (distance <= detectionRange)
                {
                    currentState = GoblinState.Chasing;
                    animator.SetBool("isRunning", true);
                }
                break;

            case GoblinState.Chasing:
                if (distance <= meleeRange)
                {
                    currentState = GoblinState.Attacking;
                    animator.SetBool("isRunning", false);
                }
                else
                {
                    Vector3 direction = (player.position - transform.position).normalized;
                    direction.y = 0; // dont fly away
                    rb.MovePosition(transform.position + direction * moveSpeed * Time.deltaTime);

                    // flip the sprite
                    if (direction.x > 0)
                        transform.localScale = new Vector3(1, 1, 1);
                    else
                        transform.localScale = new Vector3(-1, 1, 1);
                }
                break;

            case GoblinState.Attacking:
                if (distance > meleeRange)
                {
                    currentState = GoblinState.Chasing;
                    animator.SetBool("isRunning", true);
                }
                else if (Time.time - lastAttackTime >= attackCooldown)
                {
                    animator.SetTrigger("Attack");
                    lastAttackTime = Time.time;
                }
                break;
        }
    }
}

