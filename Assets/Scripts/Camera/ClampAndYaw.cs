using UnityEngine;

public class ClampAndYaw : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Biarkan kosong untuk otomatis mencari object dengan tag 'Player'.")]
    [SerializeField] Transform target;

    [Header("Batas Rotasi")]
    [SerializeField] float maxYaw = 12f;
    [SerializeField] float maxPitch = 6f;

    [Header("Deadzone (derajat)")]
    [Tooltip("NAIKKAN angka ini. Kamera tidak akan bergerak sama sekali selama player berada dalam sudut ini dari tengah.")]
    [SerializeField] float yawDeadzone = 8f;   
    [SerializeField] float pitchDeadzone = 5f; 

    [Header("Penghalusan (Semakin rendah = semakin 'malas' & sinematik)")]
    [SerializeField] float yawSmoothing = 1.5f;
    [SerializeField] float pitchSmoothing = 0.6f; // Pitch sangat lambat mencegah goyangan vertikal

    [Header("Titik Fokus")]
    [SerializeField] Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Penguncian Tengah (Anti-Wobble)")]
    [Tooltip("Jika true, kamera akan perlahan 'drift' kembali ke tengah yang presisi saat player masuk deadzone.")]
    [SerializeField] bool driftToCenter = true;
    [Tooltip("Seberapa lambat kamera kembali ke tengah. Semakin rendah, semakin halus (tidak mengejutkan).")]
    [SerializeField] float centerReturnSmoothing = 0.5f; 

    Quaternion baseRotation;
    Vector3 baseFlatForward;
    Vector3 baseRight; // FIX: Simpan sumbu kanan dasar agar stabil
    float currentYaw;
    float currentPitch;

    void Awake()
    {
        baseRotation = transform.rotation;
        baseFlatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        baseRight = baseRotation * Vector3.right; // FIX: Menggunakan sumbu tetap, bukan transform.right

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
            else Debug.LogWarning($"[ClampAndYaw] Tidak ada object bertag 'Player' untuk {name}.");
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 aimPoint = target.position + targetOffset;
        Vector3 desiredDir = (aimPoint - transform.position).normalized;
        Vector3 desiredFlat = Vector3.ProjectOnPlane(desiredDir, Vector3.up).normalized;

        float rawYaw = Vector3.SignedAngle(baseFlatForward, desiredFlat, Vector3.up);
        rawYaw = Mathf.Clamp(rawYaw, -maxYaw, maxYaw);

        // FIX: Gunakan baseRight, bukan transform.right, untuk mencegah rotational feedback loop (wobble)
        float rawPitch = Vector3.SignedAngle(desiredFlat, desiredDir, baseRight);
        rawPitch = Mathf.Clamp(rawPitch, -maxPitch, maxPitch);

        float yawTarget = ApplyDeadzone(rawYaw, yawDeadzone);
        float pitchTarget = ApplyDeadzone(rawPitch, pitchDeadzone);

        // === CORE FIX: LAZY RETURN ===
        // Jika player berada di dalam deadzone, gunakan smoothing yang SANGAT LAMBAT
        // agar kamera tidak "snapping" atau bergetar di batas deadzone.
        float yT = yawSmoothing;
        float pT = pitchSmoothing;
        
        if (driftToCenter && Mathf.Abs(rawYaw) < yawDeadzone && Mathf.Abs(rawPitch) < pitchDeadzone)
        {
            yT = centerReturnSmoothing;
            pT = centerReturnSmoothing;
        }

        float yawLerpT = 1f - Mathf.Exp(-yT * Time.deltaTime);
        float pitchLerpT = 1f - Mathf.Exp(-pT * Time.deltaTime);

        currentYaw = Mathf.Lerp(currentYaw, yawTarget, yawLerpT);
        currentPitch = Mathf.Lerp(currentPitch, pitchTarget, pitchLerpT);

        // FIX: Gunakan baseRight untuk konsistensi rotasi
        Quaternion yawX = Quaternion.AngleAxis(currentYaw, Vector3.up);
        Quaternion pitchX = Quaternion.AngleAxis(-currentPitch, baseRight);
        transform.rotation = yawX * baseRotation * pitchX;
    }

    static float ApplyDeadzone(float angle, float deadzone)
    {
        if (Mathf.Abs(angle) < deadzone) return 0f;
        return angle - Mathf.Sign(angle) * deadzone;
    }
}