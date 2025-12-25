using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[ExecuteInEditMode]
public enum BlockStructure
{
    TextInput,
    FormulaEn,
    ImageDisplay,
    Custom
}

public enum FormulaType
{
    Up,
    Down
}

public class BlockController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField]
    private Vector2 _blockSize = new Vector2(100, 15);

    [SerializeField]
    private Vector2Int gridPosition;

    [SerializeField]
    private string hashIndex = "#0000";

    [SerializeField]
    private BlockStructure _structureType;

    [SerializeField]
    private string _internalText = "Новый текст";

    [SerializeField]
    private FormulaType _formulaType;

    [SerializeField]
    private string _formulaValue1 = "1";

    [SerializeField]
    private string _formulaValue2 = "2";

    [SerializeField]
    private Sprite _blockSprite;

    [SerializeField]
    private GameObject textInputStructure;

    [SerializeField]
    private GameObject formulaStructure;

    [SerializeField]
    private GameObject imageDisplayStructure;

    [SerializeField]
    private List<GameObject> customStructures = new List<GameObject>();

    [SerializeField]
    private TextMeshProUGUI formulaText;

    [SerializeField]
    private Dropdown blockTypeDropdown;

    [SerializeField]
    private Button createButton;

    [SerializeField]
    private TextMeshProUGUI textInputText;

    [SerializeField]
    private Image imageDisplayImage;

    private const float TEXT_ELEMENT_SIZE_MULTIPLIER = 2f;
    private const float TEXT_ELEMENT_SIZE_OFFSET = -10f;
    private const float IMAGE_SIZE_MULTIPLIER = 1.5f;
    private const float IMAGE_SIZE_OFFSET = -10f;

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Image _backgroundImage;
    private LayoutElement _layoutElement;

    private LevelController levelController;
    private LevelCompletionChecker levelCompletionChecker;

    private bool isInitialized = false;
    private BlockStructure _lastStructureType;

    private string _lastInternalText;
    private FormulaType _lastFormulaType;
    private string _lastFormulaValue1;
    private string _lastFormulaValue2;
    private Sprite _lastBlockSprite;

    private bool _isInitializing = false;

    private bool isDragging = false;
    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Vector2 originalAnchoredPosition;
    private Canvas canvas;
    private RectTransform canvasRect;
    private Camera uiCamera;
    private Transform dragParent;

    [SerializeField]
    private float snapDistance = 50f;

#if UNITY_EDITOR
    private static Dictionary<string, BlockData> _editorBlockData = new Dictionary<string, BlockData>();
    
    [System.Serializable]
    private class BlockData
    {
        public string internalText;
        public FormulaType formulaType;
        public string formulaValue1;
        public string formulaValue2;
        public Sprite blockSprite;
        public Vector2 blockSize;
        public BlockStructure structureType;
    }
    
    private string _blockId;
