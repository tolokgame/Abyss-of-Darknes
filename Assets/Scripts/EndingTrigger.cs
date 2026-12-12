using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Starts a one-time, full-screen scrolling-credits ending when the player enters.</summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class EndingTrigger : MonoBehaviour
{
    [Header("Credits")]
    [TextArea(5, 20)]
    [SerializeField] private string creditsText = "Дякуємо за гру!";
    [SerializeField] private Font customFont; // Можна задати свій шрифт в інспекторі
    [SerializeField, Min(1f)] private float scrollSpeed = 50f;
    [SerializeField, Min(1f)] private int fontSize = 36;
    [SerializeField] private Color fontColor = Color.white;

    [Header("Ending Music")]
    [SerializeField] private AudioClip endingMusic;
    [SerializeField] private bool playEndingMusic = true;
    [SerializeField] private bool loopEndingMusic = true;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float delayBeforeFade = 0.5f;
    [SerializeField, Min(0f)] private float fadeDuration = 2f;

    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    private static bool hasStarted;
    private bool started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRunGuard()
    {
        hasStarted = false;
    }

    private void Awake()
    {
        // Гарантуємо, що колайдер завжди працює як тригер
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void Reset()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(4f, 4f, 4f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (started || hasStarted || !IsPlayer(other))
            return;

        started = true;
        hasStarted = true;
        StartCoroutine(PlayEnding());
    }

    private bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        return !string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag);
    }

    private IEnumerator PlayEnding()
    {
        EndingScreen screen = CreateEndingScreen();

        DisableOtherGameScripts();
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        StartEndingMusic();

        if (delayBeforeFade > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeFade);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            screen.SetBlackAlpha(fadeDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        screen.SetBlackAlpha(1f);
        screen.ShowCredits();

        // Оскільки pivot зверху (1f), текст закінчить прокрутку, коли підніметься на ViewHeight + CreditsHeight
        while (screen.CreditsRect.anchoredPosition.y < screen.ViewHeight + screen.CreditsHeight)
        {
            screen.CreditsRect.anchoredPosition += Vector2.up * (scrollSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    private void DisableOtherGameScripts()
    {
        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null || behaviour == this)
                continue;

            string assemblyName = behaviour.GetType().Assembly.GetName().Name;
            if (assemblyName != "UnityEngine.UI" && assemblyName != "UnityEngine.EventSystems")
                behaviour.enabled = false;
        }
    }

    private void StartEndingMusic()
    {
        if (!playEndingMusic || endingMusic == null)
            return;

        GameObject musicObject = new GameObject("Ending Music");
        AudioSource source = musicObject.AddComponent<AudioSource>();
        source.clip = endingMusic;
        source.loop = loopEndingMusic;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        source.Play();
    }

    private EndingScreen CreateEndingScreen()
    {
        GameObject canvasObject = new GameObject("Ending Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // Примусово оновлюємо Canvas, щоб отримати актуальний scaleFactor
        Canvas.ForceUpdateCanvases();

        float viewWidth = Screen.width / Mathf.Max(canvas.scaleFactor, 0.01f);
        float viewHeight = Screen.height / Mathf.Max(canvas.scaleFactor, 0.01f);

        GameObject blackObject = new GameObject("Black Fade", typeof(RectTransform), typeof(Image));
        blackObject.transform.SetParent(canvasObject.transform, false);
        RectTransform blackRect = blackObject.GetComponent<RectTransform>();
        blackRect.anchorMin = Vector2.zero;
        blackRect.anchorMax = Vector2.one;
        blackRect.offsetMin = Vector2.zero;
        blackRect.offsetMax = Vector2.zero;

        Image blackImage = blackObject.GetComponent<Image>();
        blackImage.color = Color.black;
        blackImage.raycastTarget = false;

        GameObject textObject = new GameObject("Credits", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();

        // Прив'язка до нижнього краю екрана, але pivot зверху тексту — він одразу готовий виїжджати
        textRect.anchorMin = new Vector2(0.1f, 0f);
        textRect.anchorMax = new Vector2(0.9f, 0f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;

        Text text = textObject.GetComponent<Text>();
        text.text = creditsText;
        text.font = customFont != null ? customFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = fontColor;
        text.alignment = TextAnchor.UpperCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.enabled = false;

        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, viewWidth * 0.8f);
        float preferredHeight = text.preferredHeight;
        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, preferredHeight);

        return new EndingScreen(blackImage, text, textRect, preferredHeight, viewHeight);
    }

    private sealed class EndingScreen
    {
        public readonly RectTransform CreditsRect;
        public readonly float CreditsHeight;
        public readonly float ViewHeight;
        private readonly Image blackImage;
        private readonly Text creditsText;

        public EndingScreen(Image image, Text text, RectTransform rect, float height, float viewHeight)
        {
            blackImage = image;
            creditsText = text;
            CreditsRect = rect;
            CreditsHeight = height;
            ViewHeight = viewHeight;
            SetBlackAlpha(0f);
        }

        public void ShowCredits() => creditsText.enabled = true;

        public void SetBlackAlpha(float alpha)
        {
            Color color = blackImage.color;
            color.a = alpha;
            blackImage.color = color;
        }
    }
}





/*using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Starts a one-time, full-screen scrolling-credits ending when the player enters.</summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class EndingTrigger : MonoBehaviour
{
    [Header("Credits")]
    [TextArea(5, 20)]
    [SerializeField] private string creditsText = "Дякуємо за гру!";
    [SerializeField, Min(1f)] private float scrollSpeed = 50f;
    [SerializeField, Min(1f)] private int fontSize = 36;
    [SerializeField] private Color fontColor = Color.white;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float delayBeforeFade = 0.5f;
    [SerializeField, Min(0f)] private float fadeDuration = 2f;

    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    private static bool hasStarted;
    private bool started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRunGuard()
    {
        hasStarted = false;
    }

    private void Reset()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(4f, 4f, 4f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (started || hasStarted || !IsPlayer(other))
            return;

        started = true;
        hasStarted = true;
        StartCoroutine(PlayEnding());
    }

    private bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        return !string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag);
    }

    private IEnumerator PlayEnding()
    {
        EndingScreen screen = CreateEndingScreen();
        DisableOtherGameScripts();

        if (delayBeforeFade > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeFade);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            screen.SetBlackAlpha(fadeDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        screen.SetBlackAlpha(1f);
        screen.ShowCredits();
        while (screen.CreditsRect.anchoredPosition.y < screen.ViewHeight + screen.CreditsHeight)
        {
            screen.CreditsRect.anchoredPosition += Vector2.up * (scrollSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    private EndingScreen CreateEndingScreen()
    {
        GameObject canvasObject = new GameObject("Ending Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        float viewWidth = Screen.width / Mathf.Max(canvas.scaleFactor, 0.01f);
        float viewHeight = Screen.height / Mathf.Max(canvas.scaleFactor, 0.01f);

        GameObject blackObject = new GameObject("Black Fade", typeof(RectTransform), typeof(Image));
        blackObject.transform.SetParent(canvasObject.transform, false);
        RectTransform blackRect = blackObject.GetComponent<RectTransform>();
        blackRect.anchorMin = Vector2.zero;
        blackRect.anchorMax = Vector2.one;
        blackRect.offsetMin = Vector2.zero;
        blackRect.offsetMax = Vector2.zero;
        Image blackImage = blackObject.GetComponent<Image>();
        blackImage.color = Color.black;
        blackImage.raycastTarget = false;

        GameObject textObject = new GameObject("Credits", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.1f, 0f);
        textRect.anchorMax = new Vector2(0.9f, 0f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.anchoredPosition = new Vector2(0f, -viewHeight);

        Text text = textObject.GetComponent<Text>();
        text.text = creditsText;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.color = fontColor;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.enabled = false;
        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, viewWidth * 0.8f);
        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewHeight, text.preferredHeight));

        return new EndingScreen(blackImage, text, textRect, textRect.rect.height, viewHeight);
    }

    private void DisableOtherGameScripts()
    {
        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null || behaviour == this)
                continue;

            string assemblyName = behaviour.GetType().Assembly.GetName().Name;
            if (assemblyName != "UnityEngine.UI" && assemblyName != "UnityEngine.EventSystems")
                behaviour.enabled = false;
        }
    }

    private sealed class EndingScreen
    {
        public readonly RectTransform CreditsRect;
        public readonly float CreditsHeight;
        public readonly float ViewHeight;
        private readonly Image blackImage;
        private readonly Text creditsText;

        public EndingScreen(Image image, Text text, RectTransform rect, float height, float viewHeight)
        {
            blackImage = image;
            creditsText = text;
            CreditsRect = rect;
            CreditsHeight = height;
            ViewHeight = viewHeight;
            SetBlackAlpha(0f);
        }

        public void ShowCredits()
        {
            creditsText.enabled = true;
        }

        public void SetBlackAlpha(float alpha)
        {
            Color color = blackImage.color;
            color.a = alpha;
            blackImage.color = color;
        }
    }
}
*/
