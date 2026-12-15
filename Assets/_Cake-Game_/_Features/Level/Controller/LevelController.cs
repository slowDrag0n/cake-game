using DG.Tweening;
//using GameAnalyticsSDK;
using UnityEngine;

public class LevelController : MonoBehaviour
{
    public bool TestMode = false;
    public int TestLevel = 0;
    [Space]
    public LevelCharacter[] LevelCharacters;
    public Level[] GameLevels;

    Level _currentLevel;
    int _currentLevelIndex;
    bool _gameOver;

    private void OnEnable()
    {
        EventManager.OnStartGame += LoadLevel;
        EventManager.OnStartGameLevel += StartLevel;
        EventManager.OnStopGameLevel += EndLevel;
        EventManager.OnWinLevel += OnLevelWin;
        EventManager.OnFailLevel += OnLevelFail;
        EventManager.OnGetLevelCharacter += GetLevelCharacter;
        EventManager.OnGetLevelName += GetLevelName;
    }

    private void OnDisable()
    {
        EventManager.OnStartGame -= LoadLevel;
        EventManager.OnStartGameLevel -= StartLevel;
        EventManager.OnStopGameLevel -= EndLevel;
        EventManager.OnWinLevel -= OnLevelWin;
        EventManager.OnFailLevel -= OnLevelFail;
        EventManager.OnGetLevelCharacter -= GetLevelCharacter;
        EventManager.OnGetLevelName -= GetLevelName;
    }

    private void Start()
    {
        int levelToLoad = Profile.Level;

        LoadLevel(levelToLoad);

        //SoundController.Instance.PlayBgm();
    }

    void LoadLevel(int levelIndex)
    {
        _currentLevelIndex = levelIndex;

        if(TestMode)
            _currentLevelIndex = TestLevel;

        if(_currentLevelIndex >= GameLevels.Length)
            _currentLevelIndex = _currentLevelIndex % GameLevels.Length;

        if(_currentLevel != null)
        {
            Destroy(_currentLevel.gameObject);
            _currentLevel = null;
        }

        _currentLevel = Instantiate(GameLevels[_currentLevelIndex]);

        _gameOver = false;

        //_currentLevel.SetPlayState();

        StartLevel();

        // TODO (Analytics): Log level start.
        //GAManager.Instance.LogLevelStart(Profile.Level+1);
    }

    void StartLevel()
    {
        if(_currentLevel == null)
            return;

        _currentLevel.gameObject.SetActive(true);
    }

    void EndLevel()
    {
        if(_currentLevel == null)
            return;

        _currentLevel.gameObject.SetActive(false);
    }

    void OnLevelWin()
    {
        if(_gameOver)
            return;

        _gameOver = true;

        // TODO (Analytics): Log level end (win).
        //GAManager.Instance.LogLevelEnd(Profile.Level+1, true);

        Profile.Level += 1;
        LoadLevel(Profile.Level);
    }

    void OnLevelFail()
    {
        if(_gameOver)
            return;

        _gameOver = true;

        EventManager.DoFireHideUiEvent(UiType.Hud);

        //_currentLevel.SetLoseState();
        DOVirtual.DelayedCall(1.15f, delegate
        {
            EventManager.DoFireShowUiEvent(UiType.LevelFail);

            // TODO (Analytics): Log level end (fail).
            //AnalyticsManager.Instance.LogLevelEnd(Profile.Level, false);
            // TODO (Ads): Show interstitial on level fail.
            //AdsManager.Ins.ShowInterstitialAd();
        });

        Profile.LevelsFinishedCounter++;
    }

    LevelCharacter GetLevelCharacter()
    {
        return LevelCharacters[Profile.Level % LevelCharacters.Length];
    }

    string GetLevelName()
    {
        return $"Level_{Profile.Level + 1}";
    }

}
