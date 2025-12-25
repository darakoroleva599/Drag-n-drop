using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class LevelController : MonoBehaviour
{
    [SerializeField] public Vector2 gridSize = new Vector2(1f, 1f);
    [SerializeField] public Vector2 gridOrigin = Vector2.zero;
    [SerializeField] public Vector2Int gridDimensions = new Vector2Int(10, 10);

    [SerializeField] public bool showGrid = true;
    [SerializeField] public Color gridLineColor = new Color(1f, 1f, 1f, 0.3f);
    [SerializeField] public Color gridFillColor = new Color(0.5f, 0.5f, 0.5f, 0.1f);
    [SerializeField][Range(0.01f, 0.1f)] public float lineThickness = 0.02f;
    [SerializeField] public bool showCellNumbers = false;
    [SerializeField] public Color cellNumberColor = Color.white;
    [SerializeField][Range(8, 24)] public int cellNumberSize = 12;
    [SerializeField] public bool clipToPanel = true;
    [SerializeField] public bool alwaysShowInPanel = true;

    [SerializeField] public bool enableSnapping = true;
    [SerializeField] public float snapStrength = 0.5f;
    [SerializeField] public bool snapOnlyWhenMoved = true;

    [SerializeField] private RectTransform workPanel;

    private Dictionary<Vector2Int, GameObject> occupiedCells = new Dictionary<Vector2Int, GameObject>();
    private Camera mainCamera;
    public Vector2 GridSize => gridSize;

    public Vector2 GridPosition => gridOrigin + new Vector2(
        gridDimensions.x * gridSize.x * 0.5f,
        gridDimensions.y * gridSize.y * 0.5f);

    private void Awake()
    {
        mainCamera = Camera.main;
        occupiedCells.Clear();
    }

    private void Start()
    {
        if (workPanel == null && !Application.isPlaying)
        {
            FindWorkPanel();
        }
    }

    private void FindWorkPanel()
    {
        GameObject workPanelObj = GameObject.Find("WorkPanel");
        if (workPanelObj != null)
        {
            workPanel = workPanelObj.GetComponent<RectTransform>();
        }
    }

    private void Update()
    {

    }

    public Vector2 SnapToGrid(Vector2 position)
    {
        if (!enableSnapping) return position;

        Vector2 localPos = position - gridOrigin;

        int cellX = Mathf.RoundToInt(localPos.x / gridSize.x);
        int cellY = Mathf.RoundToInt(localPos.y / gridSize.y);

        cellX = Mathf.Clamp(cellX, 0, gridDimensions.x - 1);
        cellY = Mathf.Clamp(cellY, 0, gridDimensions.y - 1);

        Vector2 snappedPos = new Vector2(
            gridOrigin.x + (cellX + 0.5f) * gridSize.x,
            gridOrigin.y + (cellY + 0.5f) * gridSize.y
        );

        return Vector2.Lerp(position, snappedPos, snapStrength);
    }

    public Vector2 GetCellPosition(Vector2Int gridCoords)
    {
        return new Vector2(
            gridOrigin.x + (gridCoords.x + 0.5f) * gridSize.x,
            gridOrigin.y + (gridCoords.y + 0.5f) * gridSize.y
        );
    }

    public bool IsPositionInGrid(Vector2 position)
    {
        Vector2 localPos = position - gridOrigin;
        return localPos.x >= 0 && localPos.x <= gridDimensions.x * gridSize.x &&
               localPos.y >= 0 && localPos.y <= gridDimensions.y * gridSize.y;
    }

    public Rect GetGridBounds()
    {
        return new Rect(
            gridOrigin.x,
            gridOrigin.y,
            gridDimensions.x * gridSize.x,
            gridDimensions.y * gridSize.y
        );
    }

    public Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        Vector2 position = worldPosition;
        Vector2 localPos = position - gridOrigin;

        int cellX = Mathf.FloorToInt(localPos.x / gridSize.x);
        int cellY = Mathf.FloorToInt(localPos.y / gridSize.y);

        cellX = Mathf.Clamp(cellX, 0, gridDimensions.x - 1);
        cellY = Mathf.Clamp(cellY, 0, gridDimensions.y - 1);

        return new Vector2Int(cellX, cellY);
    }

    public Vector3 GridToWorld(Vector2Int gridCoords)
    {
        return GetCellPosition(gridCoords);
    }

    public bool IsCellEmpty(Vector2Int gridCoords)
    {
        return !occupiedCells.ContainsKey(gridCoords);
    }

    public bool OccupyCell(Vector2Int gridCoords, GameObject occupyingObject)
    {
        if (!IsCellEmpty(gridCoords)) return false;

        occupiedCells[gridCoords] = occupyingObject;
        return true;
    }

    public void VacateCell(Vector2Int gridCoords)
    {
        if (occupiedCells.ContainsKey(gridCoords))
        {
            occupiedCells.Remove(gridCoords);
        }
    }

    public GameObject GetCellOccupant(Vector2Int gridCoords)
    {
        return occupiedCells.ContainsKey(gridCoords) ? occupiedCells[gridCoords] : null;
    }

    public List<Vector2Int> GetOccupiedCells()
    {
        return new List<Vector2Int>(occupiedCells.Keys);
    }

    public void ClearOccupiedCells()
    {
        occupiedCells.Clear();
    }

    public bool PlaceObjectInCell(GameObject obj, Vector2Int gridCoords)
    {
        if (!IsCellEmpty(gridCoords)) return false;

        Vector3 worldPosition = GridToWorld(gridCoords);
        obj.transform.position = worldPosition;

        OccupyCell(gridCoords, obj);

        return true;
    }

    public bool FindNearestEmptyCell(Vector3 fromPosition, out Vector2Int gridCoords, int maxRadius = 5)
    {
        Vector2Int startCoords = WorldToGrid(fromPosition);

        for (int radius = 0; radius <= maxRadius; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Abs(x) == radius || Mathf.Abs(y) == radius)
                    {
                        Vector2Int testCoords = startCoords + new Vector2Int(x, y);

                        if (testCoords.x >= 0 && testCoords.x < gridDimensions.x &&
                            testCoords.y >= 0 && testCoords.y < gridDimensions.y)
                        {
                            if (IsCellEmpty(testCoords))
                            {
                                gridCoords = testCoords;
                                return true;
                            }
                        }
                    }
                }
            }
        }

        gridCoords = Vector2Int.zero;
        return false;
    }

    [ContextMenu("Find WorkPanel")]
    public void FindWorkPanelEditor()
    {
        FindWorkPanel();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!showGrid || !enabled) return;
        DrawFullGrid();
    }

    private void OnDrawGizmos()
    {
        if (!showGrid || !enabled) return;

        if (alwaysShowInPanel)
        {
            DrawGridInPanelOnly();
        }
        else
        {
            DrawFullGrid();
        }
    }

    private void DrawFullGrid()
    {
        Rect panelBounds = GetWorkPanelBounds();

        for (int x = 0; x < gridDimensions.x; x++)
        {
            for (int y = 0; y < gridDimensions.y; y++)
            {
                Rect moduleBounds = GetModuleBounds(x, y);

                if (clipToPanel)
                {
                    if (IsModuleInsidePanel(moduleBounds, panelBounds))
                    {
                        DrawModuleClipped(moduleBounds, panelBounds, gridFillColor);
                    }
                }
                else
                {
                    DrawModule(moduleBounds, gridFillColor);
                }
            }
        }

        DrawGridLinesWithThickness(panelBounds);

        if (showCellNumbers)
        {
            DrawCellNumbers(panelBounds);
        }
    }

    private void DrawGridInPanelOnly()
    {
        Rect panelBounds = GetWorkPanelBounds();

        for (int x = 0; x < gridDimensions.x; x++)
        {
            for (int y = 0; y < gridDimensions.y; y++)
            {
                Rect moduleBounds = GetModuleBounds(x, y);

                if (IsModuleInsidePanel(moduleBounds, panelBounds))
                {
                    DrawModuleClipped(moduleBounds, panelBounds, gridFillColor);
                }
            }
        }

        DrawGridLinesWithThickness(panelBounds);

        if (showCellNumbers)
        {
            DrawCellNumbers(panelBounds);
        }
    }

    private void DrawGridLinesWithThickness(Rect panelBounds)
    {
        Handles.color = gridLineColor;
        
        float totalWidth = gridDimensions.x * gridSize.x;
        float totalHeight = gridDimensions.y * gridSize.y;
        
        for (int x = 0; x <= gridDimensions.x; x++)
        {
            float xPos = gridOrigin.x + x * gridSize.x;
            Vector3 start = new Vector3(xPos, gridOrigin.y, 0);
            Vector3 end = new Vector3(xPos, gridOrigin.y + totalHeight, 0);
            
            if (clipToPanel)
            {
                Vector3 clippedStart = ClipPointToBounds(start, panelBounds);
                Vector3 clippedEnd = ClipPointToBounds(end, panelBounds);
                
                if (IsLineSegmentVisible(clippedStart, clippedEnd, panelBounds))
                {
                    Handles.DrawAAPolyLine(lineThickness * 100, clippedStart, clippedEnd);
                }
            }
            else
            {
                Handles.DrawAAPolyLine(lineThickness * 100, start, end);
            }
        }
        
        for (int y = 0; y <= gridDimensions.y; y++)
        {
            float yPos = gridOrigin.y + y * gridSize.y;
            Vector3 start = new Vector3(gridOrigin.x, yPos, 0);
            Vector3 end = new Vector3(gridOrigin.x + totalWidth, yPos, 0);
            
            if (clipToPanel)
            {
                Vector3 clippedStart = ClipPointToBounds(start, panelBounds);
                Vector3 clippedEnd = ClipPointToBounds(end, panelBounds);
                
                if (IsLineSegmentVisible(clippedStart, clippedEnd, panelBounds))
                {
                    Handles.DrawAAPolyLine(lineThickness * 100, clippedStart, clippedEnd);
                }
            }
            else
            {
                Handles.DrawAAPolyLine(lineThickness * 100, start, end);
            }
        }
    }

    private void DrawCellNumbers(Rect panelBounds)
    {
        GUIStyle style = new GUIStyle();
        style.normal.textColor = cellNumberColor;
        style.fontSize = cellNumberSize;
        style.alignment = TextAnchor.MiddleCenter;

        for (int x = 0; x < gridDimensions.x; x++)
        {
            for (int y = 0; y < gridDimensions.y; y++)
            {
                Vector3 cellCenter = GetCellPosition(new Vector2Int(x, y));
                
                if (!clipToPanel || IsPointInsideBounds(cellCenter, panelBounds))
                {
                    Handles.Label(cellCenter, $"({x},{y})", style);
                }
            }
        }
    }

    private bool IsPointInsideBounds(Vector3 point, Rect bounds)
    {
        return point.x >= bounds.xMin && point.x <= bounds.xMax &&
               point.y >= bounds.yMin && point.y <= bounds.yMax;
    }

    private Rect GetWorkPanelBounds()
    {
        if (workPanel != null)
        {
            Vector3[] corners = new Vector3[4];
            workPanel.GetWorldCorners(corners);
            
            float minX = corners[0].x;
            float maxX = corners[2].x;
            float minY = corners[0].y;
            float maxY = corners[2].y;
            
            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }
        
        return new Rect(-1000, -1000, 2000, 2000);
    }

    private bool IsModuleInsidePanel(Rect moduleBounds, Rect panelBounds)
    {
        return moduleBounds.x < panelBounds.xMax &&
               moduleBounds.x + moduleBounds.width > panelBounds.xMin &&
               moduleBounds.y < panelBounds.yMax &&
               moduleBounds.y + moduleBounds.height > panelBounds.yMin;
    }

    private Vector3 ClipPointToBounds(Vector3 point, Rect bounds)
    {
        float x = Mathf.Clamp(point.x, bounds.xMin, bounds.xMax);
        float y = Mathf.Clamp(point.y, bounds.yMin, bounds.yMax);
        return new Vector3(x, y, point.z);
    }

    private bool IsLineSegmentVisible(Vector3 start, Vector3 end, Rect bounds)
    {
        int code1 = ComputeOutCode(start, bounds);
        int code2 = ComputeOutCode(end, bounds);
        
        if (code1 == 0 && code2 == 0)
            return true;
        
        if ((code1 & code2) != 0)
            return false;
        
        return true;
    }

    private int ComputeOutCode(Vector3 point, Rect bounds)
    {
        int code = 0;
        
        if (point.x < bounds.xMin)
            code |= 1;
        else if (point.x > bounds.xMax)
            code |= 2;
            
        if (point.y < bounds.yMin)
            code |= 4;
        else if (point.y > bounds.yMax)
            code |= 8;
            
        return code;
    }

    private Rect GetModuleBounds(int x, int y)
    {
        if (x < 0 || x >= gridDimensions.x || y < 0 || y >= gridDimensions.y)
        {
            return new Rect();
        }

        float xPos = gridOrigin.x + x * gridSize.x;
        float yPos = gridOrigin.y + y * gridSize.y;

        return new Rect(xPos, yPos, gridSize.x, gridSize.y);
    }

    private void DrawModule(Rect bounds, Color color)
    {
        Gizmos.color = color;
        Vector3 center = new Vector3(bounds.x + bounds.width / 2, bounds.y + bounds.height / 2, 0);
        Gizmos.DrawCube(center, new Vector3(bounds.width, bounds.height, 0.01f));
    }

    private void DrawModuleClipped(Rect moduleBounds, Rect panelBounds, Color color)
    {
        float xMin = Mathf.Max(moduleBounds.x, panelBounds.xMin);
        float xMax = Mathf.Min(moduleBounds.x + moduleBounds.width, panelBounds.xMax);
        float yMin = Mathf.Max(moduleBounds.y, panelBounds.yMin);
        float yMax = Mathf.Min(moduleBounds.y + moduleBounds.height, panelBounds.yMax);

        if (xMax > xMin && yMax > yMin)
        {
            Gizmos.color = color;
            Rect clippedRect = new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
            Vector3 center = new Vector3(clippedRect.x + clippedRect.width / 2, clippedRect.y + clippedRect.height / 2, 0);
            Gizmos.DrawCube(center, new Vector3(clippedRect.width, clippedRect.height, 0.01f));
        }
    }
