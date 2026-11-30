using System.Collections;
using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Tilemaps;
using DG.Tweening;

public class Projectile : MonoBehaviour
{
    public float speed, bounceForce = 0.8f;
    [SerializeField]
    private int damage, bouncePower = 1;
    [SerializeField] private float lifeTime = 2, knockbackForce = 5.625f;
    private Vector2 target = new Vector2(), direction = new Vector2();
    [SerializeField] private float punchScaleDur = .125f;
    [SerializeField] private Vector3 punchScale = new Vector3(1.125f, 1.125f, 1);
    [SerializeField]private bool canHitSelf = false;
    private GameObject owner;
    private Rigidbody2D rb;
    private ParticleSystem ps;
    private SpriteRenderer sr;
    private Vector3 lastVelocity;
    private AudioManager audioManager;
    [SerializeField] private string hitSound = "Bullet", reflectSound = "Reflect";
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioManager = AudioManager.instance;
        ps = GetComponent<ParticleSystem>();
        sr = GetComponentInChildren<SpriteRenderer>();
    }
    private void OnDestroy()
    {
        if (owner != null)
        {
            Enemy enemy = owner.GetComponent<Enemy>();
            if (enemy)
            {
                if (enemy.projectilesInScene.Contains(this))
                {
                    enemy.projectilesInScene.Remove(this);
                }
            }
        }
    }
    // Start is called before the first frame update
    void Start()
    {
        //target = Vector2.up;
        direction = transform.up;
        rb.velocity = direction * speed;

        sr.transform.DOPunchScale(punchScale, .125f);
        switch (spellEffect)
        {
            case Spell.Wound:
                Destroy(this.gameObject, lifeTime);
                break;
            case Spell.Skewer:
                break;
            case Spell.Guardian:
                break;
            case Spell.Frog:
                break;
            case Spell.Freeze:
                break;
            case Spell.Explosion:
                break;
            default:
                break;
        }
    }
    private void Update()
    {
        if (GameEngine.hitStop <= 0 && !GameEngine.IsPaused)
            rb.velocity = direction * Mathf.Max(speed, 0);
        else
            rb.velocity = Vector3.zero;
    }
    public void ChangeTarget(Vector2 target, GameObject self)
    {
        this.direction = new Vector2(target.x - transform.position.x, target.y - transform.position.y);
        this.owner = self;
    }
    public void ChangeOwner(GameObject newOwner)
    {
        owner = newOwner;
    }
    public void ChangeDirection(Vector2 newDir)
    {
        direction = newDir;
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!canHitSelf && other.gameObject == owner)
            Physics2D.IgnoreCollision(other, GetComponent<Collider2D>(), true);
        IHittable hit = other.GetComponent<IHittable>();
        if (hit != null)
        {

            audioManager.PlaySound(hitSound);
            hit.Hit(damage, (int)spellEffect, bouncePower, direction, knockbackForce);
            if (spellEffect == Spell.Skewer)
            {
                Physics2D.IgnoreCollision(other, GetComponent<Collider2D>(), true);
            }
            else
            { EndLife(); }
        }

    }
    [Range(2,12)]
    [SerializeField]private int bulletEffect= 2, superBulletEffect=2, ultraBulletEffect=2;
    private void EndLife()
    {
        transform.DOComplete();
        transform.localScale = Vector3.one;
        //transform.DOScale(Vector3.one, 0);
        switch (bouncePower)
        {
            case 1:
                GameEngine.GlobalPrefab(bulletEffect, this.gameObject);
                break;
            case 2:
                GameEngine.GlobalPrefabProjectile(superBulletEffect, this.gameObject);
                break;
            case 3:
                GameEngine.GlobalPrefabProjectile(ultraBulletEffect, this.gameObject);
                break;
            default:
                GameEngine.GlobalPrefab(bulletEffect, this.gameObject);
                break;
        }
        if (owner != null)
        {
            Enemy enemy = owner.GetComponent<Enemy>();
            if (enemy)
            {
                if (enemy.projectilesInScene.Contains(this))
                {
                    enemy.projectilesInScene.Remove(this);
                }
            }
        }
        Destroy(gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject != owner)
        {
            Vector2 wallNormal = collision.GetContact(0).normal;
            Vector2 reflectedDirection = Vector2.Reflect(direction, wallNormal);
            direction = reflectedDirection.normalized;
            //Debug.Log(dir);
            audioManager.PlaySound(reflectSound);
            lifeTime -= 1;
            if (lifeTime <= 0)
            {
                EndLife();
            }
            rb.velocity = (direction * Mathf.Max(speed, 0f));
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle - 90f));
            bouncePower++;
            canHitSelf = true;
            BounceEffect();
        }
    }

    private void BounceEffect()
    {
        sr.transform.DOComplete();
        sr.transform.DOPunchScale(punchScale / 2, punchScaleDur);
        var emission = ps.emission;
        if (ps!=null)
        {
            emission.rateOverDistance = emission.rateOverDistance.constant + 2f;
        }
    }

    private enum Spell { Wound, Skewer, Guardian, Frog, Freeze, Explosion }
    [SerializeField]private Spell spellEffect;
    private void SpellEffect()
    {
        switch (spellEffect)
        {
            case Spell.Wound:
                break;
            case Spell.Skewer:
                break;
            case Spell.Guardian:
                break;
            case Spell.Frog:
                break;
            case Spell.Freeze:
                break;
            case Spell.Explosion:
                break;
            default:
                break;
        }
    }
}
