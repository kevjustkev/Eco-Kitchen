using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Daftar semua efek suara di game. Panggil dari script mana pun: AudioManager.Play(Sfx.Coin);</summary>
public enum Sfx
{
    // UI
    Click, Hover, Notification,
    // potong
    Chop, CutPerfect, CutGood, CutBad,
    // racik
    DropIngredient, Pour, SaladDone,
    // kebun & kompos
    Plant, Compost, Water, Harvest, Uproot,
    // pelanggan & uang
    CustomerArrive, OrderSuccess, OrderFail, Coin,
    // hari & progres
    ShopOpen, DayEnd, Upgrade, Win, Lose,
    // player
    Footstep
}

/// <summary>
/// Pengatur semua suara (musik + efek). Buat satu objek "AudioManager" dengan script ini,
/// jadikan prefab, lalu taruh di scene MainMenu dan MainGame (duplikat otomatis dihapus, musik tidak putus).
/// Banyak suara berbunyi otomatis tanpa mengubah script lain (uang bertambah, pelanggan datang, toko buka, dll.).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [System.Serializable]
    public class SfxEntry
    {
        [HideInInspector] public string name;
        public Sfx type;
        [Tooltip("Boleh lebih dari satu: dipilih acak tiap kali berbunyi supaya tidak monoton")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.3f)] public float pitchRandom = 0.05f;
    }

    [Header("Musik")]
    public AudioClip menuMusic;
    public AudioClip gameMusic;
    [Tooltip("Scene yang namanya mengandung kata ini memakai Menu Music")]
    public string menuSceneKeyword = "Menu";
    public float musicFadeTime = 1f;

    [Header("Volume (tersimpan otomatis)")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Header("Efek suara (drag file audio ke Clips)")]
    public List<SfxEntry> sounds = new List<SfxEntry>();

    [Header("Suara otomatis")]
    public bool autoUiClick = true;
    public bool autoCoin = true;
    public bool autoReputation = true;      // naik = OrderSuccess, turun = OrderFail
    public bool autoCustomerArrive = true;
    public bool autoShopOpenClose = true;   // buka = ShopOpen, tutup = DayEnd
    public bool autoUpgrade = true;
    public bool autoFootsteps = true;
    public float walkStepInterval = 0.45f;
    public float runStepInterval = 0.3f;

    private AudioSource musicA, musicB, sfx, loop;
    private bool musicOnA = true;
    private float fadeT = 1f;
    private readonly Dictionary<Sfx, SfxEntry> map = new Dictionary<Sfx, SfxEntry>();

    // pemantau otomatis
    private int lastMoney = int.MinValue, lastRep = int.MinValue, lastCustomers = -1, lastGardenLevel = -1;
    private bool lastShopOpen, shopKnown;
    private float customerCheck, stepTimer;
    private PlayerMovement player;

    // ------------------------------------------------------------------ API statis

    public static void Play(Sfx type) { if (Instance != null) Instance.PlaySfx(type); }
    public static void PlayLoop(Sfx type) { if (Instance != null) Instance.StartLoop(type); }
    public static void StopLoop() { if (Instance != null && Instance.loop != null) Instance.loop.Stop(); }

    public void SetMasterVolume(float v) { masterVolume = v; SaveVolumes(); }
    public void SetMusicVolume(float v) { musicVolume = v; SaveVolumes(); }
    public void SetSfxVolume(float v) { sfxVolume = v; SaveVolumes(); }

    // ------------------------------------------------------------------ setup

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicA = NewSource(true); musicB = NewSource(true);
        sfx = NewSource(false);
        loop = NewSource(true);

        masterVolume = PlayerPrefs.GetFloat("vol_master", masterVolume);
        musicVolume = PlayerPrefs.GetFloat("vol_music", musicVolume);
        sfxVolume = PlayerPrefs.GetFloat("vol_sfx", sfxVolume);

        FillList();
        map.Clear();
        foreach (var e in sounds) map[e.type] = e;

        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private AudioSource NewSource(bool looping)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = looping; s.spatialBlend = 0f;
        return s;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool isMenu = scene.name.ToLower().Contains(menuSceneKeyword.ToLower());
        PlayMusic(isMenu ? menuMusic : gameMusic);
        // reset pemantau supaya tidak berbunyi saat scene baru dimulai
        lastMoney = lastRep = int.MinValue; lastCustomers = -1; lastGardenLevel = -1; shopKnown = false;
        player = null;
    }

    // ------------------------------------------------------------------ musik

    public void PlayMusic(AudioClip clip)
    {
        AudioSource current = musicOnA ? musicA : musicB;
        if (current.clip == clip && current.isPlaying) return;
        AudioSource next = musicOnA ? musicB : musicA;
        next.clip = clip;
        next.volume = 0f;
        if (clip != null) next.Play();
        musicOnA = !musicOnA;
        fadeT = 0f;
    }

    // ------------------------------------------------------------------ efek

    public void PlaySfx(Sfx type)
    {
        if (!map.TryGetValue(type, out var e) || e.clips == null || e.clips.Length == 0) return;
        AudioClip clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;
        sfx.pitch = 1f + Random.Range(-e.pitchRandom, e.pitchRandom);
        sfx.PlayOneShot(clip, e.volume * sfxVolume * masterVolume);
    }

    private void StartLoop(Sfx type)
    {
        if (!map.TryGetValue(type, out var e) || e.clips == null || e.clips.Length == 0 || e.clips[0] == null) return;
        if (loop.isPlaying && loop.clip == e.clips[0]) return;
        loop.clip = e.clips[0];
        loop.volume = e.volume * sfxVolume * masterVolume;
        loop.Play();
    }

    // ------------------------------------------------------------------ update

    void Update()
    {
        // fade musik
        fadeT = Mathf.Min(1f, fadeT + Time.unscaledDeltaTime / Mathf.Max(0.01f, musicFadeTime));
        float target = musicVolume * masterVolume;
        (musicOnA ? musicA : musicB).volume = target * fadeT;
        AudioSource old = musicOnA ? musicB : musicA;
        old.volume = target * (1f - fadeT);
        if (fadeT >= 1f && old.isPlaying) old.Stop();

        if (autoUiClick) CheckUiClick();
        WatchGame();
    }

    private void CheckUiClick()
    {
        if (!Input.GetMouseButtonDown(0) || EventSystem.current == null) return;
        var data = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        if (results.Count == 0) return;
        var sel = results[0].gameObject.GetComponentInParent<Selectable>();
        if (sel != null && sel.interactable) PlaySfx(Sfx.Click);
    }

    private void WatchGame()
    {
        var eco = EconomyManager.Instance;
        if (eco != null)
        {
            if (autoCoin && lastMoney != int.MinValue && eco.Money > lastMoney) PlaySfx(Sfx.Coin);
            if (autoReputation && lastRep != int.MinValue)
            {
                if (eco.Reputation > lastRep) PlaySfx(Sfx.OrderSuccess);
                else if (eco.Reputation < lastRep) PlaySfx(Sfx.OrderFail);
            }
            lastMoney = eco.Money;
            lastRep = eco.Reputation;
        }

        var day = DayManager.Instance;
        if (day != null && autoShopOpenClose)
        {
            bool open = day.IsShopOpen;
            if (shopKnown && open != lastShopOpen) PlaySfx(open ? Sfx.ShopOpen : Sfx.DayEnd);
            lastShopOpen = open; shopKnown = true;
        }

        var garden = GardenManager.Instance;
        if (garden != null && autoUpgrade)
        {
            if (lastGardenLevel >= 0 && garden.Level > lastGardenLevel) PlaySfx(Sfx.Upgrade);
            lastGardenLevel = garden.Level;
        }

        if (autoCustomerArrive)
        {
            customerCheck -= Time.unscaledDeltaTime;
            if (customerCheck <= 0f)
            {
                customerCheck = 0.5f;
                int n = FindObjectsByType<Customer>(FindObjectsSortMode.None).Length;
                if (lastCustomers >= 0 && n > lastCustomers) PlaySfx(Sfx.CustomerArrive);
                lastCustomers = n;
            }
        }

        if (autoFootsteps)
        {
            if (player == null) player = FindFirstObjectByType<PlayerMovement>();
            if (player != null && player.CurrentSpeed > 0.3f && !UIState.IsUIOpen)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    PlaySfx(Sfx.Footstep);
                    stepTimer = player.IsRunning ? runStepInterval : walkStepInterval;
                }
            }
            else stepTimer = 0.05f;
        }
    }

    // ------------------------------------------------------------------ bantuan

    private void SaveVolumes()
    {
        PlayerPrefs.SetFloat("vol_master", masterVolume);
        PlayerPrefs.SetFloat("vol_music", musicVolume);
        PlayerPrefs.SetFloat("vol_sfx", sfxVolume);
        PlayerPrefs.Save();
    }

    /// <summary>Memastikan semua jenis Sfx ada di daftar Inspector.</summary>
    private void FillList()
    {
        foreach (Sfx t in System.Enum.GetValues(typeof(Sfx)))
            if (!sounds.Exists(e => e.type == t)) sounds.Add(new SfxEntry { type = t });
        sounds.Sort((a, b) => a.type.CompareTo(b.type));
        foreach (var e in sounds) e.name = e.type.ToString();
    }

    void OnValidate() => FillList();
    void Reset() => FillList();
}
