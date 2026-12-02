using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Memasang desain UI (dari Canva) ke UI yang dibuat lewat kode, TANPA mengubah script aslinya:
///  - Gelembung pesanan pelanggan  (Customer  -> OrderBubble)
///  - Papan status Compost Bin      (CompostBin -> CompostStatus)
///  - Panel Market                  (MarketPanelUI -> MarketCanvas/Panel)
///  - Panel rekap harian            (DaySummaryUI -> DaySummaryCanvas/Panel)
/// Pasang di satu objek di scene MainGame (mis. GameManager). Gambar otomatis diambil dari
/// Assets/Resources/UISkin, atau isi sendiri di Inspector.
/// </summary>
public class UISkin : MonoBehaviour
{
    [Header("Gambar (kosong = ambil otomatis dari Resources/UISkin)")]
    public Sprite bubbleChat;
    public Sprite compostBoard;
    public Sprite market;
    public Sprite rekapHarian;

    [Header("Warna teks")]
    public Color darkText = new Color(0.30f, 0.18f, 0.08f);       // cokelat tua untuk kertas/stand market
    public Color accentText = new Color(0.75f, 0.33f, 0.10f);     // pesan status di Market
    public Color marketRowColor = new Color(0.55f, 0.35f, 0.15f, 0.12f);

    [Header("Gelembung pelanggan")]
    [Tooltip("Ukuran gelembung pesanan. 1 = ukuran asli, 0.6 = 60%")]
    [Range(0.3f, 1.5f)] public float bubbleScale = 0.6f;

    [Header("Market")]
    [Tooltip("Tinggi tiap baris barang di Market (asli 70)")]
    public float marketRowHeight = 50f;

    [Header("Ukuran panel")]
    public Vector2 marketPanelSize = new Vector2(1150f, 1000f);
    public Vector2 rekapPanelSize = new Vector2(900f, 740f);
    public Vector2 compostBoardSize = new Vector2(320f, 200f);

    private readonly HashSet<int> done = new HashSet<int>();
    private float timer;

    void Start()
    {
        if (bubbleChat == null) bubbleChat = Load("UI_BubbleChat");
        if (compostBoard == null) compostBoard = Load("UI_CompostBoard");
        if (market == null) market = Load("UI_Market");
        if (rekapHarian == null) rekapHarian = Load("UI_RekapHarian");
    }

    void LateUpdate()
    {
        // UI dibuat/diubah oleh script lain kapan saja (baris Market dibuat ulang), jadi dicek berkala
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.25f;

        foreach (var img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (img == null || done.Contains(img.GetInstanceID())) continue;
            Transform p = img.transform.parent;
            string parent = p != null ? p.name : "";

            if (img.name == "Bg" && parent == "OrderBubble") SkinBubble(img);
            else if (img.name == "Bg" && parent == "CompostStatus") SkinCompost(img);
            else if (img.name == "Panel" && parent == "MarketCanvas") SkinMarket(img);
            else if (img.name == "Panel" && parent == "DaySummaryCanvas") SkinRekap(img);
            else if (img.name == "Row" && IsUnder(img.transform, "MarketCanvas")) SkinMarketRow(img);
        }
    }

    // ------------------------------------------------------------------ per UI

    private void SkinBubble(Image bg)
    {
        if (bubbleChat == null) return;
        SetSprite(bg, bubbleChat);
        // badan gelembung = area kotak lama; ekor menggantung di bawahnya
        var r = bg.rectTransform;
        float h = ((RectTransform)r.parent).rect.height;
        if (h <= 0f) return;                                   // tunggu ukuran siap
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(-h * 0.04f, -h * 0.39f);
        r.offsetMax = new Vector2(h * 0.04f, h * 0.02f);
        bg.transform.SetAsFirstSibling();
        r.parent.localScale *= bubbleScale;                    // kecilkan seluruh gelembung (gambar, teks, bar)
        done.Add(bg.GetInstanceID());
    }

