using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Handles smooth hover, focus, and click visual feedback plus UI audio triggers on menu buttons.
/// </summary>
public class MenuButtonEffects : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private MainMenuController menuController;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image accentBar;
    [SerializeField] private Text label;

    [Header("Styling")]
    [SerializeField] private float hoverScale = 1.04f;
    [SerializeField] private float pressScale = 0.97f;
    [SerializeField] private float transitionSpeed = 14f;
    [SerializeField] private Color normalBackground = new Color(0.08f, 0.075f, 0.06f, 0.72f);
    [SerializeField] private Color hoverBackground = new Color(0.18f, 0.16f, 0.10f, 0.92f);
    [SerializeField] private Color normalText = new Color(0.82f, 0.79f, 0.68f, 1f);
    [SerializeField] private Color hoverText = new Color(1f, 0.96f, 0.80f, 1f);
    [SerializeField] private Color normalAccent = new Color(0.78f, 0.66f, 0.34f, 0.25f);
    [SerializeField] private Color hoverAccent = new Color(0.96f, 0.84f, 0.45f, 1f);

    private bool isHovered;
    private bool isPressed;
    private bool isSelected;
    private Vector3 targetScale = Vector3.one;
    private Button cachedButton;

    private void Awake()
    {
        cachedButton = GetComponent<Button>();
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
        if (label == null) label = GetComponentInChildren<Text>();
        if (menuController == null) menuController = GetComponentInParent<MainMenuController>();

        if (cachedButton != null)
        {
            cachedButton.onClick.AddListener(HandleClick);
        }
    }

    private void OnDestroy()
    {
        if (cachedButton != null)
        {
            cachedButton.onClick.RemoveListener(HandleClick);
        }
    }

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = Vector3.one;
        ApplyImmediateVisuals();
    }

    private void Update()
    {
        bool active = (cachedButton == null || cachedButton.interactable) && (isHovered || isSelected);
        float desiredScale = isPressed ? pressScale : (active ? hoverScale : 1f);
        targetScale = Vector3.one * desiredScale;

        float t = Time.unscaledDeltaTime * transitionSpeed;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);

        if (backgroundImage != null)
            backgroundImage.color = Color.Lerp(backgroundImage.color, active ? hoverBackground : normalBackground, t);

        if (label != null)
            label.color = Color.Lerp(label.color, active ? hoverText : normalText, t);

        if (accentBar != null)
            accentBar.color = Color.Lerp(accentBar.color, active ? hoverAccent : normalAccent, t);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        if (cachedButton == null || cachedButton.interactable)
        {
            menuController?.PlayHoverSfx();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!isSelected && (cachedButton == null || cachedButton.interactable))
        {
            menuController?.PlayHoverSfx();
        }
        isSelected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }

    private void HandleClick()
    {
        menuController?.PlayClickSfx();
    }

    private void ApplyImmediateVisuals()
    {
        if (backgroundImage != null) backgroundImage.color = normalBackground;
        if (label != null) label.color = normalText;
        if (accentBar != null) accentBar.color = normalAccent;
    }
}
