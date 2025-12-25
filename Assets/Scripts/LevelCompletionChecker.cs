using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

public class LevelCompletionChecker : MonoBehaviour
{
    [SerializeField] private GameObject winPanel;

    private int totalEmptyCells = 0;
    private int filledCells = 0;
    private int correctMatches = 0;

    private List<EmptyController> allEmptyCells = new List<EmptyController>();
    private List<BlockController> allBlocks = new List<BlockController>();

    private void Awake()
    {
        FindAllCellsAndBlocks();
        InitializeCounters();
        
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
    }

    private void Start()
    {

    }

    private void Update()
    {
        CheckLevelCompletion();
    }

    private void FindAllCellsAndBlocks()
    {
        allEmptyCells.Clear();
        EmptyController[] emptyControllers = FindObjectsOfType<EmptyController>();
        allEmptyCells.AddRange(emptyControllers);

        allBlocks.Clear();
        BlockController[] blockControllers = FindObjectsOfType<BlockController>();
        allBlocks.AddRange(blockControllers);
    }

    private void InitializeCounters()
    {
        totalEmptyCells = allEmptyCells.Count;
    }

    public void CheckLevelCompletion()
    {
        if (totalEmptyCells == 0) return;

        filledCells = 0;
        correctMatches = 0;

        foreach (EmptyController cell in allEmptyCells)
        {
            BlockController blockInCell = GetBlockInCell(cell);

            if (blockInCell != null)
            {
                filledCells++;

                if (cell.GetHashIndex() == blockInCell.GetHashIndex())
                {
                    correctMatches++;
                }
            }
        }

        if (filledCells == totalEmptyCells && correctMatches == totalEmptyCells)
        {
            ShowWinPanel();
        }
    }

    private BlockController GetBlockInCell(EmptyController cell)
    {
        foreach (Transform child in cell.transform)
        {
            BlockController block = child.GetComponent<BlockController>();
            if (block != null)
            {
                return block;
            }
        }
        return null;
    }

    private void ShowWinPanel()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(true);
            SetGameplayInteractivity(false);
        }
    }

    public void HideWinPanel()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(false);
            SetGameplayInteractivity(true);
        }
    }

    private void SetGameplayInteractivity(bool isActive)
    {
        foreach (BlockController block in allBlocks)
        {
            if (block.canvasGroup != null)
            {
                block.canvasGroup.blocksRaycasts = isActive;
            }
        }
    }

    public void ForceCheck()
    {
        CheckLevelCompletion();
    }
}