using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using UnityEngine;

public class BoardController : MonoBehaviour
{
    public event Action OnMoveEvent = delegate { };
    public event Action OnPickedMatch = delegate { };
    public event Action OnLose = delegate { };

    public bool IsBusy { get; private set; }

    private Board m_board;

    private GameManager m_gameManager;

    private bool m_isDragging;

    private Camera m_cam;

    private Collider2D m_hitCollider;

    private GameSettings m_gameSettings;

    private List<Cell> m_potentialMatch;

    private float m_timeAfterFill;

    private bool m_hintIsShown;

    private bool m_lockHintShow;

    private bool m_isNewMode;

    private bool m_gameOver;

    private int m_oneclick = 1;

    private bool m_CanResetPos;

    private bool m_hasReset;

    private AutoMode m_autoMode;

    private Cell[] m_pickedCContainer = new Cell[5];
    private List<Transform> m_pickedTransformList = new List<Transform>();

    public void StartGame(GameManager gameManager, GameSettings gameSettings)
    {
        m_gameManager = gameManager;

        m_gameSettings = gameSettings;

        m_gameManager.StateChangedAction += OnGameStateChange;

        m_cam = Camera.main;

        m_autoMode = AutoMode.Manual;

        m_board = new Board(this.transform, gameSettings);

        Fill();
    }

    public void StartTimeAttackMode(GameManager gameManager, GameSettings gameSettings, List<Transform> transforms, AutoMode mode, bool resetPos)
    {
        m_CanResetPos = resetPos;

        StartGameNewMode(gameManager, gameSettings, transforms, mode);
    }

    public void StartGameNewMode(GameManager gameManager, GameSettings gameSettings, List<Transform> transforms, AutoMode mode)
    {
        m_gameManager = gameManager;

        m_gameSettings = gameSettings;

        m_pickedTransformList = transforms;

        m_gameManager.StateChangedAction += OnGameStateChange;

        m_cam = Camera.main;

        m_board = new Board(this.transform, gameSettings);

        m_lockHintShow = true;

        m_isNewMode = true;

        m_autoMode = mode;

        m_board.FillNewMode();

        if (m_autoMode != AutoMode.Manual)
        {
            if (m_autoMode == AutoMode.AutoPlay)
            {
                StartCoroutine(AutoPlay());
            }

            if (m_autoMode == AutoMode.AutoLose)
            {
                StartCoroutine(AutoLose());
            }
        }
    }

    private void Fill()
    {
        m_board.Fill();
        FindMatchesAndCollapse();
    }

    private void OnGameStateChange(GameManager.eStateGame state)
    {
        switch (state)
        {
            case GameManager.eStateGame.GAME_STARTED:
                IsBusy = false;
                break;
            case GameManager.eStateGame.PAUSE:
                IsBusy = true;
                break;
            case GameManager.eStateGame.GAME_OVER:
                m_gameOver = true;
                if (!m_isNewMode) StopHints();
                break;
        }
    }

    public void Update()
    {
        if (m_gameOver) return;
        if (IsBusy) return;
        if (m_autoMode != AutoMode.Manual) return;

        if (!m_lockHintShow && !m_hintIsShown)
        {
            m_timeAfterFill += Time.deltaTime;
            if (m_timeAfterFill > m_gameSettings.TimeForHint)
            {
                m_timeAfterFill = 0f;
                ShowHint();
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            var hit = Physics2D.Raycast(m_cam.ScreenToWorldPoint(Input.mousePosition), Vector2.zero);
            if (hit.collider != null)
            {
                m_isDragging = true;
                m_hitCollider = hit.collider;

                //New gameplay logic
                if (m_isNewMode && m_oneclick == 1)
                {
                    m_oneclick += 1;
                    Cell cell = m_hitCollider.GetComponent<Cell>();

                    StartCoroutine(SetCellToPickContainer(cell));
                }
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            ResetRayCast();
        }

        if (!m_isNewMode && Input.GetMouseButton(0) && m_isDragging)
        {
            var hit = Physics2D.Raycast(m_cam.ScreenToWorldPoint(Input.mousePosition), Vector2.zero);
            if (hit.collider != null)
            {
                if (m_hitCollider != null && m_hitCollider != hit.collider)
                {
                    StopHints();

                    Cell c1 = m_hitCollider.GetComponent<Cell>();
                    Cell c2 = hit.collider.GetComponent<Cell>();
                    if (AreItemsNeighbor(c1, c2))
                    {
                        IsBusy = true;
                        SetSortingLayer(c1, c2);
                        m_board.Swap(c1, c2, () =>
                        {
                            FindMatchesAndCollapse(c1, c2);
                        });

                        ResetRayCast();
                    }
                }
            }
            else
            {
                ResetRayCast();
            }
        }
    }

    private void ResetRayCast()
    {
        m_isDragging = false;
        m_hitCollider = null;
        m_oneclick = 1;
    }

    private void FindMatchesAndCollapse(Cell cell1, Cell cell2)
    {
        if (cell1.Item is BonusItem)
        {
            cell1.ExplodeItem();
            StartCoroutine(ShiftDownItemsCoroutine());
        }
        else if (cell2.Item is BonusItem)
        {
            cell2.ExplodeItem();
            StartCoroutine(ShiftDownItemsCoroutine());
        }
        else
        {
            List<Cell> cells1 = GetMatches(cell1);
            List<Cell> cells2 = GetMatches(cell2);

            List<Cell> matches = new List<Cell>();
            matches.AddRange(cells1);
            matches.AddRange(cells2);
            matches = matches.Distinct().ToList();

            if (matches.Count < m_gameSettings.MatchesMin)
            {
                m_board.Swap(cell1, cell2, () =>
                {
                    IsBusy = false;
                });
            }
            else
            {
                OnMoveEvent();

                CollapseMatches(matches, cell2);
            }
        }
    }

    private void FindMatchesAndCollapse()
    {
        List<Cell> matches = m_board.FindFirstMatch();

        if (matches.Count > 0)
        {
            CollapseMatches(matches, null);
        }
        else
        {
            m_potentialMatch = m_board.GetPotentialMatches();
            if (m_potentialMatch.Count > 0)
            {
                IsBusy = false;

                m_timeAfterFill = 0f;
            }
            else
            {
                //StartCoroutine(RefillBoardCoroutine());
                StartCoroutine(ShuffleBoardCoroutine());
            }
        }
    }

    private List<Cell> GetMatches(Cell cell)
    {
        List<Cell> listHor = m_board.GetHorizontalMatches(cell);
        if (listHor.Count < m_gameSettings.MatchesMin)
        {
            listHor.Clear();
        }

        List<Cell> listVert = m_board.GetVerticalMatches(cell);
        if (listVert.Count < m_gameSettings.MatchesMin)
        {
            listVert.Clear();
        }

        return listHor.Concat(listVert).Distinct().ToList();
    }

    private void CollapseMatches(List<Cell> matches, Cell cellEnd)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            matches[i].ExplodeItem();
        }

        if (matches.Count > m_gameSettings.MatchesMin)
        {
            m_board.ConvertNormalToBonus(matches, cellEnd);
        }

        StartCoroutine(ShiftDownItemsCoroutine());
    }

