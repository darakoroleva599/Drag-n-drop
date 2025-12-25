using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[System.Serializable]
public class ConnectionLine
{
    public EmptyController targetCell;
    public Color lineColor = Color.blue;
    [Range(0.01f, 10f)] public float lineThickness = 2f;
    public bool showLine = true;
    public Vector2Int connectionDirection = Vector2Int.zero;
    [Range(0f, 50f)] public float arrowOffset = 10f;
    [Range(1f, 10f)] public float arrowSizeMultiplier = 3f;

    [System.NonSerialized] public GameObject lineObject;
    [System.NonSerialized] public GameObject arrowObject;
}

[ExecuteInEditMode]
[RequireComponent(typeof(RectTransform))]
public class EmptyController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private string hashIndex = "#0000";
    [SerializeField] public Vector2Int gridPosition;
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image cellImage;
    [SerializeField] private Color defaultColor = Color.white;

    [SerializeField] private List<ConnectionLine> connections = new List<ConnectionLine>();
    [SerializeField] private int maxConnections = 4;

    [SerializeField] private bool showAllLines = true;
    [SerializeField] private Color defaultLineColor = Color.blue;
    [SerializeField, Range(0.01f, 10f)] private float defaultLineThickness = 2f;
    [Range(0f, 50f)] public float defaultArrowOffset = 10f;
    [Range(1f, 10f)] public float defaultArrowSizeMultiplier = 3f;

    [SerializeField] private Vector2 cellSize = new Vector2(100f, 15f);
    [SerializeField] private Vector2 originalCellSize;
    [SerializeField] private Canvas canvas;
    [SerializeField] private bool snapToGrid = true;
    [SerializeField] private bool useWorldSpace = false;
    [SerializeField] private bool snapWhileDragging = true;

    public Transform linesContainer;

    private Transform originalParent;
    private Vector2 startDragPosition;
    private Vector2 dragOffset;
    private bool isDragging = false;
    private bool needsLineUpdate = false;
    private LevelController levelController;
    private bool hasLevelControllerReference = false;
    private BlockController currentBlock = null;
    private Transform blockOriginalParent = null;
    private LevelCompletionChecker levelCompletionChecker;
    private List<GameObject> createdLines = new List<GameObject>();
    private List<GameObject> createdArrows = new List<GameObject>();

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (cellImage == null)
            cellImage = GetComponent<Image>();

        if (canvas == null)
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                canvas = FindObjectOfType<Canvas>();
        }

        defaultColor = cellImage != null ? cellImage.color : Color.white;
        originalCellSize = rectTransform.sizeDelta;
        cellSize = originalCellSize;

        FindLevelController();

        if (snapToGrid && !useWorldSpace)
            SnapToGrid();
    }

    private void Start()
    {
        UpdateConnectionLines();
        FindLevelCompletionChecker();
    }

    private void Update()
    {
        if (!Application.isPlaying || showAllLines)
        {
            if (!isDragging && snapToGrid && !useWorldSpace)
            {
                SnapToGrid();
            }

            if (needsLineUpdate)
            {
                UpdateConnectionLines();
                needsLineUpdate = false;
            }
        }
    }

    private void OnDestroy()
    {
        CleanupLines();
    }

    private void UpdateConnectionLines()
    {
        if (linesContainer == null)
        {
            GameObject foundContainer = GameObject.Find("LinesContainer");
            if (foundContainer != null) linesContainer = foundContainer.transform;
        }

        CleanupMyLines();

        if (!showAllLines || connections == null) return;

        foreach (var conn in connections)
        {
            if (conn != null && conn.targetCell != null && conn.showLine)
            {
                DrawLine(conn);
            }
        }
    }

    private void DrawLine(ConnectionLine conn)
    {
        if (conn.targetCell == null) return;

        string lineName = $"ConnectionLine_{name}_to_{conn.targetCell.name}";
        GameObject lineObj = new GameObject(lineName, typeof(RectTransform), typeof(Image));

        Transform parentContainer;
        if (linesContainer != null)
        {
            parentContainer = linesContainer;
        }
        else if (canvas != null)
        {
            parentContainer = canvas.transform;
        }
        else
        {
            parentContainer = transform;
        }

        lineObj.transform.SetParent(parentContainer, false);
        createdLines.Add(lineObj);
        conn.lineObject = lineObj;

        RectTransform lineRect = lineObj.GetComponent<RectTransform>();
        Image img = lineObj.GetComponent<Image>();

        img.type = Image.Type.Sliced;
        img.color = conn.lineColor;
        img.raycastTarget = false;
        img.enabled = true;

        Vector3 myGlobalPos = rectTransform.position;
        Vector3 targetGlobalPos = conn.targetCell.rectTransform.position;

        RectTransform containerRect = parentContainer as RectTransform;
        if (containerRect == null)
        {
            DestroyImmediate(lineObj);
            createdLines.Remove(lineObj);
            return;
        }

        Vector2 myLocalPos;
        Vector2 targetLocalPos;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            containerRect,
            RectTransformUtility.WorldToScreenPoint(null, myGlobalPos),
            null,
            out myLocalPos
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            containerRect,
            RectTransformUtility.WorldToScreenPoint(null, targetGlobalPos),
            null,
            out targetLocalPos
        );

        Vector2 diff = targetLocalPos - myLocalPos;
        float distance = diff.magnitude;

        if (distance < 1f)
        {
            DestroyImmediate(lineObj);
            createdLines.Remove(lineObj);
            return;
        }

        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0f, 0.5f);
        lineRect.sizeDelta = new Vector2(distance, conn.lineThickness);
        lineRect.anchoredPosition = myLocalPos;
        lineRect.localRotation = Quaternion.Euler(0, 0, angle);

        CreateArrow(conn, parentContainer, myLocalPos, targetLocalPos, distance, angle, diff.normalized);
    }

    private void CreateArrow(ConnectionLine conn, Transform parentContainer, Vector2 startPos, Vector2 endPos, float distance, float angle, Vector2 direction)
    {
        string arrowName = $"Arrow_{name}_to_{conn.targetCell.name}";
        GameObject arrowObj = new GameObject(arrowName, typeof(RectTransform), typeof(Image));

        arrowObj.transform.SetParent(parentContainer, false);
        createdArrows.Add(arrowObj);
        conn.arrowObject = arrowObj;

        RectTransform arrowRect = arrowObj.GetComponent<RectTransform>();
        Image arrowImg = arrowObj.GetComponent<Image>();

        arrowImg.color = conn.lineColor;
        arrowImg.raycastTarget = false;
        arrowImg.enabled = true;

        float baseArrowSize = Mathf.Max(conn.lineThickness * conn.arrowSizeMultiplier, 15f);
        float arrowSize = Mathf.Max(baseArrowSize / 2f, 12.5f);

        arrowRect.sizeDelta = new Vector2(arrowSize, arrowSize);
        float arrowPosition = distance - conn.arrowOffset;
        Vector2 arrowLocalPos = startPos + (direction * arrowPosition);

        arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRect.pivot = new Vector2(0.5f, 0.5f);
        arrowRect.anchoredPosition = arrowLocalPos;
        arrowRect.localRotation = Quaternion.Euler(0, 0, angle - 90);

        CreateTriangleArrow(arrowImg, arrowSize, conn.lineColor);
    }

    private void CreateTriangleArrow(Image arrowImg, float size, Color color)
    {
        arrowImg.type = Image.Type.Simple;
        int textureSize = Mathf.Max((int)size * 2, 32);
        Texture2D triangleTexture = CreateTriangleTexture(textureSize, textureSize, color);

        Sprite triangleSprite = Sprite.Create(triangleTexture,
            new Rect(0, 0, triangleTexture.width, triangleTexture.height),
            new Vector2(0.5f, 0.5f), 100f);

        arrowImg.sprite = triangleSprite;
        arrowImg.preserveAspect = true;
        arrowImg.material = new Material(Shader.Find("UI/Default"));
        arrowImg.material.mainTexture = triangleTexture;
    }

    private Texture2D CreateTriangleTexture(int width, int height, Color color)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color transparent = new Color(0, 0, 0, 0);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = transparent;
        }

        float centerX = width / 2f;
        float centerY = height / 2f;
        float triangleHeight = height * 0.8f;
        float triangleWidth = width * 0.6f;

        Vector2 top = new Vector2(centerX, centerY + triangleHeight / 2f);
        Vector2 left = new Vector2(centerX - triangleWidth / 2f, centerY - triangleHeight / 2f);
        Vector2 right = new Vector2(centerX + triangleWidth / 2f, centerY - triangleHeight / 2f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 point = new Vector2(x, y);
                if (IsPointInTriangle(point, top, left, right))
                {
                    pixels[y * width + x] = color;
                }
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        return texture;
    }

    private bool IsPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float area = 0.5f * (-b.y * c.x + a.y * (-b.x + c.x) + a.x * (b.y - c.y) + b.x * c.y);
        float s = 1f / (2f * area) * (a.y * c.x - a.x * c.y + (c.y - a.y) * p.x + (a.x - c.x) * p.y);
        float t = 1f / (2f * area) * (a.x * b.y - a.y * b.x + (a.y - b.y) * p.x + (b.x - a.x) * p.y);

        return s > 0 && t > 0 && (1 - s - t) > 0;
    }

    private void CleanupMyLines()
    {
        foreach (GameObject line in createdLines)
        {
            if (line != null)
            {
                if (Application.isPlaying)
                    Destroy(line);
                else
                    DestroyImmediate(line);
            }
        }
        createdLines.Clear();

        foreach (GameObject arrow in createdArrows)
        {
            if (arrow != null)
            {
                if (Application.isPlaying)
                    Destroy(arrow);
                else
                    DestroyImmediate(arrow);
            }
        }
        createdArrows.Clear();

        foreach (var conn in connections)
        {
            conn.lineObject = null;
            conn.arrowObject = null;
        }
    }

    private void CleanupLines()
    {
        CleanupMyLines();
    }

    public bool AddConnection(EmptyController targetCell)
    {
        if (connections.Count >= maxConnections)
            return false;

        if (targetCell == this)
            return false;

        foreach (ConnectionLine existingConnection in connections)
        {
            if (existingConnection.targetCell == targetCell)
                return false;
        }

        RemoveOldConnectionsBetweenCells(this, targetCell);
        Vector2Int direction = CalculateDirectionTo(targetCell);

        if (IsDirectionOccupied(direction))
            return false;

        ConnectionLine newConnection = new ConnectionLine
        {
            targetCell = targetCell,
            lineColor = defaultLineColor,
            lineThickness = defaultLineThickness,
            showLine = true,
            connectionDirection = direction,
            arrowOffset = defaultArrowOffset,
            arrowSizeMultiplier = defaultArrowSizeMultiplier
        };

        connections.Add(newConnection);
        needsLineUpdate = true;
        targetCell.AddBidirectionalConnection(this, GetReverseDirection(direction));

        return true;
    }

    public bool AddBidirectionalConnection(EmptyController sourceCell, Vector2Int direction)
    {
        foreach (ConnectionLine existingConnection in connections)
        {
            if (existingConnection.targetCell == sourceCell)
                return false;
        }

        RemoveOldConnectionsBetweenCells(this, sourceCell);

        ConnectionLine newConnection = new ConnectionLine
        {
            targetCell = sourceCell,
            lineColor = defaultLineColor,
            lineThickness = defaultLineThickness,
            showLine = true,
            connectionDirection = direction,
            arrowOffset = defaultArrowOffset,
            arrowSizeMultiplier = defaultArrowSizeMultiplier
        };

        connections.Add(newConnection);
        needsLineUpdate = true;

        return true;
    }

    private void RemoveOldConnectionsBetweenCells(EmptyController cell1, EmptyController cell2)
    {
        int removedFromThis = connections.RemoveAll(c => c.targetCell == cell2);
        int removedFromTarget = cell2.connections.RemoveAll(c => c.targetCell == this);

        if (removedFromThis > 0)
            needsLineUpdate = true;

        if (removedFromTarget > 0)
            cell2.needsLineUpdate = true;
    }

    private Vector2Int GetReverseDirection(Vector2Int direction)
    {
        return new Vector2Int(-direction.x, -direction.y);
    }

    private Vector2Int CalculateDirectionTo(EmptyController target)
    {
        Vector2Int diff = target.gridPosition - gridPosition;

        if (diff.x != 0 && diff.y == 0)
            return new Vector2Int(Mathf.Clamp(diff.x, -1, 1), 0);
        else if (diff.y != 0 && diff.x == 0)
            return new Vector2Int(0, Mathf.Clamp(diff.y, -1, 1));
        else
            return Vector2Int.zero;
    }

    private bool IsDirectionOccupied(Vector2Int direction)
    {
        foreach (ConnectionLine connection in connections)
        {
            if (connection.connectionDirection == direction)
                return true;
        }
        return false;
    }

    public bool HasConnectionTo(EmptyController targetCell)
    {
        foreach (ConnectionLine connection in connections)
        {
            if (connection.targetCell == targetCell)
                return true;
        }
        return false;
    }

    private void FindLevelController()
    {
        levelController = FindObjectOfType<LevelController>();
        hasLevelControllerReference = levelController != null;
    }

    private void FindLevelCompletionChecker()
    {
        levelCompletionChecker = FindObjectOfType<LevelCompletionChecker>();
    }

    private Vector2 GetEffectiveCellSize()
    {
        if (hasLevelControllerReference && levelController != null)
        {
            float pixelsPerUnit = 40f;
            Vector2 result = new Vector2(
                levelController.gridSize.x * pixelsPerUnit,
                levelController.gridSize.y * pixelsPerUnit
            );

            if (result.x <= 0 || result.y <= 0)
                return cellSize;

            return result;
        }

        return cellSize;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!Application.isPlaying && !isDragging)
        {
            isDragging = true;
            originalParent = transform.parent;
            startDragPosition = rectTransform.anchoredPosition;

            if (!useWorldSpace)
            {
                Vector2 localPointerPosition;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvas.transform as RectTransform,
                    eventData.position,
                    eventData.pressEventCamera,
                    out localPointerPosition))
                {
                    dragOffset = rectTransform.anchoredPosition - localPointerPosition;
                }
            }
            else
            {
                Vector3 worldPos = Camera.main.ScreenToWorldPoint(eventData.position);
                dragOffset = (Vector2)(transform.position - worldPos);
            }
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            Vector2 effectiveCellSize = GetEffectiveCellSize();

            if (!useWorldSpace)
            {
                Vector2 localPointerPosition;
                if (canvas != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvas.transform as RectTransform,
                    eventData.position,
                    eventData.pressEventCamera,
                    out localPointerPosition))
                {
                    Vector2 newPosition = localPointerPosition + dragOffset;

                    if (snapWhileDragging && snapToGrid)
                    {
                        newPosition.x = Mathf.Round(newPosition.x / effectiveCellSize.x) * effectiveCellSize.x;
                        newPosition.y = Mathf.Round(newPosition.y / effectiveCellSize.y) * effectiveCellSize.y;
                    }

                    rectTransform.anchoredPosition = newPosition;

                    if (snapWhileDragging)
                    {
                        gridPosition = new Vector2Int(
                            Mathf.RoundToInt(rectTransform.anchoredPosition.x / effectiveCellSize.x),
                            Mathf.RoundToInt(rectTransform.anchoredPosition.y / effectiveCellSize.y)
                        );
                    }
                }
            }
            else
            {
                Vector2 mousePos = Camera.main.ScreenToWorldPoint(eventData.position);
                transform.position = mousePos + dragOffset;
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            isDragging = false;
            if (snapToGrid) SnapToGrid();
        }
    }

    private void SnapToGrid()
    {
        Vector2 effectiveCellSize = GetEffectiveCellSize();

        if (effectiveCellSize.x <= 0 || effectiveCellSize.y <= 0) return;

        if (!useWorldSpace)
        {
            Vector2 anchoredPos = rectTransform.anchoredPosition;
            anchoredPos.x = Mathf.Round(anchoredPos.x / effectiveCellSize.x) * effectiveCellSize.x;
            anchoredPos.y = Mathf.Round(anchoredPos.y / effectiveCellSize.y) * effectiveCellSize.y;
            rectTransform.anchoredPosition = anchoredPos;

            gridPosition = new Vector2Int(
                Mathf.RoundToInt(anchoredPos.x / effectiveCellSize.x),
                Mathf.RoundToInt(anchoredPos.y / effectiveCellSize.y)
            );
        }
        else
        {
            Vector3 pos = transform.position;
            pos.x = Mathf.Round(pos.x / effectiveCellSize.x) * effectiveCellSize.x;
            pos.y = Mathf.Round(pos.y / effectiveCellSize.y) * effectiveCellSize.y;
            pos.z = 0;
            transform.position = pos;

            gridPosition = new Vector2Int(
                Mathf.RoundToInt(pos.x / effectiveCellSize.x),
                Mathf.RoundToInt(pos.y / effectiveCellSize.y)
            );
        }

        needsLineUpdate = true;
    }

    public void RemoveConnection(EmptyController targetCell)
    {
        int removedCount = connections.RemoveAll(c => c.targetCell == targetCell);

        if (targetCell != null)
        {
            targetCell.connections.RemoveAll(c => c.targetCell == this);
            targetCell.needsLineUpdate = true;
        }

        if (removedCount > 0)
            needsLineUpdate = true;
    }

    public void RemoveAllConnections()
    {
        List<EmptyController> targetCells = new List<EmptyController>();
        foreach (var conn in connections)
        {
            if (conn.targetCell != null)
                targetCells.Add(conn.targetCell);
        }

        connections.Clear();
        needsLineUpdate = true;

        foreach (var targetCell in targetCells)
        {
            if (targetCell != null)
            {
                targetCell.connections.RemoveAll(c => c.targetCell == this);
                targetCell.needsLineUpdate = true;
            }
        }
    }

    public void UpdateConnectionVisuals()
    {
        needsLineUpdate = true;
    }

    public void SetShowAllLines(bool show)
    {
        showAllLines = show;
        needsLineUpdate = true;
    }

    public void SetDefaultLineColor(Color color)
    {
        defaultLineColor = color;
        foreach (ConnectionLine connection in connections)
        {
            connection.lineColor = color;
        }
        needsLineUpdate = true;
    }

    public void SetDefaultLineThickness(float thickness)
    {
        defaultLineThickness = thickness;
        foreach (ConnectionLine connection in connections)
        {
            connection.lineThickness = thickness;
        }
        needsLineUpdate = true;
    }

    public void SetDefaultArrowOffset(float offset)
    {
        defaultArrowOffset = offset;
        foreach (ConnectionLine connection in connections)
        {
            connection.arrowOffset = offset;
        }
        needsLineUpdate = true;
    }

    public void SetDefaultArrowSizeMultiplier(float multiplier)
    {
        defaultArrowSizeMultiplier = multiplier;
        foreach (ConnectionLine connection in connections)
        {
            connection.arrowSizeMultiplier = multiplier;
        }
        needsLineUpdate = true;
    }

    public bool CanAddConnectionInDirection(Vector2Int direction)
    {
        if (connections.Count >= maxConnections) return false;
        return !IsDirectionOccupied(direction);
    }

    public bool AddConnectionInDirection(Vector2Int direction)
    {
        if (!CanAddConnectionInDirection(direction)) return false;

        EmptyController target = FindCellInDirection(direction);
        if (target == null) return false;

        return AddConnection(target);
    }

    private EmptyController FindCellInDirection(Vector2Int direction)
    {
        EmptyController[] allCells = FindObjectsOfType<EmptyController>();
        foreach (EmptyController cell in allCells)
        {
            if (cell == this) continue;

            Vector2Int diff = cell.gridPosition - gridPosition;
            if (diff == direction)
                return cell;
        }
        return null;
    }

    public void SetGridPosition(Vector2Int newPos)
    {
        gridPosition = newPos;
        Vector2 effectiveCellSize = GetEffectiveCellSize();

        if (!useWorldSpace)
        {
            rectTransform.anchoredPosition = new Vector2(newPos.x * effectiveCellSize.x, newPos.y * effectiveCellSize.y);
        }
        else
        {
            transform.position = new Vector3(newPos.x * effectiveCellSize.x, newPos.y * effectiveCellSize.y, 0);
        }

        if (snapToGrid) SnapToGrid();
    }

    public void SetHashIndex(string newHash)
    {
        hashIndex = newHash;
    }

    public string GetHashIndex()
    {
        return hashIndex;
    }

    public void SetMatchState(bool isMatch)
    {
        if (cellImage != null)
        {
            cellImage.color = isMatch ? Color.green : Color.red;
        }
    }

    public void ResetColor()
    {
        if (cellImage != null)
        {
            cellImage.color = defaultColor;
        }
    }

    public bool CheckBlockMatch(BlockController block)
    {
        if (block == null) return false;
        bool match = GetHashIndex() == block.GetHashIndex();

        if (cellImage != null)
        {
            cellImage.color = match ? Color.green : Color.red;
        }

        return match;
    }

    private void ResizeToFitBlock(Vector2 blockSize)
    {
        if (rectTransform != null)
        {
            float padding = 0f;
            Vector2 newSize = new Vector2(blockSize.x + padding, blockSize.y + padding);

            rectTransform.sizeDelta = newSize;
            cellSize = newSize;
        }
    }

    public void RestoreOriginalSize()
    {
        if (rectTransform != null)
        {
            rectTransform.sizeDelta = originalCellSize;
            cellSize = originalCellSize;
        }
    }

    public void PlaceBlockOnCell(BlockController block)
    {
        if (block == null) return;

        bool isMatch = CheckBlockMatch(block);

        if (!isMatch)
            return;

        if (currentBlock != null && currentBlock != block)
        {
            RemoveBlockFromCell();
        }

        blockOriginalParent = block.transform.parent;
        block.transform.SetParent(rectTransform);

        RectTransform blockRect = block.rectTransform;
        blockRect.anchorMin = new Vector2(0.5f, 0.5f);
        blockRect.anchorMax = new Vector2(0.5f, 0.5f);
        blockRect.pivot = new Vector2(0.5f, 0.5f);
        blockRect.anchoredPosition = Vector2.zero;
        blockRect.localPosition = Vector3.zero;
        blockRect.localRotation = Quaternion.identity;
        blockRect.localScale = Vector3.one;

        ResizeToFitBlock(block.blockSize);

        currentBlock = block;
        NotifyLevelCompletionChecker();
    }

    private void NotifyLevelCompletionChecker()
    {
        if (levelCompletionChecker != null)
        {
            levelCompletionChecker.ForceCheck();
        }
        else
        {
            FindLevelCompletionChecker();
            if (levelCompletionChecker != null)
            {
                levelCompletionChecker.ForceCheck();
            }
        }
    }

    public void RemoveBlockFromCell()
    {
        if (currentBlock != null)
        {
            Transform targetParent = blockOriginalParent != null ? blockOriginalParent : canvas?.transform;

            if (targetParent != null)
            {
                currentBlock.transform.SetParent(targetParent);
            }

            currentBlock.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            currentBlock.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            currentBlock.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            currentBlock.rectTransform.anchoredPosition = Vector2.zero;
            currentBlock.rectTransform.localPosition = Vector3.zero;

            currentBlock = null;
            blockOriginalParent = null;
            ResetColor();
            RestoreOriginalSize();
            NotifyLevelCompletionChecker();
        }
    }

    public bool HasBlock()
    {
        return currentBlock != null;
    }

    public BlockController GetCurrentBlock()
    {
        return currentBlock;
    }

    public bool IsBlockCorrectlyPlaced()
    {
        if (currentBlock == null) return false;
        return GetHashIndex() == currentBlock.GetHashIndex();
    }

    private void OnValidate()
    {
        needsLineUpdate = true;
    }

    public void AutoConnectToNeighbors()
    {
        Vector2Int[] directions = new Vector2Int[]
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Vector2Int direction in directions)
        {
            if (connections.Count >= maxConnections) break;

            EmptyController neighbor = FindCellInDirection(direction);
            if (neighbor != null)
            {
                AddConnection(neighbor);
            }
        }
    }

    public List<Vector2Int> GetOccupiedDirections()
    {
        List<Vector2Int> directions = new List<Vector2Int>();
        foreach (ConnectionLine connection in connections)
        {
            directions.Add(connection.connectionDirection);
        }
        return directions;
    }

    public List<Vector2Int> GetFreeDirections()
    {
        List<Vector2Int> freeDirections = new List<Vector2Int>();
        Vector2Int[] allDirections = new Vector2Int[]
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Vector2Int direction in allDirections)
        {
            if (!IsDirectionOccupied(direction))
                freeDirections.Add(direction);
        }

        return freeDirections;
    }

    public void DebugGridInfo() { }
    public void DebugPositionInfo(ConnectionLine conn) { }