    private void SkinCompost(Image bg)
    {
        if (compostBoard == null) return;
        SetSprite(bg, compostBoard);
        ((RectTransform)bg.transform.parent).sizeDelta = compostBoardSize;   // ikut perbandingan papan kayu
        foreach (var t in bg.transform.parent.GetComponentsInChildren<TMP_Text>(true))
        {
            t.color = Color.white;
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(70, 40, 15, 255);
        }
        // sedikit ruang di tepi kayu
        foreach (var t in bg.transform.parent.GetComponentsInChildren<TMP_Text>(true))
        {
            var tr = t.rectTransform;
            if (tr.anchorMin == Vector2.zero && tr.anchorMax == Vector2.one)
            { tr.offsetMin += new Vector2(20f, 0f); tr.offsetMax -= new Vector2(20f, 0f); }
        }
        done.Add(bg.GetInstanceID());
    }

    private void SkinMarket(Image panel)
    {
        if (market == null) return;
        SetSprite(panel, market);
        panel.rectTransform.sizeDelta = marketPanelSize;

        // isi panel masuk ke area krem: lewati atap kanopi (atas) dan tiang kayu (kiri-kanan)
        var vlg = panel.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            Vector2 s = marketPanelSize;
            vlg.padding = new RectOffset(Mathf.RoundToInt(s.x * 0.10f) + 15, Mathf.RoundToInt(s.x * 0.11f) + 15,
                                         Mathf.RoundToInt(s.y * 0.24f), 30);
            vlg.spacing = 4;
        }
        RecolorTexts(panel.transform);
        // tombol bawah (Upgrade / Tutup) sedikit lebih pendek supaya muat
        var actions = panel.transform.Find("Actions");
        if (actions != null && actions.TryGetComponent(out LayoutElement ale)) ale.preferredHeight = 58f;
        var list = panel.transform.Find("List");
        if (list != null && list.TryGetComponent(out VerticalLayoutGroup lv)) lv.spacing = 4;
        var status = panel.transform.Find("Status");
        if (status != null && status.TryGetComponent(out TMP_Text st)) st.color = accentText;
        done.Add(panel.GetInstanceID());
    }

    private void SkinMarketRow(Image row)
    {
        row.color = marketRowColor;
        if (row.TryGetComponent(out LayoutElement le)) { le.preferredHeight = marketRowHeight; le.minHeight = marketRowHeight; }
        if (row.TryGetComponent(out HorizontalLayoutGroup h)) h.padding = new RectOffset(14, 14, 5, 5);
        RecolorTexts(row.transform);
        done.Add(row.GetInstanceID());
    }

    private void SkinRekap(Image panel)
    {
        if (rekapHarian == null) return;
        SetSprite(panel, rekapHarian);
        panel.rectTransform.sizeDelta = rekapPanelSize;
        RecolorTexts(panel.transform);
        done.Add(panel.GetInstanceID());
    }

    // ------------------------------------------------------------------ bantuan

    /// <summary>Teks jadi cokelat tua, kecuali teks di dalam tombol (tetap putih di atas tombol berwarna).</summary>
    private void RecolorTexts(Transform root)
    {
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<Button>() != null) continue;
            t.color = darkText;
            t.outlineWidth = 0f;
        }
    }

    private static void SetSprite(Image img, Sprite s)
    {
        img.sprite = s;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.color = Color.white;
    }

    private static bool IsUnder(Transform t, string name)
    {
        for (var p = t.parent; p != null; p = p.parent) if (p.name == name) return true;
        return false;
    }

    private static Sprite Load(string name)
    {
        var s = Resources.Load<Sprite>("UISkin/" + name);
        if (s != null) return s;
        var tex = Resources.Load<Texture2D>("UISkin/" + name);      // jaga-jaga kalau belum di-set sebagai Sprite
        if (tex == null) { Debug.LogWarning($"[UISkin] Gambar {name} tidak ada di Resources/UISkin"); return null; }
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }
}
