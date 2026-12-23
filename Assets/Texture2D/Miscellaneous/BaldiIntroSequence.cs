using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// KULLANIM: Bu scripti BALDI objesinin (BaldiScript'in oldugu obje) uzerine ekle.
// Baldi spoop modunda aktif oldugu an intro hazirlanir. Matematik oyunu / pause bitince
// (oyun zamani tekrar akmaya baslayinca) su akis oynar:
//   0 - 6 sn : kamera koridorun ortasina KESME ile atlar, Baldi'ye sabit hizla yaklasir.
//              Oyuncu ve Baldi dondurulur.
//   6 sn     : kamera aninda oyuncuya doner, oyuncu kontrolu geri gelir (kacmak icin 2 sn)
//   8 sn     : Baldi hareket etmeye baslar
public class BaldiIntroSequence : MonoBehaviour
{
    [Header("Referanslar (bos birakirsan otomatik bulunur)")]
    public CameraScript cameraScript;   // Oyuncu kamerasindaki CameraScript
    public PlayerScript playerScript;   // Bos ise cameraScript.ps kullanilir
    public BaldiScript baldiScript;     // Bos ise bu objedeki BaldiScript kullanilir

    [Header("Kamera mesafesi (otomatik mod)")]
    [Tooltip("Kamera Baldi'den en fazla bu kadar uzaktan baslar (koridor kisaysa otomatik kisalir).")]
    public float startDistance = 20f;
    [Tooltip("Kamera yaklasmayi Baldi'ye bu mesafede bitirir.")]
    public float endDistance = 6f;

    [Header("Elle ayarlamak istersen (opsiyonel)")]
    [Tooltip("Doluysa kamera tam bu noktadan baslar (otomatik koridor bulma kapanir).")]
    public Transform cameraStart;
    [Tooltip("Doluysa kamera tam bu noktada biter.")]
    public Transform cameraTarget;

    [Header("Sureler (saniye)")]
    public float approachDuration = 6f;      // Kamera yaklasma suresi
    public float baldiStartTime = 8f;        // Baldi'nin hareket edecegi an (introyu baslangictan itibaren)

