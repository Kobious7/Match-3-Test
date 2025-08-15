Task 1: Re-Skin all items into Fish

- Create fish prefabs and name them wish "fish" + from "01-07" and place them in Resources/prefabs folder.
- In Constants.cs, change: public const string PREFAB_NORMAL_TYPE_(ONE-SEVEN) = "prefabs/itemNormal(01-07)".

Task 2: Change the GamePlay

- On Editor, in Panel Home, add 3 btn: btnNewmode, btnAutoPlay, btnAutoLose.
- In LevelCondition.cs, add: public event Action ConditionFailedEvent = delegate { } to check lose and a method OnConditionFailed to invoke this event,
add new mothod: public virtual void Setup(BoardController board, int tiles) for new gameplay setup.

- In Board.cs:
    + Add a FillNewMode() method for new gameplay. Logic of this: 
        Create a  Nlist store N (N = boardX * boardY / 3 and boardX * boardY must % 3 == 0) tiles (EX: boardX = 3, boardY = 8 => N = 8),
        Create a x3list store x3 per tiles and shuffle this list, after fill to the board.
    + Add more properties to lock showHint, findMatchesAndCollapse method.
    + Add main logic in if (Input.GetMouseDown(0)) for play new gameplay.

- In BoardController.cs
    + Add StartGanmeNewMode() for starting new gameplay.

- Create a prefab for picked container slot, and set it path in Constants.cs: public const string PREFAB_TRANSFORM = "prefabs/transform".

- In LevelCondition.cs add new Setup method for new gameplay.

- Add LevelNewMode.cs to setup gameplay end condition.

- In GameManager.cs, add more logic in LoadLevel method for new gameplay: 
    + Add enum eLevelMode.NEW_MODE.
    + Add AutoMode.cs to store enum mode: Manual - Player Play, AutoPlay - Auto play to win, AutoLose - Auto player to lose.
    + Add enum eStateGame: GAME_OVER_LOSE.
    + Add GameOverLose() method to set GAME_OVER_LOSE.
    + In LoadLevel() method: Create picked container if mode is NEW_MODE before start game.

- Add UIPanelGameOverLose.cs for Showing level lose.

- In UIMainManger.cs: 
    + OnGameStatChangeMethod: add case for GAME_OVER_LOSE to Show UIPanelOverLose.
    + Add LoadLevel for new gameplay: manual play, autoplay, autolose.

- In UIPanelMain.cs:
    + Add Button btnNewMode, btnAutoPlay, btnAutoLose, add LoadLevel click listner for these button.

Task 3:

- In BoardController.cs
    + Add Coroutine to make move animation with Vector3.Lerp().
    + Add StartGameTimeAttack() for Time Attack mode.

- In LevelCondition.cs add new Setup method for time attack.

- Add LevelTimeAttack.cs to setup Time Attack gameplay end condition.

- In UIMainManger.cs:
    + Add LoadLevel for Time Attack.

- In UIPanelMain.cs:
    + Add Button btnTimeAttack for the button.