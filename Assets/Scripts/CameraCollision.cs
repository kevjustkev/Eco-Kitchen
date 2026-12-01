using UnityEngine;

/// <summary>
/// Kamera tidak menembus dinding: kalau ada penghalang di antara pemain dan kamera,
/// kamera otomatis maju mendekati pemain, lalu mundur lagi dengan halus saat penghalang hilang.
/// Pasang di Main Camera (bersama script kamera yang sudah ada). Bekerja dengan script kamera apa pun,
/// karena dijalankan SETELAH script kamera lain memosisikan kamera.
/// </summary>
[DefaultExecutionOrder(10000)]
public class CameraCollision : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Kosong = otomatis memakai target CameraFollow, atau objek ber-PlayerMovement")]
    public Transform target;
    [Tooltip("Titik pusat di tubuh pemain (kira-kira setinggi dada/kepala)")]
    public Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Deteksi penghalang")]
    [Tooltip("Layer yang dianggap penghalang (dinding, atap, meja besar). Default: semua")]
    public LayerMask obstacleLayers = ~0;
    [Tooltip("Ketebalan 'bola' kamera. Lebih besar = kamera menjauh lebih awal dari dinding")]
    public float cameraRadius = 0.25f;
    [Tooltip("Jarak aman antara kamera dan dinding")]
    public float wallPadding = 0.15f;
    [Tooltip("Jarak terdekat kamera ke pemain")]
    public float minDistance = 0.6f;
    [Tooltip("Abaikan pelanggan yang lewat supaya kamera tidak maju-mundur")]
    public bool ignoreCustomers = true;

    [Header("Kehalusan")]
    [Tooltip("Kecepatan kamera kembali mundur setelah penghalang hilang")]
    public float returnSpeed = 6f;

    private float currentDistance = -1f;
    private CameraFocus focus;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    void Start()
    {
        FindTarget();
        var cam = GetComponent<Camera>();
        if (cam != null && cam.nearClipPlane > 0.1f) cam.nearClipPlane = 0.05f;   // kurangi efek "terpotong" saat kamera dekat
    }

    void LateUpdate()
    {
        if (target == null) { FindTarget(); if (target == null) return; }

        // jangan ganggu kamera close-up minigame
        if (focus == null) focus = GetComponent<CameraFocus>();
        if (focus != null && focus.IsBusy) { currentDistance = -1f; return; }

        Vector3 pivot = target.position + targetOffset;
        Vector3 toCam = transform.position - pivot;
        float wanted = toCam.magnitude;
        if (wanted < 0.01f) return;
        Vector3 dir = toCam / wanted;

        float allowed = wanted;
        int count = Physics.SphereCastNonAlloc(pivot, cameraRadius, dir, hits, wanted, obstacleLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var h = hits[i];
            if (h.collider == null || h.distance <= 0f) continue;              // pivot sudah di dalam collider ini
            if (h.collider.transform.IsChildOf(target)) continue;              // tubuh pemain sendiri
            if (ignoreCustomers && h.collider.GetComponentInParent<Customer>() != null) continue;
            allowed = Mathf.Min(allowed, h.distance - wallPadding);
        }
        allowed = Mathf.Clamp(allowed, Mathf.Min(minDistance, wanted), wanted);

        if (currentDistance < 0f) currentDistance = wanted;
        if (allowed < currentDistance) currentDistance = allowed;              // maju langsung, supaya tidak sempat menembus
        else currentDistance = Mathf.Lerp(currentDistance, allowed, 1f - Mathf.Exp(-returnSpeed * Time.deltaTime));

        transform.position = pivot + dir * currentDistance;
    }

    private void FindTarget()
    {
        if (target != null) return;
        var follow = GetComponent<CameraFollow>();
        if (follow != null && follow.target != null)
        {
            target = follow.target;
            targetOffset = follow.targetOffset;
            return;
        }
        var player = FindFirstObjectByType<PlayerMovement>();
        if (player != null) target = player.transform;
    }
}
