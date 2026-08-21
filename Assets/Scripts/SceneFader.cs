using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cortina de fade global usada em trocas de cena e no desmaio da Player.
// Ela se cria sozinha antes da primeira cena carregar e sobrevive aos LoadScene,
// entao nenhuma cena precisa de setup manual no Inspector.
[DisallowMultipleComponent]
public class SceneFader : MonoBehaviour
{
    public const float DefaultFadeDuration = 0.6f;

    public static SceneFader Instance { get; private set; }

    private CanvasGroup canvasGroup;
    private Image fadeImage;

    public bool IsTransitioning { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
        {
            return;
        }

        GameObject go = new GameObject("~SceneFader");
        go.AddComponent<SceneFader>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void BuildOverlay()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Bem acima de qualquer HUD/menu para a cortina cobrir tudo.
        canvas.sortingOrder = 32000;

        gameObject.AddComponent<GraphicRaycaster>();

        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        GameObject imageObject = new GameObject("Fade", typeof(RectTransform));
        imageObject.transform.SetParent(transform, false);

        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        fadeImage = imageObject.AddComponent<Image>();
        fadeImage.color = Color.black;
        fadeImage.raycastTarget = true;
    }

    public void SetColor(Color color)
    {
        if (fadeImage != null)
        {
            fadeImage.color = color;
        }
    }

    // Escurece a tela e mantem preto (nao volta sozinho).
    public Coroutine FadeOut(float duration = DefaultFadeDuration)
    {
        return StartCoroutine(FadeRoutine(1f, duration));
    }

    // Clareia a tela a partir do estado atual.
    public Coroutine FadeIn(float duration = DefaultFadeDuration)
    {
        return StartCoroutine(FadeRoutine(0f, duration));
    }

    /// <summary>
    /// Escurece, troca de cena e clareia novamente.
    /// </summary>
    /// <param name="onBeforeLoad">Executado com a tela ja preta, logo antes do carregamento.</param>
    public void TransitionToScene(
        string sceneName,
        float fadeOutDuration = DefaultFadeDuration,
        float holdDuration = 0f,
        float fadeInDuration = DefaultFadeDuration,
        Action onBeforeLoad = null)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[SceneFader] Nome de cena vazio, transicao ignorada.");
            return;
        }

        if (IsTransitioning)
        {
            return;
        }

        StartCoroutine(TransitionRoutine(sceneName, fadeOutDuration, holdDuration, fadeInDuration, onBeforeLoad));
    }

    private IEnumerator TransitionRoutine(
        string sceneName,
        float fadeOutDuration,
        float holdDuration,
        float fadeInDuration,
        Action onBeforeLoad)
    {
        IsTransitioning = true;

        yield return FadeRoutine(1f, fadeOutDuration);

        if (holdDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(holdDuration);
        }

        onBeforeLoad?.Invoke();

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
        if (load == null)
        {
            Debug.LogError($"[SceneFader] Nao foi possivel carregar '{sceneName}'. Ela esta em Build Settings?");
            yield return FadeRoutine(0f, fadeInDuration);
            IsTransitioning = false;
            yield break;
        }

        while (!load.isDone)
        {
            yield return null;
        }

        // Deixa a nova cena desenhar um frame antes de revelar (evita flash de camera fora de posicao).
        yield return null;
        yield return new WaitForEndOfFrame();

        yield return FadeRoutine(0f, fadeInDuration);

        IsTransitioning = false;
    }

    private IEnumerator FadeRoutine(float targetAlpha, float duration)
    {
        // Bloqueia cliques enquanto a cortina estiver visivel.
        canvasGroup.blocksRaycasts = true;

        float startAlpha = canvasGroup.alpha;

        if (duration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                // Tempo real: o fade continua mesmo com Time.timeScale = 0.
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
        }

        canvasGroup.blocksRaycasts = canvasGroup.alpha > 0.01f;
    }
}