using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public event Action<eStateGame> StateChangedAction = delegate { };

    public enum eLevelMode
    {
        TIMER,
        MOVES,
        NEW_MODE,
        TIME_ATTACK
    }

    public enum eStateGame
    {
        SETUP,
        MAIN_MENU,
        GAME_STARTED,
        PAUSE,
        GAME_OVER,
        GAME_OVER_LOSE
    }

    private eStateGame m_state;
    public eStateGame State
    {
        get { return m_state; }
        private set
        {
            m_state = value;

            StateChangedAction(m_state);
        }
    }


    [SerializeField]private GameSettings m_gameSettings;


    private BoardController m_boardController;

    private UIMainManager m_uiMenu;

    private LevelCondition m_levelCondition;
    private AutoMode m_autoMode;

    private void Awake()
    {
        State = eStateGame.SETUP;

        m_gameSettings = Resources.Load<GameSettings>(Constants.GAME_SETTINGS_PATH);

        m_uiMenu = FindObjectOfType<UIMainManager>();
        m_uiMenu.Setup(this);
    }

    void Start()
    {
        State = eStateGame.MAIN_MENU;
    }

    // Update is called once per frame
    void Update()
    {
        if (m_boardController != null) m_boardController.Update();
    }


    internal void SetState(eStateGame state)
    {
        State = state;

        if(State == eStateGame.PAUSE)
        {
            DOTween.PauseAll();
        }
        else
        {
            DOTween.PlayAll();
        }
    }

    public void LoadAutoMode(AutoMode mode)
    {
        m_autoMode = mode;
    }

    public void LoadLevel(eLevelMode mode)
    {
        m_boardController = new GameObject("BoardController").AddComponent<BoardController>();

        //Start New gameplay setup board
        if (mode == eLevelMode.NEW_MODE || mode == eLevelMode.TIME_ATTACK)
        {
            // Start generate picked container
            Transform transformPrefab = Resources.Load<Transform>(Constants.PREFAB_TRANSFORM);
            List<Transform> transforms = new List<Transform>();

            float x = -3, y = -4;
            for (int i = 0; i < 5; i++)
            {
                Transform newPos = Instantiate(transformPrefab);
                newPos.parent = m_boardController.transform;
                newPos.SetPositionAndRotation(new Vector3(x, y, 0), Quaternion.identity);
                transforms.Add(newPos);
                x += 1.5f;
            }
            // End generate picked container

            if (mode == eLevelMode.TIME_ATTACK)
            {
                m_boardController.StartTimeAttackMode(this, m_gameSettings, transforms, m_autoMode, true);
            }

            if (mode == eLevelMode.NEW_MODE)
            {
                m_boardController.StartGameNewMode(this, m_gameSettings, transforms, m_autoMode);
            }
        }
        // End New gameplay setup board
        else
        {
            m_boardController.StartGame(this, m_gameSettings);
        }

        if (mode == eLevelMode.MOVES)
        {
            m_levelCondition = this.gameObject.AddComponent<LevelMoves>();
            m_levelCondition.Setup(m_gameSettings.LevelMoves, m_uiMenu.GetLevelConditionView(), m_boardController);
        }
        else if (mode == eLevelMode.TIMER)
        {
            m_levelCondition = this.gameObject.AddComponent<LevelTime>();
            m_levelCondition.Setup(m_gameSettings.LevelMoves, m_uiMenu.GetLevelConditionView(), this);
        }
        else if (mode == eLevelMode.NEW_MODE)
        {
            m_levelCondition = this.gameObject.AddComponent<LevelNewMode>();
            m_levelCondition.Setup(m_boardController, m_gameSettings.BoardSizeX * m_gameSettings.BoardSizeY);
        }
        else if (mode == eLevelMode.TIME_ATTACK)
        {
            m_levelCondition = this.gameObject.AddComponent<LevelTimeAttack>();
            m_levelCondition.Setup(m_boardController, m_gameSettings.BoardSizeX * m_gameSettings.BoardSizeY,
                                    m_gameSettings.LevelTimeAttack, m_uiMenu.GetLevelConditionView(), this);
        }

        m_levelCondition.ConditionCompleteEvent += GameOver;
        m_levelCondition.ConditionFailedEvent += GameOverLose;

        State = eStateGame.GAME_STARTED;
    }

    public void GameOver()
    {
        StartCoroutine(WaitBoardController(eStateGame.GAME_OVER));
    }

    public void GameOverLose()
    {
        StartCoroutine(WaitBoardController(eStateGame.GAME_OVER_LOSE)); 
    }

    internal void ClearLevel()
    {
        if (m_boardController)
        {
            m_boardController.Clear();
            Destroy(m_boardController.gameObject);
            m_boardController = null;
        }
    }

    private IEnumerator WaitBoardController(eStateGame stateGame)
    {
        while (m_boardController.IsBusy)
        {
            yield return new WaitForEndOfFrame();
        }

        yield return new WaitForSeconds(1f);

        State = stateGame;

        if (m_levelCondition != null)
        {
            m_levelCondition.ConditionCompleteEvent -= GameOver;

            Destroy(m_levelCondition);
            m_levelCondition = null;
        }
    }
}
