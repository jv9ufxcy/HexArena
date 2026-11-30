using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;


public class GameEngine : MonoBehaviour
{
    public class OnTickEventArgs : EventArgs
    {
        public int tick;
    }
    public static float hitStop;

    public static GameEngine gameEngine;
    [Header("Timer")]
    [SerializeField] private float remainingTime = 15f;
    private float elapsedTime = 0f;
    private bool countDown = false;
    [SerializeField] TextMeshPro timerText, scoreText;
    private Color timerColor;
    [Header("GameObjects")]
    public Player mainCharacter;

    public GameObject[] globalPrefabs;
    public List<GameObject> pickupCrateList = new List<GameObject>();
    public GameObject mobileHUD;

    [SerializeField] private GameObject pauseScreen;
    private static bool isPaused = false;
    public static bool IsPaused { get => isPaused; set => isPaused = value; }

    public Transform DamagePopup;
    public Spawner spawner;
    public TilemapManager tilemapManager;
    [SerializeField]private List<int> levels = new List<int>();
    private int levelIndex = 0, loopIndex = 0;
    private int tick;
    private float tickTimer;
    private const float tickTimerMax = 1f;
    public static event EventHandler<OnTickEventArgs> OnTick;
    private CinemachineShake cineShake;
    private AudioManager audioManager;
    // Use this for initialization
    void Awake ()
    {
        gameEngine = this;
    }
    private void Start()
    {
        mobileHUD.SetActive(Application.isMobilePlatform);
        audioManager=AudioManager.instance;
        cineShake = Camera.main.GetComponent<CinemachineShake>();
        timerColor = timerText.color;
        timerText.gameObject.SetActive(false);
        StartGame();
    }

    private void StartGame()
    {
        SetRemainingTime(60);
        IncrementNextLevel();
        audioManager.StartBGM();
        spawner.possibleSpawnPoints = new List<Vector3>(tilemapManager.monsterPositions);
        spawner.ActivateSpawner();
        PopulateLevel();
    }

    private void PopulateLevel()
    {
        foreach (Vector3 pos in tilemapManager.itemPositions)
        {
            GlobalPrefab(10, pos);
        }
        foreach (Vector3 pos in tilemapManager.pickupPositions)
        {
            GameObject nextPrefab = Instantiate(globalPrefabs[11], pos, Quaternion.identity);
            pickupCrateList.Add(nextPrefab);
        }
        int rand = UnityEngine.Random.Range(0, tilemapManager.playerPositions.Count);
        mainCharacter.StartInvul(5,60,Color.white);
        mainCharacter.transform.DOLocalMoveY(32,0);
        mainCharacter.transform.DOLocalMoveX(tilemapManager.playerPositions[rand].x,0);
        mainCharacter.transform.DOLocalMove(tilemapManager.playerPositions[rand], 1);
    }

    private void IncrementNextLevel()
    {
        tilemapManager.LoadLevel(levels[levelIndex]);
        levelIndex++;
        if (levelIndex >= levels.Count)
        {
            levelIndex = 0;
            loopIndex++;
        }
        scoreText.SetText(loopIndex.ToString() + "-" + levelIndex.ToString());
    }

