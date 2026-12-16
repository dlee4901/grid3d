using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : LoggableBehaviour
{
    private const string MultiplayerScene = "MultiplayerMenuScene";
    private const string TeamBuilderScene = "TeamBuilderSceneV2";
    private const string GameScene = "GameSceneV2";

    [SerializeField] private InteractableUI _quickstart;
    [SerializeField] private InteractableUI _multiplayer;
    [SerializeField] private InteractableUI _teams;
    [SerializeField] private InteractableUI _quit;
    [SerializeField] private Color32 _unavailableColor = new(255, 255, 255, 96);

    private MatchRequest _lastMatch;

    private void Start()
    {
        _lastMatch = MatchRequest.LastLocal();
        if (_lastMatch == null) _quickstart.GetComponentInChildren<TMP_Text>().color = _unavailableColor;
        _quickstart.OnClickCompleted += Quickstart;
        _multiplayer.OnClickCompleted += OpenMultiplayer;
        _teams.OnClickCompleted += OpenTeamBuilder;
        _quit.OnClickCompleted += Quit;
    }

    private void Quickstart()
    {
        if (_lastMatch == null) return;
        MatchRequest.Current = _lastMatch;
        SceneManager.LoadScene(GameScene);
    }

    private void OpenMultiplayer()
    {
        SceneManager.LoadScene(MultiplayerScene);
    }

    private void OpenTeamBuilder()
    {
        SceneManager.LoadScene(TeamBuilderScene);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
