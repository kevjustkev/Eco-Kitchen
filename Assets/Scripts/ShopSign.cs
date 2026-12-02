using UnityEngine;

/// <summary>
/// Papan "Buka / Tutup" restoran.
/// Pelanggan TIDAK langsung datang saat hari dimulai. Pemain menyiapkan bahan dulu
/// (panen, kompos, potong, racik), lalu menekan E di papan ini untuk membuka restoran.
/// Papan otomatis berputar: sisi BUKA menghadap depan saat restoran buka, sisi TUTUP saat tutup
/// (termasuk otomatis kembali ke TUTUP ketika hari berakhir).
/// Pasang di objek papan (wajib punya Collider). Cukup satu di scene.
/// </summary>
public class ShopSign : Interactable
{
    [Header("Papan berputar")]
    [Tooltip("Bagian yang diputar (model papan). Kosong = objek ini sendiri")]
    public Transform signModel;
    [Tooltip("Sumbu putar papan. (0,1,0) = berputar ke samping seperti papan gantung di pintu")]
    public Vector3 flipAxis = Vector3.up;
    [Tooltip("Sudut saat TUTUP (sisi TUTUP menghadap depan)")]
    public float closedAngle = 0f;
    [Tooltip("Sudut saat BUKA (sisi BUKA menghadap depan). Kalau terbalik, tukar dengan Closed Angle")]
    public float openAngle = 180f;
    [Tooltip("Lama animasi berputar (detik)")]
    public float flipDuration = 0.6f;
    [Tooltip("Goyangan kecil setelah berputar (derajat), 0 = tanpa goyang")]
    public float wobble = 8f;

    private Quaternion baseRotation;
    private Vector3 basePosition, pivotWorld;
    private float currentAngle, fromAngle, toAngle, timer = -1f;
    private bool lastOpen;

    void Start()
    {
        if (signModel == null) signModel = transform;
        baseRotation = signModel.rotation;
        basePosition = signModel.position;
        pivotWorld = BoundsCenter(signModel);     // berputar di tengah papan, bukan di pivot model

        lastOpen = DayManager.Instance != null && DayManager.Instance.IsShopOpen;
        currentAngle = lastOpen ? openAngle : closedAngle;
        Apply(currentAngle);
    }

    void Update()
    {
        bool open = DayManager.Instance != null && DayManager.Instance.IsShopOpen;
        if (open != lastOpen)
        {
            lastOpen = open;
            fromAngle = currentAngle;
            toAngle = open ? openAngle : closedAngle;
            timer = 0f;
        }

        if (timer < 0f) return;
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / Mathf.Max(0.05f, flipDuration));
        float eased = 1f - Mathf.Pow(1f - t, 3f);                       // cepat di awal, melambat di akhir
        currentAngle = Mathf.Lerp(fromAngle, toAngle, eased);

        // goyangan kecil setelah berhenti
        float extra = 0f;
        if (wobble > 0f && t >= 1f)
        {
            float w = timer - flipDuration;
            extra = Mathf.Sin(w * 18f) * wobble * Mathf.Exp(-w * 5f);
            if (w > 1f) { extra = 0f; timer = -1f; }
        }
        Apply(currentAngle + extra);
    }

    private void Apply(float angle)
    {
        Quaternion q = Quaternion.AngleAxis(angle, baseRotation * flipAxis.normalized);
        signModel.rotation = q * baseRotation;
        signModel.position = pivotWorld + q * (basePosition - pivotWorld);
    }

    private static Vector3 BoundsCenter(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return t.position;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }

    // ------------------------------------------------------------------ interaksi

    public override string GetPromptText()
    {
        var day = DayManager.Instance;
        if (day == null) return $"{displayName}";
        if (day.IsShopOpen) return "Restoran sedang BUKA";
        return "Tekan E untuk membuka restoran (pelanggan mulai datang)";
    }

    public override void Interact()
    {
        var day = DayManager.Instance;
        if (day == null) return;

        if (day.IsShopOpen)
        {
            ShowMessage("Restoran sudah buka");
            return;
        }
        day.OpenShop();      // papan otomatis berputar ke sisi BUKA di Update()
    }
}
