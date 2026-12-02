using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Main menu dari video. Video diputar berulang memenuhi layar, dan tombol PLAY yang ada DI DALAM video
/// dibuat bisa diklik (area tak terlihat yang menempel di posisi tombol pada video).
/// Pasang di objek kosong di scene MainMenu, isi Video Clip, lalu tekan Play.
/// </summary>
public class MainMenuVideo : MonoBehaviour
{
    [Header("Video")]
    public VideoClip videoClip;
    [Tooltip("Ukuran asli video (untuk menjaga perbandingan layar)")]
    public Vector2 videoSize = new Vector2(1920f, 1080f);

    [Header("Area tombol PLAY di video (0-1, dari kiri-bawah)")]
    public Vector2 playMin = new Vector2(0.375f, 0.125f);
    public Vector2 playMax = new Vector2(0.622f, 0.275f);
    [Tooltip("Centang untuk melihat kotak area klik (untuk menyetel posisi)")]
    public bool showClickArea = false;

    [Header("Pindah scene")]
    [Tooltip("Nama scene game (harus ada di File > Build Profiles > Scene List)")]
    public string gameSceneName = "MainGame";
    public float fadeDuration = 0.6f;

    [Header("Efek (opsional)")]
    [Tooltip("Gambar sorotan saat mouse di atas tombol (mis. glow dari Canva, PNG transparan)")]
    public Sprite hoverSprite;
    [Range(1f, 1.2f)] public float hoverScale = 1.06f;
    public AudioClip hoverSound;
    public AudioClip clickSound;
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] public float musicVolume = 0.6f;

    private VideoPlayer player;
    private RenderTexture rt;
    private RawImage videoImage;
    private Image fade, hoverImage;
    private RectTransform videoRect;
    private AudioSource sfx, music;
    private bool loading;
    private bool hovering;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        BuildUI();
        SetupVideo();
        SetupAudio();
        StartCoroutine(Fade(1f, 0f));
    }

    void Update()
    {
        if (loading) return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) OnPlay();

        // sorotan muncul & membesar halus saat mouse di atas tombol
        float target = hovering ? hoverScale : 1f;
        if (hoverImage != null)
        {
            var c = hoverImage.color;
            c.a = Mathf.MoveTowards(c.a, hovering ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            hoverImage.color = c;
            hoverImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(hoverImage.rectTransform.localScale.x, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        }
    }

    // ------------------------------------------------------------------ UI

    private void BuildUI()
    {
        var canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = videoSize;
        scaler.matchWidthOrHeight = 0.5f;

        // latar hitam (terlihat sebelum video siap)
        var bg = NewImage("Background", canvasGo.transform, Color.black);
        Stretch(bg.rectTransform);

        // video: selalu memenuhi layar, perbandingan tetap 16:9 (sisi berlebih terpotong)
        var vGo = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        vGo.transform.SetParent(canvasGo.transform, false);
        videoImage = vGo.GetComponent<RawImage>();
        videoImage.raycastTarget = false;
        videoRect = (RectTransform)vGo.transform;
        videoRect.anchorMin = videoRect.anchorMax = new Vector2(0.5f, 0.5f);
        var fit = vGo.GetComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = videoSize.x / videoSize.y;

        // tombol tak terlihat, menempel di posisi tombol PLAY pada video
        var btnImg = NewImage("PlayButtonArea", videoRect, new Color(1f, 0f, 0f, showClickArea ? 0.35f : 0f));
        var r = btnImg.rectTransform;
        r.anchorMin = playMin; r.anchorMax = playMax;
        r.offsetMin = r.offsetMax = Vector2.zero;
        var btn = btnImg.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(OnPlay);
        var trig = btnImg.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trig, EventTriggerType.PointerEnter, () => { hovering = true; Play(hoverSound); });
        AddTrigger(trig, EventTriggerType.PointerExit, () => hovering = false);

        // sorotan saat hover (pakai gambar dari Canva kalau ada)
        if (hoverSprite != null)
        {
            hoverImage = NewImage("HoverGlow", btnImg.transform, new Color(1f, 1f, 1f, 0f));
            hoverImage.sprite = hoverSprite;
            hoverImage.preserveAspect = true;
            hoverImage.raycastTarget = false;
            Stretch(hoverImage.rectTransform, -20f);
        }

        // layar hitam untuk transisi
        fade = NewImage("Fade", canvasGo.transform, Color.black);
        fade.raycastTarget = false;
        Stretch(fade.rectTransform);
    }

    private void SetupVideo()
    {
        if (videoClip == null)
        {
            Debug.LogWarning("[MainMenuVideo] Video Clip belum diisi.");
            return;
        }
        rt = new RenderTexture((int)videoSize.x, (int)videoSize.y, 0);
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = true;
        player.clip = videoClip;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.skipOnDrop = true;
        videoImage.texture = rt;
        player.prepareCompleted += p => p.Play();
        player.Prepare();
    }

    private void SetupAudio()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        if (backgroundMusic != null)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.clip = backgroundMusic;
            music.loop = true;
            music.volume = musicVolume;
            music.Play();
        }
    }

    // ------------------------------------------------------------------ aksi

    public void OnPlay()
    {
        if (loading) return;
        loading = true;
        Play(clickSound);
        StartCoroutine(LoadGame());
    }

    private IEnumerator LoadGame()
    {
        yield return Fade(0f, 1f);
        if (Application.CanStreamedLevelBeLoaded(gameSceneName)) SceneManager.LoadScene(gameSceneName);
        else
        {
            Debug.LogError($"[MainMenuVideo] Scene '{gameSceneName}' tidak ada di Build Profiles > Scene List.");
            loading = false;
            yield return Fade(1f, 0f);
        }
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, t / fadeDuration);
            fade.color = new Color(0f, 0f, 0f, a);
            if (music != null && to > from) music.volume = musicVolume * (1f - a);   // musik mengecil saat pindah scene
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, to);
    }

    // ------------------------------------------------------------------ bantuan

    private void Play(AudioClip clip) { if (clip != null && sfx != null) sfx.PlayOneShot(clip); }

    private static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private static void Stretch(RectTransform r, float pad = 0f)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(pad, pad); r.offsetMax = new Vector2(-pad, -pad);
    }

    private static void AddTrigger(EventTrigger trig, EventTriggerType type, System.Action action)
    {
        var e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(_ => action());
        trig.triggers.Add(e);
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
    }
}