#endif

    [ContextMenu("Refresh Grid")]
    public void RefreshGrid()
    {
#if UNITY_EDITOR
        SceneView.RepaintAll();
#endif
    }

    public void AlignGridToWorkPanel()
    {
        if (workPanel != null)
        {
            Vector3[] corners = new Vector3[4];
            workPanel.GetWorldCorners(corners);

            gridOrigin = corners[0];

            RefreshGrid();
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(LevelController))]
    public class LevelControllerEditor : Editor
    {
        private SerializedProperty gridSizeProp;
        private SerializedProperty gridOriginProp;
        private SerializedProperty gridDimensionsProp;
        private SerializedProperty showGridProp;
        private SerializedProperty gridLineColorProp;
        private SerializedProperty gridFillColorProp;
        private SerializedProperty lineThicknessProp;
        private SerializedProperty showCellNumbersProp;
        private SerializedProperty cellNumberColorProp;
        private SerializedProperty cellNumberSizeProp;
        private SerializedProperty clipToPanelProp;
        private SerializedProperty alwaysShowInPanelProp;
        private SerializedProperty enableSnappingProp;
        private SerializedProperty snapStrengthProp;
        private SerializedProperty snapOnlyWhenMovedProp;
        private SerializedProperty workPanelProp;

        private void OnEnable()
        {
            gridSizeProp = serializedObject.FindProperty("gridSize");
            gridOriginProp = serializedObject.FindProperty("gridOrigin");
            gridDimensionsProp = serializedObject.FindProperty("gridDimensions");
            showGridProp = serializedObject.FindProperty("showGrid");
            gridLineColorProp = serializedObject.FindProperty("gridLineColor");
            gridFillColorProp = serializedObject.FindProperty("gridFillColor");
            lineThicknessProp = serializedObject.FindProperty("lineThickness");
            showCellNumbersProp = serializedObject.FindProperty("showCellNumbers");
            cellNumberColorProp = serializedObject.FindProperty("cellNumberColor");
            cellNumberSizeProp = serializedObject.FindProperty("cellNumberSize");
            clipToPanelProp = serializedObject.FindProperty("clipToPanel");
            alwaysShowInPanelProp = serializedObject.FindProperty("alwaysShowInPanel");
            enableSnappingProp = serializedObject.FindProperty("enableSnapping");
            snapStrengthProp = serializedObject.FindProperty("snapStrength");
            snapOnlyWhenMovedProp = serializedObject.FindProperty("snapOnlyWhenMoved");
            workPanelProp = serializedObject.FindProperty("workPanel");
        }

        public override void OnInspectorGUI()
        {
            LevelController controller = (LevelController)target;
            
            serializedObject.Update();
            
            EditorGUILayout.LabelField("Grid Configuration", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(gridSizeProp);
            EditorGUILayout.PropertyField(gridOriginProp);
            EditorGUILayout.PropertyField(gridDimensionsProp);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Display Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(showGridProp);
            
            if (controller.showGrid)
            {
                EditorGUILayout.PropertyField(gridLineColorProp);
                EditorGUILayout.PropertyField(gridFillColorProp);
                EditorGUILayout.PropertyField(lineThicknessProp);
                EditorGUILayout.PropertyField(clipToPanelProp);
                EditorGUILayout.PropertyField(alwaysShowInPanelProp);
                
                EditorGUILayout.PropertyField(showCellNumbersProp);
                
                if (controller.showCellNumbers)
                {
                    EditorGUILayout.PropertyField(cellNumberColorProp);
                    EditorGUILayout.PropertyField(cellNumberSizeProp);
                }
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(workPanelProp);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Snap Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableSnappingProp);
            if (controller.enableSnapping)
            {
                EditorGUILayout.PropertyField(snapStrengthProp);
                EditorGUILayout.PropertyField(snapOnlyWhenMovedProp, new GUIContent("Snap Only When Moved"));
            }
            
            serializedObject.ApplyModifiedProperties();
            
            EditorGUILayout.Space(20);
            EditorGUILayout.LabelField("Grid Controls", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(controller.showGrid ? "Hide Grid" : "Show Grid", GUILayout.Height(25)))
            {
                controller.showGrid = !controller.showGrid;
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("Refresh Grid", GUILayout.Height(25)))
            {
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("Find WorkPanel", GUILayout.Height(25)))
            {
                controller.FindWorkPanelEditor();
                EditorUtility.SetDirty(controller);
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Quick Setup", EditorStyles.miniBoldLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("5x5"))
            {
                controller.gridDimensions = new Vector2Int(5, 5);
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("10x10"))
            {
                controller.gridDimensions = new Vector2Int(10, 10);
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("15x15"))
            {
                controller.gridDimensions = new Vector2Int(15, 15);
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Small (0.5)"))
            {
                controller.gridSize = new Vector2(0.5f, 0.5f);
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("Medium (1.0)"))
            {
                controller.gridSize = new Vector2(1f, 1f);
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("Large (2.0)"))
            {
                controller.gridSize = new Vector2(2f, 2f);
                controller.RefreshGrid();
                EditorUtility.SetDirty(controller);
            }
            
            if (GUILayout.Button("Align to Panel"))
            {
                controller.AlignGridToWorkPanel();
                EditorUtility.SetDirty(controller);
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Utility Functions", EditorStyles.miniBoldLabel);
            
            if (GUILayout.Button("Clear Occupied Cells"))
            {
                controller.ClearOccupiedCells();
                EditorUtility.SetDirty(controller);
            }
            
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Grid Information", EditorStyles.miniBoldLabel);
            
            Rect bounds = controller.GetGridBounds();
            EditorGUILayout.LabelField($"Grid Origin: ({controller.gridOrigin.x:F2}, {controller.gridOrigin.y:F2})");
            EditorGUILayout.LabelField($"Grid Center: ({controller.GridPosition.x:F2}, {controller.GridPosition.y:F2})");
            EditorGUILayout.LabelField($"Total Size: {bounds.width:F2} x {bounds.height:F2}");
            EditorGUILayout.LabelField($"Cell Count: {controller.gridDimensions.x * controller.gridDimensions.y}");
            EditorGUILayout.LabelField($"Occupied Cells: {controller.GetOccupiedCells().Count}");
            
            if (controller.gridDimensions.x * controller.gridDimensions.y > 100)
            {
                EditorGUILayout.HelpBox("Большая сетка может повлиять на производительность в режиме редактирования", MessageType.Warning);
            }
        }
    }
#endif
}