#if UNITY_EDITOR
    [CustomEditor(typeof(EmptyController))]
    public class EmptyControllerEditor : Editor
    {
        private SerializedProperty showAllLinesProp;
        private SerializedProperty defaultLineColorProp;
        private SerializedProperty defaultLineThicknessProp;
        private SerializedProperty hashIndexProp;
        private SerializedProperty gridPositionProp;
        private SerializedProperty connectionsProp;
        private SerializedProperty maxConnectionsProp;
        private SerializedProperty defaultArrowOffsetProp;
        private SerializedProperty defaultArrowSizeMultiplierProp;
        private SerializedProperty cellSizeProp;
        private SerializedProperty canvasProp;
        private SerializedProperty snapToGridProp;
        private SerializedProperty useWorldSpaceProp;
        private SerializedProperty snapWhileDraggingProp;
        private SerializedProperty linesContainerProp;
        
        private void OnEnable()
        {
            showAllLinesProp = serializedObject.FindProperty("showAllLines");
            defaultLineColorProp = serializedObject.FindProperty("defaultLineColor");
            defaultLineThicknessProp = serializedObject.FindProperty("defaultLineThickness");
            hashIndexProp = serializedObject.FindProperty("hashIndex");
            gridPositionProp = serializedObject.FindProperty("gridPosition");
            connectionsProp = serializedObject.FindProperty("connections");
            maxConnectionsProp = serializedObject.FindProperty("maxConnections");
            defaultArrowOffsetProp = serializedObject.FindProperty("defaultArrowOffset");
            defaultArrowSizeMultiplierProp = serializedObject.FindProperty("defaultArrowSizeMultiplier");
            cellSizeProp = serializedObject.FindProperty("cellSize");
            canvasProp = serializedObject.FindProperty("canvas");
            snapToGridProp = serializedObject.FindProperty("snapToGrid");
            useWorldSpaceProp = serializedObject.FindProperty("useWorldSpace");
            snapWhileDraggingProp = serializedObject.FindProperty("snapWhileDragging");
            linesContainerProp = serializedObject.FindProperty("linesContainer");
        }
        
        public override void OnInspectorGUI()
        {
            EmptyController controller = (EmptyController)target;
            
            serializedObject.Update();
            
            EditorGUILayout.LabelField("UI Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(cellSizeProp);
            EditorGUILayout.PropertyField(canvasProp);
            EditorGUILayout.PropertyField(snapToGridProp);
            if (controller.snapToGrid)
            {
                EditorGUILayout.PropertyField(snapWhileDraggingProp);
            }
            EditorGUILayout.PropertyField(useWorldSpaceProp);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Line Container", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Drag LinesContainer here to organize all connection lines in one place", MessageType.Info);
            EditorGUILayout.PropertyField(linesContainerProp);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Cell Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(hashIndexProp);
            EditorGUILayout.PropertyField(gridPositionProp);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Connection Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(showAllLinesProp);
            EditorGUILayout.PropertyField(defaultLineColorProp);
            EditorGUILayout.PropertyField(defaultLineThicknessProp);
            EditorGUILayout.PropertyField(defaultArrowOffsetProp);
            EditorGUILayout.PropertyField(defaultArrowSizeMultiplierProp);
            EditorGUILayout.PropertyField(maxConnectionsProp);
            EditorGUILayout.PropertyField(connectionsProp);
            
            serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}