    public void NextLevel(GameObject door)
    {
        StartCoroutine(NextLevelStart(door));
    }
    private IEnumerator NextLevelStart(GameObject door)
    {
        mainCharacter.DoHeal(1);
        PauseTimer();
        mainCharacter.DeSpell();
        mainCharacter.EndGuardians();
        mainCharacter.ApplyStun();
        mainCharacter.StartInvul(5f, 120f, Color.white);
        mainCharacter.transform.DOMoveY(32f, 1).SetDelay(0.5f);
        yield return new WaitForSeconds(1f);

        spawner.EndWaves();
        ResetPickups();
        Destroy(door);
        foreach (GameObject go in pickupCrateList) 
        {
            Destroy(go);
        }
        pickupCrateList.Clear();
        tilemapManager.ClearMap();
        IncrementNextLevel();
        yield return new WaitForSeconds(1f);

        PopulateLevel();
        spawner.possibleSpawnPoints = new List<Vector3>(tilemapManager.monsterPositions);
        spawner.RestartSpawner();
        SetRemainingTime(60);

    }
    public List<GameObject> pickupObj = new List<GameObject>();
    public void AddPickup(GameObject go, bool add)
    {
        if (add)
            pickupObj.Add(go);
        else
            pickupObj.Remove(go);
    }
    private void ResetPickups()
    {
        foreach (GameObject item in pickupObj)
        {
            item.SetActive(false);
            //Destroy(item);
        }
        pickupObj.Clear();
    }
    private void FailLevel()
    {
        spawner.EndWaves();
        mainCharacter.Death();
    }
    public void ShakeCamera(float _pow, float _time)
    {
        cineShake.ShakeCamera(_pow, _time);
    }
    public static void SetHitPause(float _pow)
    {
        if (_pow > hitStop)
        {
            hitStop = _pow;
        }
    }
    // Update is called once per frame
    private void Update()
    {
        if (hitStop <= 0 && !GameEngine.IsPaused)
        {
            if (countDown) CountdownTimer();
        }
    }
    public void PauseTimer()
    {
        countDown = false;
    }
    private void ElapsedTimer()
    {
        elapsedTime += Time.deltaTime;
        int minutes = Mathf.FloorToInt(elapsedTime / 60);
        int seconds = Mathf.FloorToInt(elapsedTime % 60);
        SetTimerText(minutes, seconds);
    }
    private void CountdownTimer()
    {
        if (remainingTime > 0)
            remainingTime -= Time.deltaTime;
        else if (remainingTime < 0)
        {
            remainingTime = 0;
            timerText.color = Color.red;
            Debug.Log("TIME OVER");
            FailLevel();
            countDown = false;
        }
        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        SetTimerText(minutes, seconds);
    }
    public void SetRemainingTime(float seconds)
    {
        timerText.gameObject.SetActive(true);
        timerText.color = timerColor;
        remainingTime = seconds;
        countDown = true;
    }
    public void AddTime(float seconds)
    {
        remainingTime += seconds;
    }
    private void SetTimerText(int minutes, int seconds)
    {
        timerText.SetText(string.Format("{0:00}:{1:00}", minutes, seconds));
    }

    void FixedUpdate()
    {
        if (!IsPaused)
        {
            if (hitStop > 0)
            {
                hitStop--;
            }
            else
            {
                tickTimer += Time.fixedDeltaTime;
                if (tickTimer >= tickTimerMax)
                {
                    tickTimer -= tickTimerMax;
                    tick++;
                    if (OnTick != null)
                    {
                        OnTick(this, new OnTickEventArgs { tick = tick });
                    }
                }
            }
        }
    }
    [Header("KeyDoor")]
    [SerializeField] private int keyCount;
    public void AddKey()
    {
        
        keyCount++;
        if (keyCount>=4)
        {
            SummonDoor();
            
            keyCount = 0;
        }
    }
    private void SummonDoor()
    {
        //int rand = UnityEngine.Random.Range(0, tilemapManager.doorPositions.Count);
        List<float> distances = new List<float>();
        foreach (Vector3 pos in tilemapManager.doorPositions)
        {
            float dist = Vector3.Distance(mainCharacter.transform.position, pos);
            distances.Add(dist);
        }
        distances.Sort();
        foreach (Vector3 pos in tilemapManager.doorPositions)
        {
            if (distances[tilemapManager.doorPositions.Count-1] == Vector3.Distance(mainCharacter.transform.position, pos))
            {
                GlobalPrefab(12, pos);
                SetHitPause(30f);
            }
        }
    }
    public void PauseGame()
    {
        if (IsPaused)
        {
            IsPaused = false;
        }
        else 
        {
            IsPaused = true;
        }
        pauseScreen.SetActive(IsPaused);
    }
    public static void GlobalPrefab(int _index, GameObject _parentObj)
    {
        GameObject nextPrefab = Instantiate(gameEngine.globalPrefabs[_index], _parentObj.transform.position, _parentObj.transform.rotation, _parentObj.transform);
        //nextPrefab.transform.localScale = _parentObj.transform.localScale;
        
        nextPrefab.transform.SetParent(null);
       
    }
    public static void GlobalPrefabProjectile(int _index, GameObject _parentObj)
    {
        GameObject nextPrefab = Instantiate(gameEngine.globalPrefabs[_index], _parentObj.transform.position, _parentObj.transform.rotation, _parentObj.transform);
        //nextPrefab.transform.localScale = _parentObj.transform.localScale;
        Projectile projectile = nextPrefab.GetComponentInChildren<Projectile>();
        if (projectile)
            projectile.ChangeOwner(_parentObj);
        nextPrefab.transform.SetParent(null);
       
    }
    public static void GlobalPrefab(int _index, Vector3 position)
    {
        GameObject nextPrefab = Instantiate(gameEngine.globalPrefabs[_index], position, Quaternion.identity);
        nextPrefab.transform.localScale = Vector3.one;
    }
}
