using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class Menus : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] RivetView rivetView;
    [SerializeField] GameObject hud;

    [Header("Panels")]
    [SerializeField] GameObject mainPanel;
    [SerializeField] GameObject recordsPanel;
    [SerializeField] GameObject howToPanel;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject newRecordPanel;

    [Header("Main")]
    [SerializeField] GameObject exitButton;
    [SerializeField] GameObject rulesButton;

    [Header("Records")]
    [SerializeField, Range(1, 10)] int recordsCount = 10;
    [SerializeField] TMP_Text recordNames;
    [SerializeField] TMP_Text recordScores;

    [Header("How to play")]
    [SerializeField] ScrollRect howToScroll;
    [SerializeField] TMP_Text howToCloseLabel;

    [Header("Game over")]
    [SerializeField] TMP_Text gameOverText;
    [SerializeField] float restartDelay = 0.75f;

    [Header("New record")]
    [SerializeField] TMP_Text newRecordText;
    [SerializeField] TMP_InputField nameInput;
    [SerializeField] int maxNameLength = 8;
    [SerializeField] string defaultName = "RIVET";

    const string SeenHowToKey = "RivetRush.SeenHowTo";

    GameObject[] allPanels;
    GameObject current;
    GameObject howToReturn;
    bool howToPausedGame;
    bool playAfterHowTo;
    float gameOverShownAt;

    void Awake()
    {
        Leaderboard.Size = recordsCount;
        allPanels = new[] { mainPanel, recordsPanel, howToPanel, gameOverPanel, newRecordPanel };
        game.GameEnded += OnGameEnded;

        if (nameInput)
            nameInput.characterLimit = maxNameLength;

        bool web = Application.platform == RuntimePlatform.WebGLPlayer;
        if (exitButton) exitButton.SetActive(!web);
        if (rulesButton) rulesButton.SetActive(web);
    }

    void Start()
    {
        if (GameManager.AutoStart)
        {
            GameManager.AutoStart = false;
            rivetView.SetAside(false, true);
            Play();
        }
        else
        {
            ShowMain();
        }
    }

    void Update()
    {
        bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (!space) return;

        if (current == mainPanel) Play();
        else if (current == gameOverPanel && Time.time - gameOverShownAt > restartDelay) Retry();
    }

    void Show(GameObject panel)
    {
        current = panel;
        foreach (var p in allPanels)
            if (p) p.SetActive(p == panel);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        rivetView.SetAside(panel != null);
        rivetView.SetMood(MoodFor(panel));
        if (hud) hud.SetActive(panel == null);
    }

    RivetView.Mood MoodFor(GameObject panel)
    {
        if (panel == mainPanel) return RivetView.Mood.Wave;
        if (panel == recordsPanel || panel == howToPanel) return RivetView.Mood.Read;
        if (panel == gameOverPanel) return RivetView.Mood.Crying;
        if (panel == newRecordPanel) return RivetView.Mood.Celebrate;
        return RivetView.Mood.Idle;
    }

    public void Play()
    {
        if (game.HasStarted)
        {
            game.Restart();
            return;
        }
        if (PlayerPrefs.GetInt(SeenHowToKey, 0) == 0)
        {
            playAfterHowTo = true;
            ShowHowTo();
            return;
        }
        Show(null);
        game.StartGame();
    }

    public void ShowMain() => Show(mainPanel);

    public void ShowRecords()
    {
        FillRecords();
        Show(recordsPanel);
    }

    public void ShowHowTo()
    {
        if (current == howToPanel) return;

        howToPausedGame = game.IsPlaying && !game.IsPaused;
        howToReturn = current;
        if (howToPausedGame) game.SetPaused(true);

        Show(howToPanel);
        if (howToCloseLabel) howToCloseLabel.text = playAfterHowTo ? "Play" : "Back";
        if (howToScroll) howToScroll.verticalNormalizedPosition = 1f;

        PlayerPrefs.SetInt(SeenHowToKey, 1);
        PlayerPrefs.Save();
    }

    public void CloseHowTo()
    {
        if (playAfterHowTo)
        {
            playAfterHowTo = false;
            Play();
            return;
        }
        if (howToPausedGame)
        {
            howToPausedGame = false;
            game.SetPaused(false);
            Show(null);
        }
        else
        {
            Show(howToReturn);
            if (howToReturn == gameOverPanel) gameOverShownAt = Time.time;
            if (howToReturn == newRecordPanel) FocusNameInput();
        }
    }

    void FillRecords()
    {
        List<RecordEntry> list = Leaderboard.Load();
        var names = new StringBuilder();
        var scores = new StringBuilder();

        for (int i = 0; i < recordsCount; i++)
        {
            bool has = i < list.Count;
            names.AppendLine($"{i + 1,2}. {(has ? list[i].name : "---")}");
            scores.AppendLine(has ? list[i].score.ToString("D5") : "-----");
        }

        if (recordNames) recordNames.text = names.ToString();
        if (recordScores) recordScores.text = scores.ToString();
    }

    void OnGameEnded()
    {
        if (Leaderboard.Qualifies(game.Score))
        {
            if (newRecordText) newRecordText.text = $"Your score:\n{game.Score:D5}\n\nEnter nickname:";
            Show(newRecordPanel);
            nameInput.text = "";
            FocusNameInput();
        }
        else
        {
            if (gameOverText)
                gameOverText.text = $"Your score:\n{game.Score:D5}\n\nBest score:\n{Leaderboard.Best:D5}";
            Show(gameOverPanel);
            gameOverShownAt = Time.time;
        }
    }

    void FocusNameInput()
    {
        nameInput.Select();
        nameInput.ActivateInputField();
    }

    public void SaveAndRetry()
    {
        if (current != newRecordPanel) return;
        string name = nameInput.text.Trim().ToUpperInvariant();
        if (name.Length == 0) name = defaultName;
        Leaderboard.Add(name, game.Score);
        game.Restart();
    }

    public void Retry() => game.Restart();
    public void ToMenu() => game.ToMenu();
    public void Exit() => Application.Quit();
}