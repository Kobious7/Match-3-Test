using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class LevelTimeAttack : LevelCondition
{
    private int m_tiles;

    private float m_time;
    private GameManager m_mngr;

    private BoardController m_board;

    public override void Setup(BoardController board, int tiles, float value, Text txt, GameManager mngr)
    {
        base.Setup(board, tiles, value, txt, mngr);

        m_board = board;
        m_tiles = tiles;
        m_time = value;
        m_mngr = mngr;

        m_board.OnPickedMatch += OnMove;

        UpdateText();
    }

    private void Update()
    {
        if (m_conditionCompleted) return;

        if (m_mngr.State != GameManager.eStateGame.GAME_STARTED) return;

        m_time -= Time.deltaTime;

        UpdateText();

        if (m_time <= -1f)
        {
            OnConditionFailed();
        }
    }

    private void OnMove()
    {
        m_tiles -= 3;

        if (m_tiles <= 0)
        {
            OnConditionComplete();
        }
    }

    protected override void OnDestroy()
    {
        if (m_board != null) m_board.OnMoveEvent -= OnMove;

        base.OnDestroy();
    }
    
    protected override void UpdateText()
    {
        if (m_time < 0f) return;

        m_txt.text = string.Format("TIME:\n{0:00}", m_time);
    }
}
