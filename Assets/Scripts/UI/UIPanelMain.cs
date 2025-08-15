using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIPanelMain : MonoBehaviour, IMenu
{
    // [SerializeField] private Button btnTimer;

    [SerializeField] private Button btnMoves;
    [SerializeField] private Button btnNewMode;
    [SerializeField] private Button btnAutoPlay;
    [SerializeField] private Button btnAutoLose;
    [SerializeField] private Button btnTimeAttack;

    private UIMainManager m_mngr;

    private void Awake()
    {
        btnMoves.onClick.AddListener(OnClickMoves);
        //btnTimer.onClick.AddListener(OnClickTimer);
        btnNewMode.onClick.AddListener(OnClickNewMode);
        btnAutoPlay.onClick.AddListener(OnClickAutoPlay);
        btnAutoLose.onClick.AddListener(OnClickAutoLose);
        btnTimeAttack.onClick.AddListener(OnClickTimeAttack);
    }

    private void OnDestroy()
    {
        if (btnMoves) btnMoves.onClick.RemoveAllListeners();
        //if (btnTimer) btnTimer.onClick.RemoveAllListeners();
        if (btnNewMode) btnNewMode.onClick.RemoveAllListeners();
        if (btnAutoPlay) btnAutoPlay.onClick.RemoveAllListeners();
        if (btnAutoLose) btnAutoLose.onClick.RemoveAllListeners();
        if (btnTimeAttack) btnTimeAttack.onClick.RemoveAllListeners();
    }

    public void Setup(UIMainManager mngr)
    {
        m_mngr = mngr;
    }

    private void OnClickTimer()
    {
        m_mngr.LoadLevelTimer();
    }

    private void OnClickMoves()
    {
        m_mngr.LoadLevelMoves();
    }

    private void OnClickNewMode()
    {
        m_mngr.LoadLevelNewMode();
    }

    private void OnClickAutoPlay()
    {
        m_mngr.LoadLevelNewModeAutoPlay();
    }

    private void OnClickAutoLose()
    {
        m_mngr.LoadLevelNewModeAutoLose();
    }

    private void OnClickTimeAttack()
    {
        m_mngr.LoadLevelTimeAttack();
    }

    public void Show()
    {
        this.gameObject.SetActive(true);
    }

    public void Hide()
    {
        this.gameObject.SetActive(false);
    }
}