#endif

    public Vector2 blockSize
    {
        get { return _blockSize; }
        set
        {
            if (_blockSize != value)
            {
                _blockSize = value;
                ApplyBlockSize();

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public BlockStructure structureType
    {
        get { return _structureType; }
        set
        {
            if (_structureType != value)
            {
                _structureType = value;
                if (isInitialized)
                {
                    UpdateStructure();
                }

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public string internalText
    {
        get { return _internalText; }
        set
        {
            if (_internalText != value)
            {
                _internalText = value;
                if (isInitialized && _structureType == BlockStructure.TextInput)
                {
                    UpdateActiveStructureContent();
                }

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public FormulaType formulaType
    {
        get { return _formulaType; }
        set
        {
            if (_formulaType != value)
            {
                _formulaType = value;
                if (isInitialized && _structureType == BlockStructure.FormulaEn)
                {
                    UpdateActiveStructureContent();
                }

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public string formulaValue1
    {
        get { return _formulaValue1; }
        set
        {
            if (_formulaValue1 != value)
            {
                _formulaValue1 = value;
                if (isInitialized && _structureType == BlockStructure.FormulaEn)
                {
                    UpdateActiveStructureContent();
                }

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public string formulaValue2
    {
        get { return _formulaValue2; }
        set
        {
            if (_formulaValue2 != value)
            {
                _formulaValue2 = value;
                if (isInitialized && _structureType == BlockStructure.FormulaEn)
                {
                    UpdateActiveStructureContent();
                }

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public Sprite blockSprite
    {
        get { return _blockSprite; }
        set
        {
            if (_blockSprite != value)
            {
                _blockSprite = value;
                if (isInitialized && _structureType == BlockStructure.ImageDisplay)
                {
                    UpdateActiveStructureContent();
                }

#if UNITY_EDITOR
                SaveBlockData();
#endif
            }
        }
    }

    public RectTransform rectTransform
    {
        get
        {
            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();
            return _rectTransform;
        }
    }

    public CanvasGroup canvasGroup
    {
        get
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            return _canvasGroup;
        }
    }

    public Image backgroundImage
    {
        get
        {
            if (_backgroundImage == null)
                _backgroundImage = GetComponent<Image>();
            return _backgroundImage;
        }
    }

    public LayoutElement layoutElement
    {
        get
        {
            if (_layoutElement == null)
                _layoutElement = GetComponent<LayoutElement>();
            return _layoutElement;
        }
    }

    private void Awake()
    {
        if (_isInitializing) return;
        _isInitializing = true;

        Initialize();
    }

    private void Start()
    {
        if (Application.isPlaying)
        {
            InitializeUI();

            CheckDragDropComponents();

            GetUICamera();

            CreateDragParent();

            FindLevelCompletionChecker();

#if UNITY_EDITOR
            LoadBlockData();
#endif
        }
    }

    private void FindLevelCompletionChecker()
    {
        levelCompletionChecker = FindObjectOfType<LevelCompletionChecker>();
    }

    private void GetUICamera()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvasRect = canvas.GetComponent<RectTransform>();
            uiCamera = canvas.worldCamera;

            if (uiCamera == null)
            {
                uiCamera = Camera.main;
            }
        }
    }

    private void CreateDragParent()
    {
        if (canvas == null) return;

        GameObject dragParentObj = new GameObject("DragParent");
        dragParentObj.transform.SetParent(canvas.transform, false);
        dragParentObj.transform.SetAsLastSibling();

        RectTransform dragParentRT = dragParentObj.AddComponent<RectTransform>();
        dragParentRT.anchorMin = Vector2.zero;
        dragParentRT.anchorMax = Vector2.one;
        dragParentRT.sizeDelta = Vector2.zero;
        dragParentRT.pivot = new Vector2(0.5f, 0.5f);
        dragParentRT.anchoredPosition = Vector2.zero;

        dragParent = dragParentObj.transform;
    }

    private void CheckDragDropComponents()
    {
        if (GetComponent<Image>() == null)
        {
        }

        if (GetComponent<CanvasGroup>() == null)
        {
        }

        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            GraphicRaycaster raycaster = parentCanvas.GetComponent<GraphicRaycaster>();
            if (raycaster == null)
            {
            }
        }
    }

    private void Initialize()
    {
        if (isInitialized) return;

        try
        {
#if UNITY_EDITOR
            _blockId = gameObject.GetInstanceID().ToString();
            LoadBlockData();
#endif

            _lastStructureType = _structureType;
            _lastInternalText = _internalText;
            _lastFormulaType = _formulaType;
            _lastFormulaValue1 = _formulaValue1;
            _lastFormulaValue2 = _formulaValue2;
            _lastBlockSprite = _blockSprite;

            levelController = FindObjectOfType<LevelController>();

            FindChildElements();

            ApplyBlockSize();

            if (!gameObject.name.Contains("(Clone)"))
            {
                UpdateStructure();
            }

            isInitialized = true;
        }
        catch (System.Exception ex)
        {
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private void FindChildElements()
    {
        if (textInputStructure != null && textInputText == null)
        {
            textInputText = textInputStructure.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (formulaStructure != null && formulaText == null)
        {
            formulaText = formulaStructure.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (imageDisplayStructure != null && imageDisplayImage == null)
        {
            imageDisplayImage = imageDisplayStructure.GetComponentInChildren<Image>(true);
        }
    }

    private void InitializeUI()
    {
        if (blockTypeDropdown != null)
        {
            UpdateBlockTypeDropdown();
            blockTypeDropdown.onValueChanged.AddListener(OnBlockTypeSelected);
        }

        if (createButton != null)
        {
            createButton.onClick.AddListener(CreateNewStructure);
        }
    }

#if UNITY_EDITOR
    private void SaveBlockData()
    {
        if (!Application.isPlaying && _blockId != null)
        {
            var blockData = new BlockData
            {
                internalText = _internalText,
                formulaType = _formulaType,
                formulaValue1 = _formulaValue1,
                formulaValue2 = _formulaValue2,
                blockSprite = _blockSprite,
                blockSize = _blockSize,
                structureType = _structureType
            };
            
            _editorBlockData[_blockId] = blockData;
        }
    }
    
    private void LoadBlockData()
    {
        if (_blockId != null && _editorBlockData.ContainsKey(_blockId))
        {
            var blockData = _editorBlockData[_blockId];
            
            _internalText = blockData.internalText;
            _formulaType = blockData.formulaType;
            _formulaValue1 = blockData.formulaValue1;
            _formulaValue2 = blockData.formulaValue2;
            _blockSprite = blockData.blockSprite;
            _blockSize = blockData.blockSize;
            _structureType = blockData.structureType;
            
            _lastInternalText = _internalText;
            _lastFormulaType = _formulaType;
            _lastFormulaValue1 = _formulaValue1;
            _lastFormulaValue2 = _formulaValue2;
            _lastBlockSprite = _blockSprite;
            _lastStructureType = _structureType;
        }
    }
    
    private void OnDestroy()
    {
        if (_blockId != null && _editorBlockData.ContainsKey(_blockId))
        {
            _editorBlockData.Remove(_blockId);
        }
    }
#endif

#if UNITY_EDITOR
    private void OnValidate()
    {
        bool needUpdate = false;
        
        bool structureChanged = _structureType != _lastStructureType;
        
        if (structureChanged)
        {
            _lastStructureType = _structureType;
            needUpdate = true;
            
#if UNITY_EDITOR
            SaveBlockData();
#endif
        }
        
        bool textChanged = _internalText != _lastInternalText;
        if (textChanged)
        {
            _lastInternalText = _internalText;
            needUpdate = true;
            
#if UNITY_EDITOR
            SaveBlockData();
#endif
        }
        
        bool formulaTypeChanged = _formulaType != _lastFormulaType;
        bool formulaValue1Changed = _formulaValue1 != _lastFormulaValue1;
        bool formulaValue2Changed = _formulaValue2 != _lastFormulaValue2;
        
        if (formulaTypeChanged || formulaValue1Changed || formulaValue2Changed)
        {
            _lastFormulaType = _formulaType;
            _lastFormulaValue1 = _formulaValue1;
            _lastFormulaValue2 = _formulaValue2;
            needUpdate = true;
            
#if UNITY_EDITOR
                SaveBlockData();
#endif
        }
        
        bool spriteChanged = _blockSprite != _lastBlockSprite;
        if (spriteChanged)
        {
            _lastBlockSprite = _blockSprite;
            needUpdate = true;
            
#if UNITY_EDITOR
            SaveBlockData();
#endif
        }
        
        if (rectTransform != null && rectTransform.sizeDelta != _blockSize)
        {
            needUpdate = true;
            
#if UNITY_EDITOR
            SaveBlockData();
#endif
        }
        
        if (needUpdate)
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                
                if (!isInitialized)
                {
                    Initialize();
                }
                else
                {
                    if (structureChanged)
                    {
                        UpdateStructure();
                    }
                    else
                    {
                        UpdateActiveStructureContent();
                    }
                    
                    if (rectTransform != null && rectTransform.sizeDelta != _blockSize)
                    {
                        ApplyBlockSize();
                    }
                }
                
                UnityEditor.EditorUtility.SetDirty(this);
            };
        }
    }
#endif

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!Application.isPlaying) return;

        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalAnchoredPosition = rectTransform.anchoredPosition;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0.8f;
            canvasGroup.blocksRaycasts = false;
        }

        if (dragParent != null)
        {
            transform.SetParent(dragParent);
            transform.SetAsLastSibling();
        }
        else if (canvas != null)
        {
            transform.SetParent(canvas.transform);
            transform.SetAsLastSibling();
        }

        if (_layoutElement != null)
        {
            _layoutElement.ignoreLayout = true;
        }

        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);

        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!Application.isPlaying || !isDragging) return;

        Camera eventCamera = eventData.pressEventCamera;

        if (eventCamera == null)
        {
            eventCamera = uiCamera;
        }

        if (eventCamera != null && canvasRect != null)
        {
            Vector2 localPoint;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                eventData.position,
                eventCamera,
                out localPoint))
            {
                rectTransform.anchoredPosition = localPoint;
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!Application.isPlaying) return;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }

        CheckForEmptyCell();

        if (_layoutElement != null)
        {
            _layoutElement.ignoreLayout = false;
        }

        isDragging = false;
    }

    private void CheckForEmptyCell()
    {
        EmptyController[] emptyCells = FindObjectsOfType<EmptyController>();
        if (emptyCells.Length == 0)
        {
            ResetToOriginalPosition();
            return;
        }

        EmptyController closestCell = null;
        float minDistance = float.MaxValue;

        Vector2 blockScreenPosition = RectTransformUtility.WorldToScreenPoint(
            uiCamera,
            rectTransform.position
        );

        foreach (EmptyController cell in emptyCells)
        {
            if (cell == null) continue;

            RectTransform cellRect = cell.GetComponent<RectTransform>();
            if (cellRect == null) continue;

            Vector2 cellScreenPosition = RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                cellRect.position
            );

            float distance = Vector2.Distance(blockScreenPosition, cellScreenPosition);

            if (distance < snapDistance && distance < minDistance)
            {
                minDistance = distance;
                closestCell = cell;
            }
        }

        if (closestCell != null)
        {
            bool isMatch = CheckHashMatch(closestCell);

            if (isMatch)
            {
                PlaceBlockOnCell(closestCell);
            }
            else
            {
                ResetToOriginalPosition();
            }
        }
        else
        {
            ResetToOriginalPosition();
        }
    }

    private bool CheckHashMatch(EmptyController emptyCell)
    {
        string blockHash = GetHashIndex();
        string cellHash = emptyCell.GetHashIndex();

        bool match = blockHash == cellHash;

        emptyCell.CheckBlockMatch(this);

        return match;
    }

    private void PlaceBlockOnCell(EmptyController emptyCell)
    {
        RectTransform cellRect = emptyCell.GetComponent<RectTransform>();
        if (cellRect == null)
        {
            ResetToOriginalPosition();
            return;
        }

        transform.SetParent(cellRect);

        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.localPosition = Vector3.zero;
        rectTransform.localRotation = Quaternion.identity;
        rectTransform.localScale = Vector3.one;
        rectTransform.sizeDelta = _blockSize;

        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalAnchoredPosition = rectTransform.anchoredPosition;

        emptyCell.PlaceBlockOnCell(this);
    }

    private void ResetToOriginalPosition()
    {
        transform.SetParent(originalParent);
        transform.localPosition = originalLocalPosition;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = originalAnchoredPosition;
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }
    }

    private void ApplyBlockSize()
    {
        if (rectTransform == null)
        {
            return;
        }

        Vector2 savedAnchorMin = rectTransform.anchorMin;
        Vector2 savedAnchorMax = rectTransform.anchorMax;
        Vector2 savedPivot = rectTransform.pivot;

        rectTransform.sizeDelta = _blockSize;

        if (_layoutElement != null)
        {
            _layoutElement.minWidth = _blockSize.x;
            _layoutElement.minHeight = _blockSize.y;
            _layoutElement.preferredWidth = _blockSize.x;
            _layoutElement.preferredHeight = _blockSize.y;
        }

        if (backgroundImage != null && backgroundImage.rectTransform != null)
        {
            backgroundImage.rectTransform.sizeDelta = _blockSize;
        }

        rectTransform.anchorMin = savedAnchorMin;
        rectTransform.anchorMax = savedAnchorMax;
        rectTransform.pivot = savedPivot;

        UpdateAllChildElementsSize();

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(rectTransform);
            
            if (_layoutElement != null)
                UnityEditor.EditorUtility.SetDirty(_layoutElement);
        }
#endif
    }

    public void UpdateStructure()
    {
        if (!isInitialized)
        {
            return;
        }

        DeactivateAllStructures();

        switch (_structureType)
        {
            case BlockStructure.TextInput:
                ActivateTextInput();
                break;
            case BlockStructure.FormulaEn:
                ActivateFormula();
                break;
            case BlockStructure.ImageDisplay:
                ActivateImage();
                break;
            case BlockStructure.Custom:
                ActivateCustom();
                break;
        }

        UpdateAllChildElementsSize();

        if (blockTypeDropdown != null && Application.isPlaying)
        {
            UpdateBlockTypeDropdown();
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    private void UpdateActiveStructureContent()
    {
        if (!isInitialized) return;

        switch (_structureType)
        {
            case BlockStructure.TextInput:
                UpdateTextInputContent();
                break;
            case BlockStructure.FormulaEn:
                UpdateFormulaContent();
                break;
            case BlockStructure.ImageDisplay:
                UpdateImageContent();
                break;
            case BlockStructure.Custom:
                break;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }

    private void UpdateTextInputContent()
    {
        if (textInputText != null && textInputStructure != null && textInputStructure.activeSelf)
        {
            textInputText.text = _internalText;
        }
    }

    private void UpdateFormulaContent()
    {
        if (formulaText != null && formulaStructure != null && formulaStructure.activeSelf)
        {
            string superscriptString = _formulaValue1 + "<sup>" + _formulaValue2 + "</sup>";
            string subscriptString = _formulaValue1 + "<sub>" + _formulaValue2 + "</sub>";

            formulaText.text = (_formulaType == FormulaType.Up) ? superscriptString : subscriptString;
        }
    }

    private void UpdateImageContent()
    {
        if (imageDisplayImage != null && imageDisplayStructure != null && imageDisplayStructure.activeSelf)
        {
            imageDisplayImage.sprite = _blockSprite;
            imageDisplayImage.color = (_blockSprite != null) ? Color.white : new Color(1, 1, 1, 0.5f);
        }
    }

    private void DeactivateAllStructures()
    {
        if (textInputStructure != null)
        {
            textInputStructure.SetActive(false);
        }

        if (formulaStructure != null)
        {
            formulaStructure.SetActive(false);
        }

        if (imageDisplayStructure != null)
        {
            imageDisplayStructure.SetActive(false);
        }

        foreach (var custom in customStructures)
        {
            if (custom != null)
            {
                custom.SetActive(false);
            }
        }
    }

    private void ActivateTextInput()
    {
        if (textInputStructure != null)
        {
            textInputStructure.SetActive(true);
            UpdateTextInputContent();
        }
    }

    private void ActivateFormula()
    {
        if (formulaStructure != null)
        {
            formulaStructure.SetActive(true);
            UpdateFormulaContent();
        }
    }

    private void ActivateImage()
    {
        if (imageDisplayStructure != null)
        {
            imageDisplayStructure.SetActive(true);
            UpdateImageContent();
        }
    }

    private void ActivateCustom()
    {
        if (customStructures.Count > 0)
        {
            foreach (var custom in customStructures)
            {
                if (custom != null)
                {
                    custom.SetActive(true);
                }
            }
        }
    }

    private void UpdateAllChildElementsSize()
    {
        if (rectTransform == null) return;

        UpdateActiveStructureSize();

        Vector2 structureSize = GetActiveStructureSize();

        if (textInputText != null && textInputText.gameObject.activeInHierarchy)
        {
            UpdateTextElementSize(textInputText, structureSize);
        }

        if (formulaText != null && formulaText.gameObject.activeInHierarchy)
        {
            UpdateTextElementSize(formulaText, structureSize);
        }

        if (imageDisplayImage != null && imageDisplayImage.gameObject.activeInHierarchy)
        {
            UpdateImageElementSize(imageDisplayImage, structureSize);
        }
    }

    private void UpdateActiveStructureSize()
    {
        GameObject activeStructure = GetActiveStructure();
        if (activeStructure == null) return;

        RectTransform structureRect = activeStructure.GetComponent<RectTransform>();
        if (structureRect != null)
        {
            structureRect.sizeDelta = _blockSize;
            structureRect.anchorMin = new Vector2(0.5f, 0.5f);
            structureRect.anchorMax = new Vector2(0.5f, 0.5f);
            structureRect.pivot = new Vector2(0.5f, 0.5f);
            structureRect.localPosition = Vector3.zero;
            structureRect.anchoredPosition = Vector2.zero;
        }
    }

    private Vector2 GetActiveStructureSize()
    {
        GameObject activeStructure = GetActiveStructure();
        if (activeStructure == null) return _blockSize;

        RectTransform structureRect = activeStructure.GetComponent<RectTransform>();
        if (structureRect != null)
        {
            return structureRect.sizeDelta;
        }

        return _blockSize;
    }

    private void UpdateTextElementSize(TextMeshProUGUI textComp, Vector2 structureSize)
    {
        if (textComp == null) return;

        RectTransform textRect = textComp.rectTransform;
        if (textRect != null)
        {
            Vector2 textSize = structureSize * TEXT_ELEMENT_SIZE_MULTIPLIER;

            textSize.x += TEXT_ELEMENT_SIZE_OFFSET;
            textSize.y += TEXT_ELEMENT_SIZE_OFFSET;

            textSize.x = Mathf.Max(textSize.x, 10f);
            textSize.y = Mathf.Max(textSize.y, 10f);

            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.localPosition = Vector3.zero;
            textRect.sizeDelta = textSize;

            textComp.enableAutoSizing = true;
            textComp.fontSizeMin = 6;
            textComp.fontSizeMax = 100;

            textComp.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textSize.x);
            textComp.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, textSize.y);

            LayoutRebuilder.ForceRebuildLayoutImmediate(textRect);
        }
    }

    private void UpdateImageElementSize(Image img, Vector2 structureSize)
    {
        if (img == null) return;

        RectTransform imgRect = img.rectTransform;
        if (imgRect != null)
        {
            Vector2 imageSize = structureSize * IMAGE_SIZE_MULTIPLIER;

            imageSize.x += IMAGE_SIZE_OFFSET;
            imageSize.y += IMAGE_SIZE_OFFSET;

            imageSize.x = Mathf.Max(imageSize.x, 10f);
            imageSize.y = Mathf.Max(imageSize.y, 10f);

            imgRect.anchorMin = new Vector2(0.5f, 0.5f);
            imgRect.anchorMax = new Vector2(0.5f, 0.5f);
            imgRect.pivot = new Vector2(0.5f, 0.5f);
            imgRect.localPosition = Vector3.zero;
            imgRect.sizeDelta = imageSize;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.fillCenter = true;
        }
    }

    private GameObject GetActiveStructure()
    {
        switch (_structureType)
        {
            case BlockStructure.TextInput:
                return textInputStructure;
            case BlockStructure.FormulaEn:
                return formulaStructure;
            case BlockStructure.ImageDisplay:
                return imageDisplayStructure;
            case BlockStructure.Custom:
                return customStructures.Count > 0 ? customStructures[0] : null;
            default:
                return null;
        }
    }

    private void UpdateBlockTypeDropdown()
    {
        if (blockTypeDropdown == null) return;

        blockTypeDropdown.ClearOptions();
        List<Dropdown.OptionData> options = new List<Dropdown.OptionData>();

        foreach (BlockStructure type in Enum.GetValues(typeof(BlockStructure)))
        {
            options.Add(new Dropdown.OptionData(type.ToString()));
        }

        for (int i = 0; i < customStructures.Count; i++)
        {
            options.Add(new Dropdown.OptionData($"Custom{i + 1}"));
        }

        blockTypeDropdown.AddOptions(options);

        int currentIndex = (int)_structureType;
        if (currentIndex < Enum.GetValues(typeof(BlockStructure)).Length)
        {
            blockTypeDropdown.value = currentIndex;
        }
        else
        {
            blockTypeDropdown.value = (int)BlockStructure.Custom + (customStructures.Count - 1);
        }
    }

    private void OnBlockTypeSelected(int index)
    {
        int standardCount = Enum.GetValues(typeof(BlockStructure)).Length;

        if (index < standardCount)
        {
            structureType = (BlockStructure)index;
            internalText = structureType.ToString();
        }
        else
        {
            structureType = BlockStructure.Custom;
        }
    }

    private void CreateNewStructure()
    {
        GameObject newStructure = new GameObject($"CustomStructure{customStructures.Count + 1}");
        newStructure.transform.SetParent(transform);
        newStructure.transform.localPosition = Vector3.zero;
        newStructure.transform.localRotation = Quaternion.identity;
        newStructure.transform.localScale = Vector3.one;

        RectTransform rt = newStructure.AddComponent<RectTransform>();
        rt.sizeDelta = _blockSize;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localPosition = Vector3.zero;

        customStructures.Add(newStructure);

        UpdateBlockTypeDropdown();
        structureType = BlockStructure.Custom;
        blockTypeDropdown.value = blockTypeDropdown.options.Count - 1;
    }

    public void SetBlockSize(Vector2 newSize)
    {
        _blockSize = newSize;
        ApplyBlockSize();
    }

    public void SetGridPosition(Vector2Int newPos)
    {
        gridPosition = newPos;
        if (levelController != null && rectTransform != null)
        {
            Vector2 cellPosition = levelController.GetCellPosition(newPos);
            rectTransform.position = cellPosition;
        }
    }

    public void SetHashIndex(string newHash)
    {
        hashIndex = newHash;
    }

    public string GetHashIndex()
    {
        return hashIndex;
    }

    public void RefreshContent()
    {
        UpdateActiveStructureContent();
    }
}