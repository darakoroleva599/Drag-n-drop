using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class InfiniteScroll : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private float itemWidth = 200f;
    [SerializeField] private float spacing = 10f;

    [SerializeField] private Button leftArrow;
    [SerializeField] private Button rightArrow;
    [SerializeField] private float scrollAmount = 300f;

    [SerializeField] private bool smoothScroll = true;
    [SerializeField] private float scrollSpeed = 10f;

    private List<RectTransform> items = new List<RectTransform>();
    private float totalContentWidth;
    private float viewportWidth;
    private RectTransform viewportRect;
    private Vector2 targetPosition;
    private bool isScrolling = false;

    void Start()
    {
        viewportRect = content.parent.GetComponent<RectTransform>();
        if (viewportRect != null)
        {
            viewportWidth = viewportRect.rect.width;
        }

        items.Clear();
        foreach (RectTransform child in content)
        {
            items.Add(child);
        }

        if (items.Count == 0)
        {
            return;
        }

        totalContentWidth = (itemWidth + spacing) * items.Count - spacing;

        content.sizeDelta = new Vector2(totalContentWidth, content.sizeDelta.y);

        leftArrow.onClick.RemoveAllListeners();
        rightArrow.onClick.RemoveAllListeners();

        leftArrow.onClick.AddListener(ScrollLeft);
        rightArrow.onClick.AddListener(ScrollRight);

        targetPosition = content.anchoredPosition;

        UpdateButtonsState();
    }

    void Update()
    {
        if (smoothScroll && isScrolling)
        {
            content.anchoredPosition = Vector2.Lerp(
                content.anchoredPosition,
                targetPosition,
                Time.deltaTime * scrollSpeed
            );

            if (Vector2.Distance(content.anchoredPosition, targetPosition) < 0.1f)
            {
                content.anchoredPosition = targetPosition;
                isScrolling = false;
                UpdateButtonsState();
            }
        }
    }

    void ScrollLeft()
    {
        if (content == null || isScrolling) return;

        targetPosition = content.anchoredPosition;
        targetPosition.x += scrollAmount;

        if (targetPosition.x > 0)
        {
            targetPosition.x = 0;
        }

        StartScroll();
    }

    void ScrollRight()
    {
        if (content == null || isScrolling) return;

        targetPosition = content.anchoredPosition;
        targetPosition.x -= scrollAmount; 

        float maxScroll = Mathf.Max(0, totalContentWidth - viewportWidth);
        if (targetPosition.x < -maxScroll)
        {
            targetPosition.x = -maxScroll;
        }

        StartScroll();
    }

    void StartScroll()
    {
        if (smoothScroll)
        {
            isScrolling = true;
        }
        else
        {
            content.anchoredPosition = targetPosition;
            UpdateButtonsState();
        }
    }

    void UpdateButtonsState()
    {
        if (content == null || leftArrow == null || rightArrow == null) return;

        float currentPosX = content.anchoredPosition.x;
        float maxScroll = Mathf.Max(0, totalContentWidth - viewportWidth);

        leftArrow.interactable = currentPosX < 0;
        rightArrow.interactable = Mathf.Abs(currentPosX) < maxScroll - 0.1f;

        UpdateButtonVisual(leftArrow, leftArrow.interactable);
        UpdateButtonVisual(rightArrow, rightArrow.interactable);
    }

    void UpdateButtonVisual(Button button, bool isActive)
    {
        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            Color color = buttonImage.color;
            color.a = isActive ? 1f : 0.3f;
            buttonImage.color = color;
        }
    }

    public void ForceUpdateButtons()
    {
        UpdateButtonsState();
    }

    void OnValidate()
    {
        if (content == null)
        {
            GameObject scrollView = GameObject.Find("Scroll View");
            if (scrollView != null)
            {
                Transform viewport = scrollView.transform.Find("Viewport");
                if (viewport != null)
                {
                    content = viewport.Find("Content") as RectTransform;
                }
            }
        }
    }

    public void ResetToStart()
    {
        content.anchoredPosition = Vector2.zero;
        targetPosition = Vector2.zero;
        isScrolling = false;
        UpdateButtonsState();
    }

    public bool IsAtRightEnd()
    {
        if (content == null || viewportWidth == 0) return false;
        float maxScroll = Mathf.Max(0, totalContentWidth - viewportWidth);
        return Mathf.Abs(content.anchoredPosition.x) >= maxScroll - 0.1f;
    }

    public bool IsAtLeftEnd()
    {
        if (content == null) return false;
        return content.anchoredPosition.x >= -0.1f;
    }
}