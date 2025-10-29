using UnityEngine;

public class Projectile : MonoBehaviour
{

    public float lifetime = 3f;
    public ProjectileOwner owner;
    public float rainSpeed = 6f;

    private Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        Destroy(gameObject, lifetime);

        if (owner == ProjectileOwner.EnemyRain && rb != null)
        {
            rb.velocity = Vector3.down * rainSpeed;
        }

        if (owner == ProjectileOwner.EnemyRain)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            scale.y = Mathf.Abs(scale.y);
            transform.localScale = scale;

            transform.rotation = Quaternion.Euler(0f, 0f, -90f);
        }

    }

    private void OnTriggerEnter(Collider other)
    {
        HandleCollision(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleCollision(collision.collider);
    }

    private void HandleCollision(Collider other)
    {
        if (owner == ProjectileOwner.Player)
        {
            if (other.CompareTag("Enemy"))
            {
                other.GetComponent<Goblin>()?.TakeDamage(1);
                other.GetComponent<Boss>()?.TakeDamage(1);
                Destroy(gameObject);
            }
        }

        if (owner == ProjectileOwner.EnemyBarrage || owner == ProjectileOwner.EnemyRain)
        {
            if (other.CompareTag("Player"))
            {
                other.GetComponent<Player>()?.PlayerDamage();
                Destroy(gameObject);
            }

            if (other.CompareTag("Environment"))
            {
                Destroy(gameObject);
            }
        }
    }
}