using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SchoolBlurScreenEffects : MonoBehaviour
{
    public static SchoolBlurScreenEffects Instance { get; private set; }

    public Texture2D fakeStopScreen;
    public Transform player;
    public Transform baldi;
    public float idleShakePixels = 2.5f;
    public float baldiShakeDistance = 22f;
    public float baldiShakePixels = 28f;
    public float caughtShakePixels = 72f;
    public float bsodaShakeDuration = 1f;
    public float bsodaShakePixels = 6f;
    [Range(0.1f, 1f)] public float windowScale = 0.7f;
    public float alarmFlashInterval = 0.56f;
    [Range(0.05f, 0.75f)] public float alarmRedOpacity = 0.42f;
    public float notebookAlertDuration = 2f;

    private float bsodaShakeTimer;
    private float alarmTimer;
    private float nextWarningFlickerTime;
    private float noiseSeed;
    private GameControllerScript gameController;
    private RawImage alarmOverlay;
    private GameObject notebookAlertRoot;
    private Text notebookErrorCodeText;
    private Text notebookThreatText;
    private string activeWarningTitle;
    private string[] activeWarningMessages;
    private Coroutine notebookAlertRoutine;
    private bool restoringWindow;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private IntPtr fakeStopWindow;
    private GCHandle fakeStopPixelsHandle;
    private byte[] fakeStopPixels;
    private int fakeStopImageWidth;
    private int fakeStopImageHeight;
    private BitmapInfo fakeStopBitmapInfo;
    private static WindowProcedure windowProcedure;
    private static bool fakeStopWindowClassRegistered;
    private IntPtr[] fakeWarningWindows = new IntPtr[2];
    private bool[] fakeWarningVisible = new bool[2];
    private int[] fakeWarningX = new int[2];
    private int[] fakeWarningY = new int[2];
    private int fakeWarningWindowWidth;
    private const int FakeWarningWindowHeight = 112;
    private int fakeStopScreenLeft;
    private int fakeStopScreenTop;
    private int fakeStopScreenWidth;
    private int fakeStopScreenHeight;

    private IntPtr playerWindow;
    private int windowBaseX;
    private int windowBaseY;
    private int originalWindowX;
    private int originalWindowY;
    private int originalWindowWidth;
    private int originalWindowHeight;
    private int targetWindowWidth;
    private int targetWindowHeight;
    private int originalScreenWidth;
    private int originalScreenHeight;
    private FullScreenMode originalFullScreenMode;
    private bool originalRectAvailable;
    private bool originalWasWindowed;
    private bool windowReady;
    private bool windowWasShaking;
#endif

    private void Awake()
    {
        Instance = this;
        noiseSeed = UnityEngine.Random.Range(0f, 1000f);
        gameController = FindObjectOfType<GameControllerScript>();
        CreateAlarmOverlay();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
#endif
    }

    private void Start()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        StartCoroutine(ShrinkPlayerWindow());
#endif
    }

    private void OnDestroy()
    {
        if (notebookAlertRoutine != null)
        {
            StopCoroutine(notebookAlertRoutine);
            notebookAlertRoutine = null;
        }
        if (notebookAlertRoot != null)
        {
            notebookAlertRoot.SetActive(false);
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        RestorePlayerWindow();
#endif
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnApplicationQuit()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        RestorePlayerWindow();
#endif
    }

    public static void NotifyBsodaThrown()
    {
        if (Instance != null)
        {
            Instance.bsodaShakeTimer = Instance.bsodaShakeDuration;
        }
    }

    private void LateUpdate()
    {
        UpdateNotebookAlarm();
        UpdateFakeWarningFlicker();

        if (player == null || baldi == null)
        {
            return;
        }

        if (gameController == null)
        {
            gameController = FindObjectOfType<GameControllerScript>();
        }

        float distance = Vector3.Distance(player.position, baldi.position);
        float approach = Mathf.Clamp01(1f - distance / Mathf.Max(0.01f, baldiShakeDistance));
        approach = Mathf.SmoothStep(0f, 1f, approach);
        float approachPixels = approach * baldiShakePixels;
        bool caught = gameController != null && gameController.player != null && gameController.player.gameOver;
        float throwPixels = bsodaShakeTimer > 0f
            ? bsodaShakePixels * Mathf.Clamp01(bsodaShakeTimer / Mathf.Max(0.01f, bsodaShakeDuration))
            : 0f;
        float shakePixels = caught ? caughtShakePixels : Mathf.Max(idleShakePixels, Mathf.Max(approachPixels, throwPixels));

        if (bsodaShakeTimer > 0f)
        {
            bsodaShakeTimer -= Time.unscaledDeltaTime;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (!windowReady)
        {
            return;
        }

        if (shakePixels <= 0.1f)
        {
            if (windowWasShaking)
            {
                SetWindowPos(playerWindow, IntPtr.Zero, windowBaseX, windowBaseY, targetWindowWidth, targetWindowHeight, SwpNoZOrder | SwpNoActivate);
                windowWasShaking = false;
            }
            return;
        }

        float frequency = caught ? 95f : 42f;
        float t = Time.unscaledTime * frequency + noiseSeed;
        int offsetX = Mathf.RoundToInt((Mathf.PerlinNoise(t, noiseSeed) - 0.5f) * 2f * shakePixels);
        int offsetY = Mathf.RoundToInt((Mathf.PerlinNoise(noiseSeed, t) - 0.5f) * 2f * shakePixels);
        SetWindowPos(playerWindow, IntPtr.Zero, windowBaseX + offsetX, windowBaseY + offsetY, targetWindowWidth, targetWindowHeight, SwpNoZOrder | SwpNoActivate);
        windowWasShaking = true;
#endif
    }

    private void CreateAlarmOverlay()
    {
        GameObject canvasObject = new GameObject("SchoolBlurAlarmCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 32760;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject imageObject = new GameObject("RedAlarmFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        alarmOverlay = imageObject.GetComponent<RawImage>();
        alarmOverlay.texture = Texture2D.whiteTexture;
        alarmOverlay.color = new Color(1f, 0f, 0f, alarmRedOpacity);
        alarmOverlay.raycastTarget = false;
        alarmOverlay.enabled = false;

        CreateNotebookAlertUI(canvasObject.transform);
    }

    private void CreateNotebookAlertUI(Transform canvasTransform)
    {
        notebookAlertRoot = new GameObject("NotebookFakeError", typeof(RectTransform));
        notebookAlertRoot.transform.SetParent(canvasTransform, false);
        notebookAlertRoot.SetActive(false);

        GameObject panel = new GameObject("ErrorPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(notebookAlertRoot.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(760f, 260f);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.025f, 0.025f, 0.04f, 0.95f);
        panelImage.raycastTarget = false;

        notebookErrorCodeText = CreateAlertText("ErrorCode", panel.transform,
            new Vector2(0.5f, 0.76f), new Vector2(0f, 52f), new Vector2(700f, 52f), 25, TextAnchor.MiddleCenter, Color.white);
        notebookThreatText = CreateAlertText("ThreatMessage", panel.transform,
            new Vector2(0.5f, 0.48f), new Vector2(0f, 0f), new Vector2(700f, 86f), 54, TextAnchor.MiddleCenter, new Color(1f, 0.18f, 0.18f, 1f));

    }

    private Text CreateAlertText(string objectName, Transform parent, Vector2 anchor, Vector2 position,
        Vector2 size, int fontSize, TextAnchor alignment, Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    public static void NotifyNotebookCollected()
    {
        if (Instance != null)
        {
            Instance.ShowNotebookFakeError();
        }
    }

    private void ShowNotebookFakeError()
    {
        if (gameController == null)
        {
            gameController = FindObjectOfType<GameControllerScript>();
        }

        bool turkish = IsTurkishWindowsLanguage();
        notebookErrorCodeText.text = turkish ? "HATA KODU: 0xC000021A" : "ERROR CODE: 0xC000021A";
        notebookThreatText.text = turkish ? "YAKALİCAM" : "I WILL CATCH YOU";

        string title = turkish ? "SİSTEM UYARISI" : "SYSTEM WARNING";
        string[] messages = turkish
            ? new[] { "System32 siliniyor...", "Bilgisayar sıfırlanıyor...", "Kritik hata bulundu", "Sistem dosyaları bozuldu" }
            : new[] { "System32 is being deleted...", "Your PC is being reset...", "Critical error detected", "System files corrupted" };
        activeWarningTitle = title;
        activeWarningMessages = messages;

        notebookAlertRoot.SetActive(true);
        nextWarningFlickerTime = Time.unscaledTime;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        CreateFakeWarningWindows();
#endif

        if (notebookAlertRoutine != null)
        {
            StopCoroutine(notebookAlertRoutine);
        }
        notebookAlertRoutine = StartCoroutine(HideNotebookFakeError());
    }

    private bool IsTurkishWindowsLanguage()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        return (GetUserDefaultUILanguage() & 0x03ff) == 0x001f;
#else
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ||
            Application.systemLanguage == SystemLanguage.Turkish;
#endif
    }

    private IEnumerator HideNotebookFakeError()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, notebookAlertDuration));
        if (notebookAlertRoot != null)
        {
            notebookAlertRoot.SetActive(false);
        }
        activeWarningMessages = null;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        CloseFakeWarningWindows();
#endif
        notebookAlertRoutine = null;
    }

    private void UpdateFakeWarningFlicker()
    {
        if (notebookAlertRoot == null || !notebookAlertRoot.activeSelf || Time.unscaledTime < nextWarningFlickerTime)
        {
            return;
        }

        nextWarningFlickerTime = Time.unscaledTime + UnityEngine.Random.Range(0.045f, 0.13f);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        for (int i = 0; i < fakeWarningWindows.Length; i++)
        {
            fakeWarningVisible[i] = UnityEngine.Random.value > 0.28f;
            if (fakeWarningWindows[i] == IntPtr.Zero)
            {
                continue;
            }

            if (fakeWarningVisible[i])
            {
                int jitterX = UnityEngine.Random.Range(-5, 6);
                int jitterY = UnityEngine.Random.Range(-5, 6);
                SetWindowPos(fakeWarningWindows[i], playerWindow,
                    fakeWarningX[i] + jitterX, fakeWarningY[i] + jitterY,
                    fakeWarningWindowWidth, FakeWarningWindowHeight, SwpNoActivate | SwpShowWindow);
            }
            else
            {
                ShowWindow(fakeWarningWindows[i], SwHide);
            }
        }
#endif
    }

    private void UpdateNotebookAlarm()
    {
        if (alarmOverlay == null)
        {
            return;
        }

        if (gameController == null)
        {
            gameController = FindObjectOfType<GameControllerScript>();
        }

        bool alarmStarted = gameController != null && gameController.GameCustomer != null &&
            gameController.notebooks >= gameController.GameCustomer.SpoopModeActivatorNoteBookCount;
        if (!alarmStarted)
        {
            alarmTimer = 0f;
            alarmOverlay.enabled = false;
            return;
        }

        float interval = Mathf.Max(0.1f, alarmFlashInterval);
        alarmTimer += Time.unscaledDeltaTime;
        alarmOverlay.color = new Color(1f, 0f, 0f, alarmRedOpacity);
        alarmOverlay.enabled = Mathf.Repeat(alarmTimer, interval * 2f) < interval;
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private const int SwHide = 0;
    private const int SwShowNoActivate = 4;
    private const int HtTransparent = -1;
    private const int MaNoActivate = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader Header;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClassEx
    {
        public uint Size;
        public uint Style;
        public IntPtr WindowProcedure;
        public int ClassExtra;
        public int WindowExtra;
        public IntPtr Instance;
        public IntPtr Icon;
        public IntPtr Cursor;
        public IntPtr BackgroundBrush;
        public string MenuName;
        public string ClassName;
        public IntPtr SmallIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaintStruct
    {
        public IntPtr DeviceContext;
        public int Erase;
        public WindowRect PaintRectangle;
        public int Restore;
        public int IncrementalUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] Reserved;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr WindowProcedure(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr handle, out WindowRect rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);

    [DllImport("kernel32.dll")]
    private static extern ushort GetUserDefaultUILanguage();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterClassExW", SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WindowClassEx windowClass);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW", SetLastError = true)]
    private static extern IntPtr CreateWindowEx(uint extendedStyle, string className, string windowName, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyWindow(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr handle, int command);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr BeginPaint(IntPtr handle, out PaintStruct paint);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EndPaint(IntPtr handle, ref PaintStruct paint);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr DefWindowProc(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int StretchDIBits(IntPtr deviceContext, int xDest, int yDest, int destWidth, int destHeight,
        int xSource, int ySource, int sourceWidth, int sourceHeight, IntPtr bits, ref BitmapInfo bitmapInfo,
        uint usage, uint rasterOperation);

    [DllImport("user32.dll")]
    private static extern bool InvalidateRect(IntPtr handle, IntPtr rectangle, bool erase);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateSolidBrush(uint colorRef);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("gdi32.dll")]
    private static extern int SetBkMode(IntPtr deviceContext, int mode);

    [DllImport("gdi32.dll")]
    private static extern uint SetTextColor(IntPtr deviceContext, uint colorRef);

    [DllImport("user32.dll")]
    private static extern int FillRect(IntPtr deviceContext, ref WindowRect rect, IntPtr brush);

    [DllImport("user32.dll")]
    private static extern int FrameRect(IntPtr deviceContext, ref WindowRect rect, IntPtr brush);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "DrawTextW")]
    private static extern int DrawText(IntPtr deviceContext, string text, int length, ref WindowRect rect, uint format);

    private delegate bool EnumWindowsCallback(IntPtr handle, IntPtr parameter);

    private static IntPtr FindPlayerWindow()
    {
        IntPtr handle = Process.GetCurrentProcess().MainWindowHandle;
        if (handle != IntPtr.Zero)
        {
            return handle;
        }

        uint currentProcessId = (uint)Process.GetCurrentProcess().Id;
        IntPtr foundHandle = IntPtr.Zero;
        EnumWindows(delegate(IntPtr candidate, IntPtr parameter)
        {
            uint ownerProcessId;
            GetWindowThreadProcessId(candidate, out ownerProcessId);
            if (ownerProcessId == currentProcessId && IsWindowVisible(candidate))
            {
                foundHandle = candidate;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return foundHandle;
    }

    private IEnumerator ShrinkPlayerWindow()
    {
        originalScreenWidth = Screen.width;
        originalScreenHeight = Screen.height;
        originalFullScreenMode = Screen.fullScreenMode;
        originalWasWindowed = originalFullScreenMode == FullScreenMode.Windowed;

        playerWindow = FindPlayerWindow();
        for (int attempt = 0; playerWindow == IntPtr.Zero && attempt < 20; attempt++)
        {
            yield return new WaitForSecondsRealtime(0.1f);
            playerWindow = FindPlayerWindow();
        }

        WindowRect rect;
        if (playerWindow != IntPtr.Zero && GetWindowRect(playerWindow, out rect))
        {
            originalWindowX = rect.Left;
            originalWindowY = rect.Top;
            originalWindowWidth = rect.Right - rect.Left;
            originalWindowHeight = rect.Bottom - rect.Top;
            originalRectAvailable = true;
        }

        targetWindowWidth = Mathf.Max(320, Mathf.RoundToInt(originalScreenWidth * windowScale));
        targetWindowHeight = Mathf.Max(240, Mathf.RoundToInt(originalScreenHeight * windowScale));
        Screen.SetResolution(targetWindowWidth, targetWindowHeight, FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(0.75f);

        playerWindow = FindPlayerWindow();
        if (playerWindow != IntPtr.Zero && GetWindowRect(playerWindow, out rect))
        {
            windowBaseX = originalRectAvailable
                ? originalWindowX + (originalWindowWidth - targetWindowWidth) / 2
                : rect.Left + ((rect.Right - rect.Left) - targetWindowWidth) / 2;
            windowBaseY = originalRectAvailable
                ? originalWindowY + (originalWindowHeight - targetWindowHeight) / 2
                : rect.Top + ((rect.Bottom - rect.Top) - targetWindowHeight) / 2;
            windowReady = SetWindowPos(playerWindow, IntPtr.Zero, windowBaseX, windowBaseY, targetWindowWidth, targetWindowHeight, SwpNoZOrder | SwpNoActivate);
            if (!windowReady)
            {
                UnityEngine.Debug.LogWarning("SchoolBlur: Windows game penceresi boyutlandirilamadi. Win32 error=" + Marshal.GetLastWin32Error());
            }
            else
            {
                CreateFakeStopScreenWindow();
            }
        }
        else
        {
            UnityEngine.Debug.LogWarning("SchoolBlur: Windows oyun penceresi bulunamadi; pencere sarsintisi devre disi.");
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "SchoolBlur" && !restoringWindow)
        {
            if (notebookAlertRoutine != null)
            {
                StopCoroutine(notebookAlertRoutine);
                notebookAlertRoutine = null;
            }
            activeWarningMessages = null;
            if (notebookAlertRoot != null)
            {
                notebookAlertRoot.SetActive(false);
            }
            if (alarmOverlay != null)
            {
                alarmOverlay.enabled = false;
            }
            StartCoroutine(RestoreWindowAfterSceneChange());
        }
    }

    private IEnumerator RestoreWindowAfterSceneChange()
    {
        restoringWindow = true;
        RestorePlayerWindow();
        yield return null;
        if (originalWasWindowed && originalRectAvailable && playerWindow != IntPtr.Zero)
        {
            SetWindowPos(playerWindow, IntPtr.Zero, originalWindowX, originalWindowY, originalWindowWidth, originalWindowHeight, SwpNoZOrder | SwpNoActivate);
        }
        Destroy(gameObject);
    }

    private void RestorePlayerWindow()
    {
        CloseFakeStopScreenWindow();
        if (!windowReady && originalScreenWidth <= 0)
        {
            return;
        }

        Screen.SetResolution(originalScreenWidth, originalScreenHeight, originalFullScreenMode);
        if (originalWasWindowed && originalRectAvailable && playerWindow != IntPtr.Zero)
        {
            SetWindowPos(playerWindow, IntPtr.Zero, originalWindowX, originalWindowY, originalWindowWidth, originalWindowHeight, SwpNoZOrder | SwpNoActivate);
        }
        windowReady = false;
        windowWasShaking = false;
    }

    private void CreateFakeStopScreenWindow()
    {
        if (fakeStopScreen == null || fakeStopWindow != IntPtr.Zero)
        {
            return;
        }

        Color32[] pixels = fakeStopScreen.GetPixels32();
        fakeStopImageWidth = fakeStopScreen.width;
        fakeStopImageHeight = fakeStopScreen.height;
        fakeStopPixels = new byte[pixels.Length * 4];
        for (int i = 0; i < pixels.Length; i++)
        {
            int offset = i * 4;
            fakeStopPixels[offset] = pixels[i].b;
            fakeStopPixels[offset + 1] = pixels[i].g;
            fakeStopPixels[offset + 2] = pixels[i].r;
            fakeStopPixels[offset + 3] = 0;
        }
        fakeStopPixelsHandle = GCHandle.Alloc(fakeStopPixels, GCHandleType.Pinned);
        fakeStopBitmapInfo = new BitmapInfo
        {
            Header = new BitmapInfoHeader
            {
                Size = (uint)Marshal.SizeOf(typeof(BitmapInfoHeader)),
                Width = fakeStopImageWidth,
                Height = fakeStopImageHeight,
                Planes = 1,
                BitCount = 32,
                Compression = 0,
                SizeImage = (uint)fakeStopPixels.Length
            }
        };

        const string className = "SchoolBlurFakeStopScreenWindow";
        IntPtr instance = GetModuleHandle(null);
        if (!fakeStopWindowClassRegistered)
        {
            windowProcedure = DrawFakeStopScreenWindow;
            WindowClassEx windowClass = new WindowClassEx
            {
                Size = (uint)Marshal.SizeOf(typeof(WindowClassEx)),
                WindowProcedure = Marshal.GetFunctionPointerForDelegate(windowProcedure),
                Instance = instance,
                ClassName = className
            };
            if (RegisterClassEx(ref windowClass) == 0)
            {
                UnityEngine.Debug.LogWarning("SchoolBlur: Sahte mavi ekran penceresi olusturulamadi. Win32 error=" + Marshal.GetLastWin32Error());
                FreeFakeStopScreenPixels();
                return;
            }
            fakeStopWindowClassRegistered = true;
        }

        int left = GetSystemMetrics(76);
        int top = GetSystemMetrics(77);
        int width = GetSystemMetrics(78);
        int height = GetSystemMetrics(79);
        if (width <= 0 || height <= 0)
        {
            left = 0;
            top = 0;
            width = Screen.currentResolution.width;
            height = Screen.currentResolution.height;
        }
        fakeStopScreenLeft = left;
        fakeStopScreenTop = top;
        fakeStopScreenWidth = width;
        fakeStopScreenHeight = height;

        const uint wsPopup = 0x80000000;
        const uint wsExToolWindow = 0x00000080;
        const uint wsExNoActivate = 0x08000000;
        fakeStopWindow = CreateWindowEx(wsExToolWindow | wsExNoActivate, className, "", wsPopup,
            left, top, width, height, IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
        if (fakeStopWindow == IntPtr.Zero)
        {
            UnityEngine.Debug.LogWarning("SchoolBlur: Sahte mavi ekran penceresi acilamadi. Win32 error=" + Marshal.GetLastWin32Error());
            FreeFakeStopScreenPixels();
            return;
        }

        SetWindowPos(fakeStopWindow, playerWindow, left, top, width, height, SwpNoActivate | SwpShowWindow);
        ShowWindow(fakeStopWindow, SwShowNoActivate);
        InvalidateRect(fakeStopWindow, IntPtr.Zero, false);
        if (activeWarningMessages != null)
        {
            CreateFakeWarningWindows();
        }
    }

    private void CreateFakeWarningWindows()
    {
        if (fakeStopWindow == IntPtr.Zero || playerWindow == IntPtr.Zero || activeWarningMessages == null)
        {
            return;
        }

        fakeWarningWindowWidth = Mathf.Clamp(Mathf.RoundToInt(fakeStopScreenWidth * 0.13f), 170, 250);
        int sideInset = 8;
        fakeWarningX[0] = fakeStopScreenLeft + sideInset;
        fakeWarningX[1] = fakeStopScreenLeft + fakeStopScreenWidth - fakeWarningWindowWidth - sideInset;
        fakeWarningY[0] = fakeStopScreenTop + fakeStopScreenHeight / 2 - FakeWarningWindowHeight - 8;
        fakeWarningY[1] = fakeStopScreenTop + fakeStopScreenHeight / 2 + 8;

        const uint wsPopup = 0x80000000;
        const uint wsExToolWindow = 0x00000080;
        const uint wsExNoActivate = 0x08000000;
        const string className = "SchoolBlurFakeStopScreenWindow";
        IntPtr instance = GetModuleHandle(null);

        for (int i = 0; i < fakeWarningWindows.Length; i++)
        {
            if (fakeWarningWindows[i] == IntPtr.Zero)
            {
                fakeWarningWindows[i] = CreateWindowEx(wsExToolWindow | wsExNoActivate, className, "", wsPopup,
                    fakeWarningX[i], fakeWarningY[i], fakeWarningWindowWidth, FakeWarningWindowHeight,
                    IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
            }

            if (fakeWarningWindows[i] != IntPtr.Zero)
            {
                fakeWarningVisible[i] = true;
                SetWindowPos(fakeWarningWindows[i], playerWindow, fakeWarningX[i], fakeWarningY[i],
                    fakeWarningWindowWidth, FakeWarningWindowHeight, SwpNoActivate | SwpShowWindow);
                ShowWindow(fakeWarningWindows[i], SwShowNoActivate);
                InvalidateRect(fakeWarningWindows[i], IntPtr.Zero, false);
            }
        }
    }

    private static IntPtr DrawFakeStopScreenWindow(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam)
    {
        const uint wmPaint = 0x000F;
        const uint wmEraseBackground = 0x0014;
        const uint wmNcHitTest = 0x0084;
        const uint wmMouseActivate = 0x0021;
        if (message == wmEraseBackground)
        {
            return new IntPtr(1);
        }
        if (message == wmNcHitTest)
        {
            return new IntPtr(HtTransparent);
        }
        if (message == wmMouseActivate)
        {
            return new IntPtr(MaNoActivate);
        }

        if (message == wmPaint && Instance != null)
        {
            PaintStruct paint;
            IntPtr deviceContext = BeginPaint(handle, out paint);
            if (handle == Instance.fakeStopWindow && Instance.fakeStopPixelsHandle.IsAllocated)
            {
                int width = Instance.fakeStopScreenWidth;
                int height = Instance.fakeStopScreenHeight;
                StretchDIBits(deviceContext, 0, 0, width, height, 0, 0,
                    Instance.fakeStopImageWidth, Instance.fakeStopImageHeight,
                    Instance.fakeStopPixelsHandle.AddrOfPinnedObject(), ref Instance.fakeStopBitmapInfo, 0, 0x00CC0020);
            }
            else
            {
                int warningIndex = Array.IndexOf(Instance.fakeWarningWindows, handle);
                if (warningIndex >= 0)
                {
                    DrawFakeWarningWindow(deviceContext, warningIndex);
                }
            }
            EndPaint(handle, ref paint);
            return IntPtr.Zero;
        }

        return DefWindowProc(handle, message, wParam, lParam);
    }

    private static void DrawFakeWarningWindow(IntPtr deviceContext, int index)
    {
        if (Instance == null || Instance.activeWarningMessages == null ||
            index >= Instance.activeWarningMessages.Length || Instance.activeWarningTitle == null)
        {
            return;
        }

        IntPtr bodyBrush = CreateSolidBrush(0x00e7e9ee);
        IntPtr headerBrush = CreateSolidBrush(0x009e5005);
        IntPtr borderBrush = CreateSolidBrush(0x00202020);
        SetBkMode(deviceContext, 1);

        WindowRect panel = new WindowRect { Left = 0, Top = 0, Right = Instance.fakeWarningWindowWidth, Bottom = FakeWarningWindowHeight };
        WindowRect header = new WindowRect { Left = 1, Top = 1, Right = Instance.fakeWarningWindowWidth - 1, Bottom = 25 };
        WindowRect titleText = new WindowRect { Left = 5, Top = 1, Right = Instance.fakeWarningWindowWidth - 5, Bottom = 25 };
        WindowRect messageText = new WindowRect { Left = 8, Top = 29, Right = Instance.fakeWarningWindowWidth - 8, Bottom = FakeWarningWindowHeight - 4 };

        FillRect(deviceContext, ref panel, bodyBrush);
        FrameRect(deviceContext, ref panel, borderBrush);
        FillRect(deviceContext, ref header, headerBrush);
        SetTextColor(deviceContext, 0x00ffffff);
        DrawText(deviceContext, Instance.activeWarningTitle, Instance.activeWarningTitle.Length, ref titleText, 0x00000025);
        SetTextColor(deviceContext, 0x00000000);
        string message = Instance.activeWarningMessages[index];
        DrawText(deviceContext, message, message.Length, ref messageText, 0x00000015);

        DeleteObject(bodyBrush);
        DeleteObject(headerBrush);
        DeleteObject(borderBrush);
    }

    private void CloseFakeWarningWindows()
    {
        for (int i = 0; i < fakeWarningWindows.Length; i++)
        {
            if (fakeWarningWindows[i] != IntPtr.Zero)
            {
                DestroyWindow(fakeWarningWindows[i]);
                fakeWarningWindows[i] = IntPtr.Zero;
            }
            fakeWarningVisible[i] = false;
        }
    }

    private void CloseFakeStopScreenWindow()
    {
        CloseFakeWarningWindows();
        if (fakeStopWindow != IntPtr.Zero)
        {
            DestroyWindow(fakeStopWindow);
            fakeStopWindow = IntPtr.Zero;
        }
        FreeFakeStopScreenPixels();
    }

    private void FreeFakeStopScreenPixels()
    {
        if (fakeStopPixelsHandle.IsAllocated)
        {
            fakeStopPixelsHandle.Free();
        }
        fakeStopPixels = null;
    }
#endif
}
