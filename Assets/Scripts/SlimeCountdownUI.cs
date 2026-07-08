using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 史莱姆形态倒计时进度条 UI。
/// 参照 HealthBarUI 实现模式：World Space Canvas 挂在角色下方。
/// Fill 用 pivot(0,0.5) 实现自右向左缩进。仅在史莱姆形态时显示。
/// </summary>
[RequireComponent(typeof(Canvas))]
public class SlimeCountdownUI : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private DualFormController dualFormController;
    [SerializeField] private float totalDuration = 8f;

    [Header("Visuals")]
    [SerializeField] private Color barColor = new Color(0.3f, 0.7f, 1f, 1f);
    [SerializeField] private Color warnColor = new Color(1f, 0.6f, 0.1f, 1f);
    [SerializeField] private Color backColor = new Color(0.08f, 0.08f, 0.08f, 0.7f);
    [SerializeField] private Vector2 barSize = new Vector2(300f, 20f);

    [Header("Label")]
    [SerializeField] private bool showLabel = true;
    [SerializeField] private int labelFontSize = 16;
    [SerializeField] private Color labelColor = Color.white;

    private RectTransform fillRect;
    private Image fillImage;
    private Text labelText;
    private float maxFillWidth;
    private bool isUIBuilt;
    private bool wasSlimeFormLastFrame;

    private void Awake()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        EnsureUIBuilt();

        // 初始隐藏
        SetVisible(false);
    }

    private void Start()
    {
        if (dualFormController == null)
            dualFormController = GetComponentInParent<DualFormController>();
    }

    private void EnsureUIBuilt()
    {
        if (isUIBuilt) return;

        try
        {
            BuildUI();
            isUIBuilt = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SlimeCountdownUI] BuildUI failed: {e.Message}");
        }
    }

    private void BuildUI()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        Vector2 anchor = new Vector2(0.5f, 0.5f);
        Vector2 offset = Vector2.zero;

        // Background
        var bgGo = new GameObject("Background", typeof(RectTransform));
        bgGo.transform.SetParent(transform, false);
        bgGo.transform.localScale = Vector3.one;
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.pivot = new Vector2(0.5f, 0.5f);
        bgRt.anchorMin = anchor;
        bgRt.anchorMax = anchor;
        bgRt.sizeDelta = barSize;
        bgRt.anchoredPosition = offset;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = backColor;
        bgImg.raycastTarget = false;

        // Fill — pivot(0, 0.5) 让左边锁死，右边缩进
        Vector2 fillOffset = offset + new Vector2(-barSize.x * 0.5f, 0);
        var fillGo = new GameObject("Fill", typeof(RectTransform));
        fillGo.transform.SetParent(transform, false);
        fillGo.transform.localScale = Vector3.one;
        fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchorMin = anchor;
        fillRect.anchorMax = anchor;
        fillRect.sizeDelta = barSize;
        fillRect.anchoredPosition = fillOffset;
        fillImage = fillGo.AddComponent<Image>();
        fillImage.color = barColor;
        fillImage.raycastTarget = false;
        maxFillWidth = barSize.x;

        // Label
        if (showLabel)
        {
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(transform, false);
            labelText = labelGo.AddComponent<Text>();
            labelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            labelText.fontSize = labelFontSize;
            labelText.color = labelColor;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.raycastTarget = false;
            labelText.text = "";

            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.pivot = new Vector2(0.5f, 0.5f);
            labelRt.anchorMin = anchor;
            labelRt.anchorMax = anchor;
            labelRt.sizeDelta = new Vector2(barSize.x, barSize.y + 4);
            labelRt.anchoredPosition = offset;
        }
    }

    private void Update()
    {
        if (dualFormController == null || fillRect == null)
            return;

        bool isSlime = dualFormController.IsSlimeForm;

        if (isSlime != wasSlimeFormLastFrame)
        {
            SetVisible(isSlime);
            wasSlimeFormLastFrame = isSlime;
        }

        if (!isSlime) return;

        float progress = dualFormController.SlimeTimerProgress;

        var size = fillRect.sizeDelta;
        size.x = maxFillWidth * progress;
        fillRect.sizeDelta = size;

        // 颜色：低于 30% 渐变到橙色
        fillImage.color = Color.Lerp(warnColor, barColor, progress > 0.3f ? (progress - 0.3f) / 0.7f : 0f);

        if (labelText != null)
            labelText.text = $"{(progress * totalDuration):F1}s";
    }

    private void SetVisible(bool visible)
    {
        foreach (Transform child in transform)
            child.gameObject.SetActive(visible);
    }
}
