using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelNewMode : LevelCondition
{
    private int m_tiles;

    private BoardController m_board;

    public override void Setup(BoardController board, int tiles)
    {
        base.Setup(board, tiles);

        m_board = board;
        m_tiles = tiles;
        m_board.OnPickedMatch += OnMove;
        m_board.OnLose += OnLose;
    }

    private void OnMove()
    {
        m_tiles -= 3;

        if (m_tiles <= 0)
        {
            OnConditionComplete();
        }
    }

    private void OnLose()
    {
        OnConditionFailed();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }
}
