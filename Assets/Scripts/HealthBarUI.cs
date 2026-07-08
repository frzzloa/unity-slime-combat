using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// 血条 UI - 修复版本
/// 
/// 核心修复：
/// 1. Background 和 Fill 使用相同的锚点和基准位置
/// 2. Fill 的 pivot 设置为 (1, 0.5)，这样缩小时从右边缩进
/// 3. Background 和 Fill 初始大小相同，确保完全重合
/// 4. 只修改 Fill 的 sizeDelta.x 来实现缩短效果
/// </summary>
[RequireComponent(typeof(Canvas))]
public class HealthBarUI : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private HealthComponent healthComponent;

    [Header("Position")]
    [SerializeField] private Vector2 barAnchor = new Vector2(0.5f, 0.5f);  // 屏幕中心为锚点
    [SerializeField] private Vector2 barOffset = new Vector2(0f, 0f);

    [Header("Visuals")]
    [SerializeField] private float animationDuration = 0.3f;
    [SerializeField] private Color fullColor = new Color(0.2f, 0.85f, 0.2f);
    [SerializeField] private Color halfColor = new Color(1f, 0.85f, 0.1f);
    [SerializeField] private Color lowColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] private Color backColor = new Color(0.08f, 0.08f, 0.08f, 0.7f);
    [SerializeField] private Vector2 barSize = new Vector2(300f, 30f);

    private RectTransform fillRect;
    private Image fillImage;
    private Image backgroundImage;
    private bool isUIBuilt = false;
    
    private float maxFillWidth;
    private Coroutine animationCoroutine;
    
    // 记录当前动画的目标值，用于计算下一个动画的起点
    private float currentTargetFill = 1f;

    void Awake()
    {
        EnsureUIBuilt();
    }

    void OnEnable()
    {
        if (!isUIBuilt)
        {
            EnsureUIBuilt();
        }
    }

    void EnsureUIBuilt()
    {
        if (isUIBuilt) return;

        try
        {
            BuildUI();
            isUIBuilt = true;
            Debug.Log($"[HealthBarUI] UI built successfully on {gameObject.name}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[HealthBarUI] Failed to build UI: {e.Message}\n{e.StackTrace}");
        }
    }

    void BuildUI()
    {
        // 清理旧的 UI 元素
        int childCount = transform.childCount;
        for (int i = childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        // ========== 关键修复 ==========
        // Background：完整的血条底色
        // 大小：barSize（例如 300x30）
        // 位置：通过 barAnchor 和 barOffset 确定
        // Pivot：(0.5, 0.5) - 中心对齐
        backgroundImage = MakeImage("Background", backColor, barSize, barAnchor, new Vector2(0.5f, 0.5f), barOffset);

        // Fill：绿色血条
        // 初始大小：barSize（与背景相同）
        // Pivot：(0.0, 0.5) - 这样左边锁定，右边随宽度减小，视觉上从右边消失
        // Position：需要调整以确保两者左边对齐
        // Background pivot (0.5, 0.5) 的左边在 -barSize.x/2
        // Fill pivot (0, 0.5) 的左边在 0
        // 所以 Fill 需要左移 barSize.x/2，以使两者左边对齐
        Vector2 fillOffset = barOffset + new Vector2(-barSize.x * 0.5f, 0);
        fillImage = MakeImage("Fill", fullColor, barSize, barAnchor, new Vector2(0f, 0.5f), fillOffset);
        fillRect = fillImage.gameObject.GetComponent<RectTransform>();
        
        // 记录最大宽度（完整状态下的宽度）
        maxFillWidth = barSize.x;

        Debug.Log($"[HealthBarUI] BuildUI complete: maxFillWidth={maxFillWidth}, fillOffset={fillOffset}");
    }

    Image MakeImage(string name, Color color, Vector2 size,
        Vector2 anchor, Vector2 pivot, Vector2 anchoredPos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one;

        var rt = go.GetComponent<RectTransform>();
        rt.pivot = pivot;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;

        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    void Start()
    {
        if (!isUIBuilt)
        {
            EnsureUIBuilt();
            if (!isUIBuilt) return;
        }

        if (healthComponent == null)
            healthComponent = GetComponentInParent<HealthComponent>();

        if (healthComponent != null)
        {
            healthComponent.OnHealthChanged.AddListener(OnHealthChanged);
            healthComponent.OnDeath.AddListener(OnDeath);

            if (fillRect != null)
            {
                float currentFill = (float)healthComponent.CurrentHealth / healthComponent.MaxHealth;
                UpdateFillBarImmediate(currentFill);
                currentTargetFill = currentFill;  // 初始化目标值
                Debug.Log($"[HealthBarUI] Started: Health {healthComponent.CurrentHealth}/{healthComponent.MaxHealth}");
            }
        }
    }

    void OnHealthChanged(int current, int max)
    {
        float targetFill = (float)current / max;
        Debug.Log($"[HealthBarUI] Health changed: {current}/{max}, fill={targetFill:F3}");
        
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }
        
        animationCoroutine = StartCoroutine(AnimateToFill(targetFill));
    }

    IEnumerator AnimateToFill(float targetFill)
    {
        if (fillRect == null) yield break;

        // 从上一个目标值开始（不是从当前宽度，因为那可能是中间动画值）
        float startFill = currentTargetFill;
        float elapsed = 0f;

        Debug.Log($"[HealthBarUI] Animation: from {startFill:F3} to {targetFill:F3}");

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);
            float currentFill = Mathf.Lerp(startFill, targetFill, t);

            UpdateFillBarImmediate(currentFill);
            yield return null;
        }

        // 确保最终值完全精确，并更新目标值
        UpdateFillBarImmediate(targetFill);
        currentTargetFill = targetFill;
        Debug.Log($"[HealthBarUI] Animation complete. Final fill: {targetFill:F3}");
    }

    void UpdateFillBarImmediate(float fillPercent)
    {
        if (fillRect == null) return;

        // 修改宽度：fillPercent=1 时为 maxFillWidth，fillPercent=0 时为 0
        var newSizeDelta = fillRect.sizeDelta;
        newSizeDelta.x = maxFillWidth * Mathf.Clamp01(fillPercent);
        fillRect.sizeDelta = newSizeDelta;

        // 颜色变化
        if (fillPercent > 0.5f)
        {
            fillImage.color = Color.Lerp(halfColor, fullColor, (fillPercent - 0.5f) * 2f);
        }
        else
        {
            fillImage.color = Color.Lerp(lowColor, halfColor, fillPercent * 2f);
        }
    }

    void OnDeath()
    {
        if (fillRect != null)
        {
            Debug.Log("[HealthBarUI] Enemy died");
            if (animationCoroutine != null)
            {
                StopCoroutine(animationCoroutine);
            }
            animationCoroutine = StartCoroutine(AnimateToFill(0f));
        }
    }
}
