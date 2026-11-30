using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Playables;
using UnityEditor;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour,IHittable
{
    private Rigidbody2D rb;

    [SerializeField]private Transform player, playerTarget;

    [SerializeField] private SpriteRenderer spriteRend;
    [SerializeField] private Sprite defaultSprite, frozenSprite, frogSprite;
    [SerializeField] private Material defaultMat, flashMat;
    [SerializeField]
    private bool active = false;


    [Header("Health")]
    [SerializeField]
    private float maxHealth;
    private float health;
    private float lastPowerHit;
    [Header("Movement")]
    private Vector2 velocity = new Vector2();
    [SerializeField]
    private float speed, chargeSpeed = 7.5f;
    [SerializeField]
    private float stoppingDistance;
    [SerializeField]
    private float retreatDistance;

    [Header("Shooting")]
    [SerializeField]
    private GameObject projectileObject;
    public List<Projectile> projectilesInScene = new List<Projectile>();
    [SerializeField] private Transform projectileFirePoint;
    [SerializeField]
    private float startTimeBtwShots;
    private float shotTimer;

    [Header("Audio")]
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private string readyBark = "Ready", attackBark = "Attack", hurtBark = "Hurt", deathBark = "Death", frozenBark = "Frozen", frogBark = "Frog", ghostBark = "Ghost";

    private enum EnemyState { neutral, attacking, frozen, frog, stunned }
    [SerializeField] private EnemyState eState;
    private enum EnemyType { melee, swarmer, ranged, bomber, charger }
    [SerializeField] private EnemyType eType;
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.freezeRotation = true;

        spriteRend = GetComponentInChildren<SpriteRenderer>();
        SetMaxHealth();
    }
    private void OnEnable()
    {
        SetMaxHealth();
        spriteRend.color = Color.white;
        if (defaultMat != null)
            spriteRend.material = defaultMat;
        active = true;
        SpawnIntro();
    }

    private void SpawnIntro()
    {
        spriteRend.color = Color.clear;
        stunTimer = 1f;
        eState = EnemyState.stunned;
        spriteRend.DOColor(Color.white, .8f);
    }
    public Spawner parent;
    private void OnDisable()
    {
        if (parent != null)
            parent.RemoveEnemyFromList(gameObject);
    }
    private void SetMaxHealth()
    {
        health = maxHealth;
    }

    private void Start()
    {
        defaultSprite = spriteRend.sprite;
        defaultMat = spriteRend.material;
        shotTimer = startTimeBtwShots;
        audioManager = AudioManager.instance;
        Activate();
    }

    private void PlaySound(string sound)
    {
        if (sound!=null)
        {
            audioManager.PlaySound(sound);
        }
    }

    public void Activate()
    {
        this.player = GameEngine.gameEngine.mainCharacter.transform;
        this.playerTarget = GameEngine.gameEngine.mainCharacter.orbitTarget;
        active = true;
    }

    public void DoDamage(float damage)
    {
        if(active)
             health -= damage;
        
        PlaySound(hurtBark);
        
        spriteRend.transform.DOShakePosition(0.125f, 1, 7, 120);
        StartCoroutine(FlashWhiteDamage(5));
        GameEngine.SetHitPause(4*damage);
        
        stunTimer = .5f;
        eState = EnemyState.stunned;
    }

    public void Hit(int dam, int effect,int bounceLvl, Vector2 dir, float force)
    {
        //if (dam > 0)
        //{
            DeSpell();
            DoDamage(dam);
            velocity = CardinalDir(dir, 45) * force;
        //}
        SpellEffect(effect, bounceLvl);
        attackState = AttackingState.standby;
        //DamagePopup.Create(transform.position, dam, bounceLvl);
    }
    void SpellEffect(int effect,int level)
    {
        switch (effect)
        {
            case 0://Wound self damages instantly
                GameEngine.gameEngine.mainCharacter.DoHeal(1);
                break;
            case 1://Skewer damages on contact
                break;
            case 2://Guardians applies shield
                ApplyGuardians(level);
                break;
            case 3://Polymorph changes movement to grid based for 6 seconds or until damaged
                ApplyPolymorph();
                break;
            case 4://Freeze stops movement for 6 seconds or until damaged
                ApplyFrost();
                break;
            case 5://Explosion knockback
                break;
            case 6:
                break;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!active)
            return;

        if (GameEngine.hitStop <= 0 && !GameEngine.IsPaused)
        {
            CheckDeath();
            CooldownTimers();
            
            switch (eState)
            {
                case EnemyState.neutral:
                    spriteRend.transform.DOLocalRotate(Vector3.zero, 0);
                    Movement();
                    RotateWeapon();
                    UpdateAnimator();
                    break;
                case EnemyState.attacking:
                    switch (eType)
                    {
                        case EnemyType.melee:
                            MeleeAttack();
                            break;
                        case EnemyType.swarmer:
                            break;
                        case EnemyType.ranged:
                            FireBullet();
                            break;
                        case EnemyType.bomber:
                            MeleeAttack();
                            break;
                        case EnemyType.charger:
                            ChargeAttack();
                            break;
                        default:
                            break;
                    }
                    break;
                case EnemyState.frozen:
                    velocity = Vector2.zero;
                    break;
                case EnemyState.frog:
                    velocity = Vector2.zero;
                    break;
                case EnemyState.stunned:
                    
                    if (stunTimer > 0)
                    {
                        Vector2 scale = new Vector2(0.99f, 0.99f);
                        velocity.Scale(scale);
                        stunTimer -= Time.deltaTime;
                    }
                    else
                    {
                        velocity = Vector2.zero;
                        DeSpell();
                    }
                    break;
                default:
                    break;
            }
        }
    }
    private void FixedUpdate()
    {
        if (GameEngine.hitStop <= 0 && !GameEngine.IsPaused)
        {
            MoveVelocity();
        }
    }
    private void CooldownTimers()
    {
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }
        if (shotTimer > 0)
        {
            shotTimer -= Time.deltaTime;
        }
        if (guardianTimer > 0)
        {
            guardianTimer -= Time.deltaTime;
        }
        else
        {
            if (guardiansCreated.Count > 0)
            {
                foreach (GameObject satellite in guardiansCreated)
                {
                    Destroy(satellite);
                }
                guardiansCreated.Clear();
            }
        }
    }
    [SerializeField] private float shakeDuration = 0.1f, shakeStrength = 0.5f;
    [SerializeField] private int blinkDuration = 1, hitFreezeFrames = 2;
    private void CheckDeath()
    {
        if (health <= 0)
        {
            DeSpell();
            if (guardiansCreated.Count > 0)
            {
                foreach (GameObject satellite in guardiansCreated)
                {
                    Destroy(satellite);
                }
                guardiansCreated.Clear();
            }
            PlaySound(deathBark);
            velocity.Scale(Vector2.zero);
            eState=EnemyState.neutral;
            shotTimer = startTimeBtwShots;
            StartCoroutine(EnemyDeath(shakeDuration, shakeStrength, blinkDuration, hitFreezeFrames));
        }
    }
    public IEnumerator EnemyDeath(float shakeDur, float shakeStr, int blinkDur, int hitFreezeFrames)
    {
        active = false;
        int hitPause = hitFreezeFrames;
        float waitFramesToSeconds = hitPause / 60;//over 60 frames
        GameEngine.SetHitPause(hitPause);
        velocity.Scale(Vector2.one);
        if (eType == EnemyType.bomber)
        {
            velocity = Vector2.zero;
        }
        if (projectilesInScene.Count>0)
        {
            foreach (Projectile item in projectilesInScene)
            {
                if (item.gameObject!=null)
                {
                    Destroy(item.gameObject);
                }
            }
        }
        projectilesInScene.Clear();
        yield return new WaitForSeconds(waitFramesToSeconds / 2);//start shaking halfway into
        ShakeSprite(shakeDur, shakeStr, 10, 90);
        StartCoroutine(BlinkColor(blinkDur));//blink for 5 frames
        yield return new WaitForSeconds(shakeDur);
        //explode now
        ScreenShake(1.5f, .25f);
        GameEngine.GlobalPrefab(0, this.gameObject);
        HealthChance();
        if (eType == EnemyType.bomber)
        {
            GameObject hit = Instantiate(projectileObject, Round2HalfPoint(transform.position) + (Vector3)CardinalDir(direction.normalized, 45), projectileFirePoint.rotation);
        }
        gameObject.SetActive(false);
    }
    public void DeSpawn()
    {
        StartCoroutine(Kill());
    }
    private IEnumerator Kill()
    {
        DeSpell();
        yield return new WaitForEndOfFrame();
        gameObject.SetActive(false);
    }
    int baseHPDropChance = 1;
    private void HealthChance()
    {
        Player playerChar = GameEngine.gameEngine.mainCharacter;
        float healthOverMax = playerChar.MaxHealth / Mathf.Clamp(playerChar.CurHealth, baseHPDropChance, playerChar.MaxHealth);
        int dropRate = Mathf.RoundToInt(baseHPDropChance * healthOverMax);
        int randomChance = UnityEngine.Random.Range(0,100);
        //Debug.Log("DropRate: "+dropRate+ "RandomChance: "+randomChance);
        if (randomChance<=dropRate)
        {
            GameEngine.GlobalPrefab(6, this.gameObject);
        }
    }
    [SerializeField] private int invulFlickerRate = 4;
    private IEnumerator BlinkColor(int intervalsOfFive)
    {
        for (int b = 0; b < intervalsOfFive; b++)
        {
            spriteRend.color = Color.magenta;
            for (int i = 0; i < invulFlickerRate; i++)
            {
                yield return new WaitForFixedUpdate();
            }
            spriteRend.color = Color.white;
            for (int i = 0; i < invulFlickerRate; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }
    }
    private void ShakeSprite(float dur, float str, int vib, float rand)
    {
        spriteRend.transform.DOShakePosition(dur, str, vib, rand, false, true);
    }

    private enum AttackingState { standby,attack, recover,}
    [SerializeField]private AttackingState attackState;
    [SerializeField] private int numOfAttacks = 1, curAtkNum=0;
    [SerializeField] private float attackAngle = 90f;
    private void MeleeAttack()
    {
        switch (attackState)
        {
            case AttackingState.standby:
                //anticipation Pose
                AnticipationFlash();
                //Get Actual player DIR
                GetDirectionOfPlayer();
                //Attack Startup
                curAtkNum = 0;
                shotTimer = startTimeBtwShots;
                attackState = AttackingState.attack;
                break;
            case AttackingState.attack:
                if (curAtkNum < numOfAttacks)
                {
                    if (shotTimer <= 0)
                    {
                        //punchy forward
                        AttackAnim();
                        //spawn hitbox
                        GameObject hit = Instantiate(projectileObject, transform.position + (Vector3)CardinalDir(direction.normalized,attackAngle), projectileFirePoint.rotation);
                        Projectile hitProj = hit.GetComponent<Projectile>();
                        //projectilesInScene.Add(hitProj);
                        if (hitProj!=null)
                        {
                            hitProj.ChangeDirection(CardinalDir(direction, attackAngle));
                            hitProj.ChangeOwner(this.gameObject);
                        }
                        //bulletFX
                        Vector3 punchScale = new Vector3(1.125f, 1.125f, 1);
                        //hit.transform.DOPunchScale(punchScale, .125f);
                        curAtkNum++;
                        GetDirectionOfPlayer();
                        shotTimer = startTimeBtwShots;
                    }
                }
                else
                { 
                    //cooldown
                    cooldownTimer = actionCooldown;
                    attackState = AttackingState.recover;
                }
                break;
            case AttackingState.recover:
                if (cooldownTimer <= 0)
                {
                    eState = EnemyState.neutral;
                    attackState = AttackingState.standby;
                }
                break;
            default:
                break;
        }
    }

    private void GetDirectionOfPlayer()
    {
        Vector2 target = Round2HalfPoint(player.transform.position);
        Vector3 position = Round2HalfPoint(transform.position);
        direction = new Vector2(target.x - position.x, target.y - position.y).normalized;
    }

    private void ChargeAttack()
    {
        switch (attackState)
        {
            case AttackingState.standby:
                //anticipation Pose
                AnticipationFlash();
                //Get Actual player DIR
                GetDirectionOfPlayer();
                curAtkNum = 0;
                shotTimer = startTimeBtwShots;
                attackState = AttackingState.attack;
                break;
            case AttackingState.attack:
                if (curAtkNum < numOfAttacks)
                {
                    if (shotTimer <= 0)
                    {
                        //punchy forward
                        AttackAnim();
                        velocity = CardinalDir(direction, attackAngle) * chargeSpeed;
                        //spawn hitbox
                        GameObject hit = Instantiate(projectileObject, Round2HalfPoint(transform.position) + (Vector3)direction.normalized, projectileFirePoint.rotation, this.transform);
                        Projectile hitProj = hit.GetComponent<Projectile>();
                        hitProj.ChangeDirection(direction);
                        hitProj.ChangeOwner(this.gameObject);
                        //projectilesInScene.Add(hitProj);
                        //bulletFX
                        Vector3 punchScale = new Vector3(1.125f, 1.125f, 1);
                        //hit.transform.DOPunchScale(punchScale, .125f);
                        curAtkNum++;
                        GetDirectionOfPlayer();
                        shotTimer = startTimeBtwShots;
                    }
                }
                else
                {
                    //cooldown
                    cooldownTimer = actionCooldown;
                    attackState = AttackingState.recover;
                }
                break;
            case AttackingState.recover:
                if (cooldownTimer <= 0)
                {
                    velocity = Vector2.zero;
                    eState = EnemyState.neutral;
                    attackState = AttackingState.standby;
                }
                break;
            default:
                break;
        }
    }

    private void AttackAnim()
    {
        Vector3 punchPos = new Vector3(1, 0, 0);
        spriteRend.transform.DOPunchPosition(direction, .125f);
        PlaySound(attackBark);
    }

    private void AnticipationFlash()
    {
        Transform spriteTransform = spriteRend.transform;
        Vector3 punchScaleStandby = new Vector3(0, .5f, 0);
        spriteTransform.DOPunchPosition(punchScaleStandby, startTimeBtwShots / 2, 6, .25f);

        PlaySound(readyBark);
        StartCoroutine(FlashWhiteDamage(5));
    }

    private void RotateWeapon()
    {
        Vector2 lookAxis = new Vector2();
        lookAxis = new Vector2(Mathf.Sin(direction.x), Mathf.Sin(direction.y));
        float angle = Mathf.Atan2(lookAxis.y, lookAxis.x) * Mathf.Rad2Deg;
        Quaternion newRot = Quaternion.Euler(0, 0, angle - 90f);
        projectileFirePoint.rotation = Quaternion.Slerp(transform.rotation, newRot, 1);
    }
    Vector2 direction = new Vector2();
    private float cooldownTimer;
    [SerializeField]private float actionCooldown = 3;
    [SerializeField] private float movementAngle = 45f;
    private void Movement()
    {
        float distanceFromPlayer = Vector2.Distance(Round2HalfPoint(playerTarget.position), Round2HalfPoint(transform.position));

        if (distanceFromPlayer > stoppingDistance)//follow Player
        {
            Vector2 target = Round2HalfPoint(playerTarget.transform.position);
            Vector3 position = Round2HalfPoint(transform.position);
            direction = new Vector2(target.x - position.x, target.y - position.y).normalized;
            velocity = CardinalDir(direction, movementAngle) * speed;
        }
        else//attack
        { 
            velocity = Vector2.zero;
            eState = EnemyState.attacking;
        }
    }
    private void MoveVelocity()
    {
        rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
        velocity.Scale(Vector3.one);
    }
    private void FireBullet()
    {
        cooldownTimer = actionCooldown;
        if (projectileObject != null)
        {
            if (shotTimer <= 0)
            {
                GameObject hit = Instantiate(projectileObject, Round2HalfPoint(projectileFirePoint.position), Quaternion.identity);
                Projectile hitProj = hit.GetComponent<Projectile>();
                hitProj.ChangeTarget(Round2HalfPoint(player.position), gameObject);
                projectilesInScene.Add(hitProj);
                
                PlaySound(attackBark);
                shotTimer = startTimeBtwShots;
                ScreenShake(.5f, .25f);
            }
        }
    }

    [Header("Effects")]
    [SerializeField] private float aniMoveSpeed, yAmp = 0.1f, yFrq = 24f;
    void UpdateAnimator()
    {
        var direction = Mathf.Sign(player.transform.position.x-transform.position.x);
        spriteRend.transform.localScale = new Vector3(direction, 1f, 1f);

        Vector2 latSpeed = velocity;
        aniMoveSpeed = Vector3.SqrMagnitude(latSpeed);
        if (aniMoveSpeed > 0)
        {
            float yPos = Mathf.Sin(Time.time * yFrq) * yAmp;
            spriteRend.gameObject.transform.localPosition = new Vector3(0, yPos, 0);//bounce sprite
        }
        else
            spriteRend.gameObject.transform.localPosition = Vector3.zero;
    }
    //public int numOfGuardians = 1;
    private float guardianTimer,stunTimer;
    [SerializeField] private GameObject[] magicObjects;
    private List<GameObject> guardiansCreated = new List<GameObject>();
    void ApplyGuardians(int numOfGuardians)
    {
        PlaySound(ghostBark);
        guardianTimer = 6;
        for (int i = 0; i < numOfGuardians; i++)
        {
            GameObject guardianInstance = Instantiate(magicObjects[0], transform.position, Quaternion.identity);
            GuardianSatellite guardian = guardianInstance.GetComponent<GuardianSatellite>();
            guardian.SetStartingAngle(i, numOfGuardians);//tell it which angle to start at
            guardian.SetQueen(this.gameObject);//tell it which obj to follow
            //guardian.queen = this.gameObject;
            guardiansCreated.Add(guardianInstance);
        }
    }
    void ApplyPolymorph()
    {
        stunTimer = 6;
        eState = EnemyState.frog;
        spriteRend.sprite = frogSprite;
        PlaySound(frogBark);
    }
    void ApplyFrost()
    {
        stunTimer = 6;
        eState = EnemyState.frozen;
        spriteRend.sprite = frozenSprite;
        PlaySound(frozenBark);
    }
    void DeSpell()
    {
        stunTimer = 0;
        spriteRend.sprite = defaultSprite;
        eState = EnemyState.neutral;
    }
    private IEnumerator FlashWhiteDamage(float hitFlash)
    {
        spriteRend.material = defaultMat;
        spriteRend.material = flashMat;
        for (int i = 0; i < hitFlash; i++)
        {
            yield return new WaitForFixedUpdate();
        }
        spriteRend.material = defaultMat;
    }
    void ScreenShake(float amp, float time)
    {
        GameEngine.gameEngine.ShakeCamera(amp, time);
    }
    float[] rotations;
    private void FireBulletWave(float bulletResource, float numberOfBullets, float speed, float velocityX, float velocityY, float minRot, float maxRot, float isRandom)
    {
        rotations = new float[(int)numberOfBullets];
        Vector2 velocity = new Vector2(velocityX, velocityY);

        if (numberOfBullets > 1)
        {
            if (isRandom != 0)
                RandomRotations((int)numberOfBullets, minRot, maxRot);
            else
                DistributedRotations((int)numberOfBullets, minRot, maxRot);
        }
        else
        {
            for (int i = 0; i < numberOfBullets; i++)
            {
                rotations[i] = minRot;
            }
        }
        SpawnBullets((int)bulletResource, (int)numberOfBullets, speed, velocity);
    }
    private void FireArrow(float bulletResource, float numberOfBullets, float speed)
    {
        var other = GameEngine.gameEngine.mainCharacter.transform;
        Vector3 dir = Round2HalfPoint(other.transform.position - transform.position);
        dir = other.transform.InverseTransformDirection(dir);
        float angle = Mathf.Round(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        //minRot = hitbox.transform.parent.transform.localEulerAngles.z-minRot;
        //maxRot = hitbox.transform.parent.transform.localEulerAngles.z+maxRot;
        FireBulletWave(bulletResource, numberOfBullets, speed, 0, -1, 90 + angle, 90 - angle, 0);
    }
    // Select a random rotation from min to max for each bullet
    public float[] RandomRotations(int numberOfBullets, float minRotation, float maxRotation)
    {
        for (int i = 0; i < numberOfBullets; i++)
        {
            rotations[i] = UnityEngine.Random.Range(minRotation, maxRotation);
        }
        return rotations;

    }

    // This will set random rotations evenly distributed between the min and max Rotation.
    public float[] DistributedRotations(int numberOfBullets, float minRotation, float maxRotation)
    {
        for (int i = 0; i < numberOfBullets; i++)
        {
            var fraction = (float)i / ((float)numberOfBullets - 1);
            var difference = maxRotation - minRotation;
            var fractionOfDifference = fraction * difference;
            rotations[i] = fractionOfDifference + minRotation; // We add minRotation to undo Difference
        }
        //foreach (var r in rotations) print(r);
        return rotations;
    }
    public GameObject[] SpawnBullets(int bulletResource, int numberOfBullets, float bulletSpeed, Vector2 bulletVelocity)
    {
        // Spawn Bullets
        GameObject[] spawnedBullets = new GameObject[numberOfBullets];
        for (int i = 0; i < numberOfBullets; i++)
        {
            spawnedBullets[i] = Instantiate(magicObjects[bulletResource], Round2HalfPoint(transform.position), Quaternion.identity);

            var b = spawnedBullets[i].GetComponent<Bullet>();
            b.rotation = rotations[i];
            b.speed = bulletSpeed;
            b.velocity = bulletVelocity;
            b.owner = this.gameObject;
        }
        return spawnedBullets;
    }
    public static Vector2 CardinalDir(Vector2 vector, float radian)
    {
        float angle = Mathf.Atan2(vector.y, vector.x);
        float hypotenuse = Mathf.Sqrt(vector.x * vector.x) + (vector.y * vector.y);
        float rad = Mathf.Deg2Rad * radian;//45 = 8 angles, 90 = 4 angles
        float snap = Mathf.Round(angle / rad) * rad;
        //int octant = Mathf.RoundToInt(45 * angle / (2 * Mathf.PI) + 45) % 45;
        Vector2 snappedVector = new Vector2(Mathf.Cos(snap) * hypotenuse, Mathf.Sin(snap) * hypotenuse);
        return snappedVector;
    }
    public static Vector3 Round2HalfPoint(Vector3 vector)
    {
        float x = Mathf.Round(vector.x * 2) / 2;
        float y = Mathf.Round(vector.y * 2) / 2;
        float z = Mathf.Round(vector.z * 2) / 2;
        return new Vector3(x, y, z);
    }
}