    private IEnumerator ShiftDownItemsCoroutine()
    {
        m_board.ShiftDownItems();

        yield return new WaitForSeconds(0.2f);

        m_board.FillGapsWithNewItems();

        yield return new WaitForSeconds(0.2f);

        FindMatchesAndCollapse();
    }

    private IEnumerator RefillBoardCoroutine()
    {
        m_board.ExplodeAllItems();

        yield return new WaitForSeconds(0.2f);

        m_board.Fill();

        yield return new WaitForSeconds(0.2f);

        FindMatchesAndCollapse();
    }

    private IEnumerator ShuffleBoardCoroutine()
    {
        m_board.Shuffle();

        yield return new WaitForSeconds(0.3f);

        FindMatchesAndCollapse();
    }


    private void SetSortingLayer(Cell cell1, Cell cell2)
    {
        if (cell1.Item != null) cell1.Item.SetSortingLayerHigher();
        if (cell2.Item != null) cell2.Item.SetSortingLayerLower();
    }

    private bool AreItemsNeighbor(Cell cell1, Cell cell2)
    {
        return cell1.IsNeighbour(cell2);
    }

    internal void Clear()
    {
        if (m_isNewMode) return;

        m_board.Clear();
    }

    private void ShowHint()
    {
        m_hintIsShown = true;
        foreach (var cell in m_potentialMatch)
        {
            cell.AnimateItemForHint();
        }
    }

    private void StopHints()
    {
        m_hintIsShown = false;
        foreach (var cell in m_potentialMatch)
        {
            cell.StopHintAnimation();
        }

        m_potentialMatch.Clear();
    }

    private IEnumerator AutoPlay()
    {
        yield return new WaitForSeconds(0.5f);

        List<Cell> cellList = GetComponentsInChildren<Cell>().ToList();
        Cell currentCell = null;

        while (cellList.Count > 0)
        {
            yield return new WaitForSeconds(0.5f);

            Cell randCell;

            if (currentCell == null)
            {
                randCell = cellList[UnityEngine.Random.Range(0, cellList.Count)];
                currentCell = randCell;

                yield return StartCoroutine(SetCellToPickContainer(randCell));
            }
            else
            {
                randCell = cellList[UnityEngine.Random.Range(0, cellList.Count)];
                while (!currentCell.IsSameType(randCell))
                {
                    randCell = cellList[UnityEngine.Random.Range(0, cellList.Count)];
                }

                yield return StartCoroutine(SetCellToPickContainer(randCell));
            }

            cellList.Remove(randCell);
        }
    }

    private IEnumerator AutoLose()
    {
        yield return new WaitForSeconds(0.5f);

        List<Cell> cellList = GetComponentsInChildren<Cell>().ToList();
        Cell currentCell = null;

        while (cellList.Count > 0)
        {
            yield return new WaitForSeconds(0.5f);

            Cell randCell;

            randCell = cellList[UnityEngine.Random.Range(0, cellList.Count)];

            if (currentCell == null)
            {
                currentCell = randCell;

                SetCellToPickContainer(randCell);
            }
            else
            {
                while (currentCell.IsSameType(randCell))
                {
                    randCell = cellList[UnityEngine.Random.Range(0, cellList.Count)];
                }

                currentCell = randCell;

                SetCellToPickContainer(randCell);
            }

            cellList.Remove(randCell);
        }
    }