    [Header("Yaklasma hizi (dogrusal = sabit hiz)")]
    public AnimationCurve approachMotion = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Header("Koridor tarama (gelismis)")]
    [Tooltip("Kamerayi engelleyen katmanlar. 769 = Baldi'nin oyuncuyu gormek icin kullandigi maske.")]
    public LayerMask obstacleMask = 769;
    public float scanDistance = 60f;
    public int scanDirections = 24;
    public float wallMargin = 1f;

    [Header("Test")]
    [Tooltip("Console'a zamanlari yazar (sorun arastirmak icin).")]
    public bool debugLog = true;

    [Header("Baslangic kosulu")]
    [Tooltip("Aciksa intro, GameController spoopMode etkinlestirene kadar bekler.")]
    public bool waitForSpoopMode;

    private bool played;
    private bool running;
    private NavMeshAgent agent;
    private bool agentWasStopped;
    private Transform camTransform;
    private CameraScript_Simple simpleCam;
    private bool simpleCamWasEnabled;

    private void OnEnable()
    {
        if (played) return;

        if (!ResolveReferences())
        {
            Debug.LogError("BaldiIntroSequence: CameraScript / PlayerScript / BaldiScript bulunamadi!");
            return;
        }

        if (waitForSpoopMode)
        {
            StartCoroutine(WaitForSpoopModeThenPlay());
            return;
        }

        BeginIntro();
    }

    private IEnumerator WaitForSpoopModeThenPlay()
    {
        GameControllerScript gc = null;
        while (gc == null || gc.GameCustomer == null ||
               gc.notebooks < gc.GameCustomer.SpoopModeActivatorNoteBookCount)
        {
            gc = FindObjectOfType<GameControllerScript>();
            yield return null;
        }

        if (played || !isActiveAndEnabled) yield break;
        if (!ResolveReferences()) yield break;
        BeginIntro();
    }

    private void BeginIntro()
    {
        // Hepsini AYNI KAREDE hemen dondur. Baldi'nin Start()'i bu yuzden hareket baslamadan engellenir.
        running = true;
        baldiScript.enabled = false;
        playerScript.enabled = false;
        cameraScript.enabled = false;
        if (simpleCam != null)
        {
            simpleCamWasEnabled = simpleCam.enabled;
            simpleCam.enabled = false; // kamerayi her karede oyuncuya geri cekmesin
        }

        StartCoroutine(PlayIntro());
    }

    // Intro yarida kesilirse (obje kapanirsa) oyuncu kilitli kalmasin.
    private void OnDisable()
    {
        if (!running) return;
        RestoreAll();
    }

    private bool ResolveReferences()
    {
        if (cameraScript == null) cameraScript = FindObjectOfType<CameraScript>();
        if (cameraScript == null) return false;

        if (playerScript == null) playerScript = cameraScript.ps;
        if (playerScript == null) playerScript = FindObjectOfType<PlayerScript>();
        if (baldiScript == null) baldiScript = GetComponent<BaldiScript>();

        // Hareket ettirecegimiz kamera: sahnedeki asil oyuncu kamerasi (MainCamera)
        Camera mainCam = Camera.main;
        camTransform = mainCam != null ? mainCam.transform : cameraScript.transform;
        simpleCam = camTransform.GetComponent<CameraScript_Simple>();

        agent = GetComponent<NavMeshAgent>();
        return playerScript != null && baldiScript != null;
    }

    private void Log(string msg)
    {
        if (debugLog) Debug.Log("[BaldiIntro] " + msg + " | zaman=" + Time.time.ToString("F2") + " timeScale=" + Time.timeScale);
    }

    private IEnumerator PlayIntro()
    {
        Log("Baldi aktif oldu, intro hazir.");

        // Defter toplayinca matematik oyunu acilir ve oyun zamani 0 olur.
        // Zaman tekrar akmaya baslayana kadar bekle; sayac ancak o zaman baslasin.
        for (int i = 0; i < 3; i++) yield return null;
        while (Time.timeScale <= 0f) yield return null;

        Transform cam = camTransform;

        Vector3 startPos, endPos;
        Quaternion startRot, endRot;
        ComputePoses(cam, out startPos, out startRot, out endPos, out endRot);

        // KESME: kamera hemen koridordaki baslangic noktasina atlar.
        cam.position = startPos;
        cam.rotation = startRot;

        if (agent != null && agent.isOnNavMesh)
        {
            agentWasStopped = agent.isStopped;
            agent.isStopped = true;
        }

        Log("Yaklasma basladi.");

        // 1) Kamera Baldi'ye yavas yavas yaklasir
        float elapsed = 0f;
        while (elapsed < approachDuration)
        {
            elapsed += Time.deltaTime; // oyun durdurulursa intro da durur
            float t = approachMotion.Evaluate(Mathf.Clamp01(elapsed / approachDuration));
            cam.position = Vector3.Lerp(startPos, endPos, t);
            cam.rotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }
        cam.position = endPos;
        cam.rotation = endRot;

        // 2) KESME: kamera aninda oyuncuya doner, oyuncu kontrolu geri gelir
        playerScript.enabled = true;
        cameraScript.enabled = true;
        if (simpleCam != null && simpleCamWasEnabled) simpleCam.enabled = true;
        Log("Yaklasma bitti, oyuncu kontrolu geri geldi.");

        // 3) Baldi 8. saniyeye kadar hareketsiz kalir
        float remaining = baldiStartTime - approachDuration;
        if (remaining > 0f)
        {
            yield return new WaitForSeconds(remaining);
        }

        // 4) Baldi hareket etmeye baslar
        RestoreBaldi();
        played = true;
        running = false;
        Log("Baldi hareket etmeye basladi.");
    }

    private void ComputePoses(Transform cam, out Vector3 startPos, out Quaternion startRot,
                              out Vector3 endPos, out Quaternion endRot)
    {
        Vector3 baldiPos = transform.position;
        // Baldi'nin yuzune bak (jumpscare'deki BaldiOffset.y yuksekligini kullanir)
        Vector3 lookPoint = baldiPos + Vector3.up * Mathf.Max(cameraScript.BaldiOffset.y, 0f);
        float eyeY = cam.position.y; // oyuncunun goz yuksekligi

        // ---- Baslangic ----
        float startDist = startDistance;
        Vector3 dir = Vector3.forward;

        if (cameraStart != null)
        {
            startPos = cameraStart.position;
            startRot = cameraStart.rotation;
        }
        else
        {
            float free = FindCorridorDirection(baldiPos, eyeY, out dir);
            startDist = Mathf.Min(startDistance, free - wallMargin);
            startDist = Mathf.Max(startDist, 2f);
            startPos = new Vector3(baldiPos.x, eyeY, baldiPos.z) + dir * startDist;
            startRot = Quaternion.LookRotation(lookPoint - startPos);
        }

        // ---- Bitis ----
        if (cameraTarget != null)
        {
            endPos = cameraTarget.position;
            endRot = cameraTarget.rotation;
        }
        else
        {
            Vector3 flat = new Vector3(baldiPos.x - startPos.x, 0f, baldiPos.z - startPos.z);
            float flatDist = flat.magnitude;
            Vector3 flatDir = flatDist > 0.01f ? flat / flatDist : -dir;
            float endDist = Mathf.Min(endDistance, flatDist * 0.6f);
            endPos = new Vector3(baldiPos.x, startPos.y, baldiPos.z) - flatDir * endDist;
            endRot = Quaternion.LookRotation(lookPoint - endPos);
        }
    }

    // Baldi'nin etrafina isin atar, en uzun bos yonu (koridor ekseni) bulur.
    // Iki yon esit uzunlukta ise oyuncunun bulundugu tarafi secer. Bos mesafeyi dondurur.
    private float FindCorridorDirection(Vector3 baldiPos, float eyeY, out Vector3 bestDir)
    {
        Vector3 origin = new Vector3(baldiPos.x, eyeY, baldiPos.z);

        Vector3 toPlayer = playerScript.transform.position - baldiPos;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector3.forward;
        toPlayer.Normalize();

        int steps = Mathf.Max(8, scanDirections);
        float[] free = new float[steps];
        Vector3[] dirs = new Vector3[steps];
        float best = 0f;

        for (int i = 0; i < steps; i++)
        {
            dirs[i] = Quaternion.Euler(0f, 360f * i / steps, 0f) * Vector3.forward;
            free[i] = FreeDistance(origin, dirs[i]);
            if (free[i] > best) best = free[i];
        }

        bestDir = toPlayer;
        float bestDot = -2f;
        float result = best;
        for (int i = 0; i < steps; i++)
        {
            if (free[i] >= best - 1f)
            {
                float dot = Vector3.Dot(dirs[i], toPlayer);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    bestDir = dirs[i];
                    result = free[i];
                }
            }
        }
        return result;
    }

    private float FreeDistance(Vector3 origin, Vector3 dir)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, scanDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        float nearest = scanDistance;
        for (int i = 0; i < hits.Length; i++)
        {
            Transform h = hits[i].transform;
            if (h.IsChildOf(transform)) continue;   // Baldi'nin kendisi
            if (h.CompareTag("Player")) continue;   // oyuncu engel sayilmaz
            if (hits[i].distance < nearest) nearest = hits[i].distance;
        }
        return nearest;
    }

    private void RestoreBaldi()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = agentWasStopped;
        }
        if (baldiScript != null) baldiScript.enabled = true;
    }

    private void RestoreAll()
    {
        if (playerScript != null) playerScript.enabled = true;
        if (cameraScript != null) cameraScript.enabled = true;
        if (simpleCam != null && simpleCamWasEnabled) simpleCam.enabled = true;
        RestoreBaldi();
        running = false;
    }
}
