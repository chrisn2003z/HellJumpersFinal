using UnityEngine;
using System.Collections;
using TMPro;


public class Boss : MonoBehaviour
{
    public enum BossPhase { Phase1, Phase2, Phase3, Dead }
    public BossPhase currentPhase = BossPhase.Phase1;
    private BossPhase lastPhase = BossPhase.Phase1;

    private int lastIndex = -1;

    [Header("Health")]
    public int maxHealth = 75;
    private int currentHealth;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip teleportSFX;

    private Coroutine barrageRoutine;
    private Coroutine rainRoutine;
    private Coroutine teleportRoutine;

    [Header("References")]
    public Transform player;
    public Animator animator;
    public Transform firePoint;
    public Transform[] teleportPoints;
    public GameObject bossProjectile;
    public TextMeshProUGUI bossHPText;

    [Header("Attack Settings")]
    public float projectileSpeed = 10f;
    public int barrageCount = 4;
    public float barrageDelay = 0.15f;
    public int rainCount = 6;
    public float rainInterval = 0.4f;
    public float attackCooldown = 2.5f;
    private bool attacking = false;

    [SerializeField] private Transform spriteTransform; // test

    void Start()
    {
        currentHealth = maxHealth;
        UpdateBossHPUI();
        if (!player)
            player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        if (currentPhase == BossPhase.Dead) return;
        FacePlayer();
        UpdatePhase();
        if (!attacking) StartCoroutine(AttackRoutine());
    }

    private void UpdatePhase()
    {
        float hpPercent = (float)currentHealth / maxHealth;
        if (currentHealth <= 0)
        {
            Die();
        }
        else if (hpPercent <= 0.33f)
        {
            currentPhase = BossPhase.Phase3;
        }
        else if (hpPercent <= 0.66f)
        {
            currentPhase = BossPhase.Phase2;
        }
        else
        {
            currentPhase = BossPhase.Phase1;
        }

        if (currentPhase != lastPhase)
        {
            attacking = false;
            lastPhase = currentPhase;
        }
    }

    private void FacePlayer()
    {
        Vector3 scale = spriteTransform.localScale;

        if (player.position.x > transform.position.x)
            scale.x = -Mathf.Abs(scale.x); // face right
        else
            scale.x = Mathf.Abs(scale.x); // face left

        spriteTransform.localScale = scale;
    }

    private IEnumerator AttackRoutine()
    {
        attacking = true;
        if (barrageRoutine != null) StopCoroutine(barrageRoutine);
        if (rainRoutine != null) StopCoroutine(rainRoutine);
        if (teleportRoutine != null) StopCoroutine(teleportRoutine);

        switch (currentPhase)
        {
            case BossPhase.Phase1:
                barrageRoutine = StartCoroutine(BarrageLoop());
                teleportRoutine = StartCoroutine(TeleportLoop());
                break;

            case BossPhase.Phase2:
                barrageRoutine = StartCoroutine(BarrageLoop());
                rainRoutine = StartCoroutine(RainLoop());
                teleportRoutine = StartCoroutine(TeleportLoop());
                break;

            case BossPhase.Phase3:
                barrageRoutine = StartCoroutine(BarrageLoop());
                rainRoutine = StartCoroutine(RainLoop());
                teleportRoutine = StartCoroutine(TeleportLoop());
                break;
        }

        yield break;
    }

    private IEnumerator BarrageLoop()
    {
        while (currentPhase != BossPhase.Dead)
        {
            // burst of 3
            for (int i = 0; i < 3; i++)
            {
                ShootBarrageProjectile();
                yield return new WaitForSeconds(0.17f);  
            }
            // player attack window
            yield return new WaitForSeconds(2.5f); 
        }
    }

    private void ShootBarrageProjectile()
    {
        if (!player || !firePoint || !bossProjectile) return;

        Vector3 dir = (player.position - firePoint.position).normalized;
        dir.y = 0;

        GameObject proj = Instantiate(bossProjectile, firePoint.position, Quaternion.identity);
        proj.GetComponent<Projectile>().owner = ProjectileOwner.EnemyBarrage;
        proj.GetComponent<Rigidbody>().velocity = dir * projectileSpeed;
    }

    public GameObject bossRainProjectile;

    private IEnumerator RainLoop()
    {
        while (currentPhase != BossPhase.Dead)
        {
            float x = Random.Range(-8.75f, 13.75f);
            Vector3 pos = new Vector3(x, 7f, 0);

            GameObject proj = Instantiate(bossRainProjectile, pos, Quaternion.identity);
            proj.GetComponent<Projectile>().owner = ProjectileOwner.EnemyRain;

            Rigidbody rb = proj.GetComponent<Rigidbody>();
            if (rb) rb.velocity = Vector3.down * projectileSpeed;

            // change intensity based off phase
            float interval = currentPhase == BossPhase.Phase2 ? 0.5f : 0.3f;
            yield return new WaitForSeconds(interval);
        }
    }

    private IEnumerator TeleportLoop()
    {
        while (currentPhase != BossPhase.Dead)
        {
            yield return new WaitForSeconds(5f);
            yield return StartCoroutine(TeleportAttack());
        }
    }

    private IEnumerator TeleportAttack()
    {
        animator.SetTrigger("Cast");
        yield return new WaitForSeconds(0.2f);

        int newIndex;

        if (currentPhase == BossPhase.Phase3)
        {
            do
            {
                newIndex = Random.Range(0, teleportPoints.Length);
            }
            while (teleportPoints.Length > 1 && newIndex == lastIndex);
        }
        else
        {
            do
            {
                newIndex = Random.Range(0, 2); // bottom left and bottom right
            }
            while (newIndex == lastIndex);
        }

        lastIndex = newIndex;
        if (audioSource && teleportSFX)
            audioSource.PlayOneShot(teleportSFX);

        transform.position = teleportPoints[newIndex].position;
    }

    public void TakeDamage(int dmg)
    {
        if (currentPhase == BossPhase.Dead) return;

        currentHealth -= dmg;
        animator.SetTrigger("Hit");

        UpdateBossHPUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateBossHPUI()
    {
        if (bossHPText != null)
            bossHPText.text = "Boss HP: " + currentHealth;
    }

    private void Die()
    {
        currentPhase = BossPhase.Dead;
        StopAllCoroutines();
        animator.SetTrigger("Death");
        Destroy(gameObject, 3f);
    }
}