    // Set picked cell to picked container
    private IEnumerator SetCellToPickContainer(Cell cell)
    {
        if (m_CanResetPos)
        {
            StartCoroutine(CheckInContainer(cell));
        }

        if (!m_hasReset)
        {
            for (int i = 0; i < m_pickedCContainer.Length; i++)
            {
                if (m_pickedCContainer[i] == null)
                {
                    m_pickedCContainer[i] = cell;

                    cell.transform.position = m_pickedTransformList[i].position;
                    StartCoroutine(MoveToContainer(cell, m_pickedTransformList[i]));

                    yield return new WaitForSeconds(0.5f);
                    
                    // Call check per move
                    CheckMatchInPickedContainer(i);
                    break;
                }
            }
        }

        m_hasReset = false;

        yield return null;
    }

    // Check for matches in the picked container
    private void CheckMatchInPickedContainer(int index)
    {
        if (index < 2) return;

        if (index == 4)
        {
            if (!m_pickedCContainer[index].Item.IsSameType(m_pickedCContainer[index - 1].Item)
            && !m_pickedCContainer[index].Item.Cell.IsSameType(m_pickedCContainer[index - 2].Item.Cell))
            {
                OnLose();
            }
        }

        if (m_pickedCContainer[index].Item.IsSameType(m_pickedCContainer[index - 1].Item)
        && m_pickedCContainer[index].Item.Cell.IsSameType(m_pickedCContainer[index - 2].Item.Cell))
        {
            m_pickedCContainer[index].ExplodeItem();
            m_pickedCContainer[index - 1].ExplodeItem();
            m_pickedCContainer[index - 2].ExplodeItem();

            Destroy(m_pickedCContainer[index].gameObject);
            Destroy(m_pickedCContainer[index - 1].gameObject);
            Destroy(m_pickedCContainer[index - 2].gameObject);

            m_pickedCContainer[index] = null;
            m_pickedCContainer[index - 1] = null;
            m_pickedCContainer[index - 2] = null;

            OnPickedMatch();
        }
    }

    // Check cell in picked container
    private IEnumerator CheckInContainer(Cell cell)
    {
        for (int i = 0; i < m_pickedCContainer.Length; i++)
        {
            if (m_pickedCContainer[i] == null) continue;

            if (cell.transform.position == m_pickedTransformList[i].position)
            {
                m_pickedCContainer[i] = null;
                cell.transform.position = cell.boardPos;
                StartCoroutine(MoveToBoard(cell, cell.boardPos));
                StartCoroutine(SortingPickContainer(i));

                m_hasReset = true;
                yield return new WaitForSeconds(0.5f);
                break;
            }
        }


        yield return null;
    }

    // Sorting picked container
    private IEnumerator SortingPickContainer(int index)
    {
        for (int i = index; i < m_pickedCContainer.Length - 1; i++)
        {
            if (m_pickedCContainer[i + 1] != null)
            {
                m_pickedCContainer[i + 1].transform.position = m_pickedTransformList[i].position;
                StartCoroutine(MoveToContainer(m_pickedCContainer[i + 1], m_pickedTransformList[i]));
            }

            yield return new WaitForSeconds(0.5f);

            m_pickedCContainer[i] = m_pickedCContainer[i + 1];
            m_pickedCContainer[i + 1] = null;
        }
    }

    private IEnumerator MoveToContainer(Transform from, Transform to)
    {
        float duration = 0.5f;
        float elapsed = 0f;

        Vector3 startPosition = from.position;
        Vector3 targetPosition = to.position;

        while (elapsed < duration)
        {
            m_oneclick += 1;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            from.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        m_oneclick = 1;

        from.position = targetPosition;
    }

    private IEnumerator MoveToContainer(Cell from, Transform to)
    {
        float duration = 0.5f;
        float elapsed = 0f;

        Vector3 startPosition = from.Item.View.position;
        Vector3 targetPosition = to.position;
        from.Item.SetSortingLayerHigher();

        while (elapsed < duration)
        {
            m_oneclick += 1;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            from.Item.SetViewPosition(Vector3.Lerp(startPosition, targetPosition, t));
            yield return null;
        }

        m_oneclick = 1;

        from.Item.SetViewPosition(targetPosition);
        from.Item.SetSortingLayerLower();
    }

    private IEnumerator MoveToBoard(Cell from, Vector3 to)
    {
        float duration = 0.5f;
        float elapsed = 0f;

        Vector3 startPosition = from.Item.View.position;
        from.Item.SetSortingLayerHigher();

        while (elapsed < duration)
        {
            m_oneclick += 1;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            from.Item.SetViewPosition(Vector3.Lerp(startPosition, to, t));
            yield return null;
        }

        m_oneclick = 1;

        from.Item.SetViewPosition(to);
        from.Item.SetSortingLayerLower();
    }
}
