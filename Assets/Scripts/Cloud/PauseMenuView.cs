using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PauseMenuView : MonoBehaviour
{
    [SerializeField] internal Button Resume, Save, Leaderboard, MainMenu;
    [SerializeField] internal HoldToExit Exit;
    [SerializeField] internal TMP_Text Details, Account;
    private CloudGame _game;

    internal void Show(CloudGame game)
    {
        if (_game != game)
        {
            _game = game;
            Resume.onClick.AddListener(() => Run(game.Resume));
            Save.onClick.AddListener(() => Run(game.Save));
            Leaderboard.onClick.AddListener(() => Run(game.Leaderboard));
            MainMenu.onClick.AddListener(() => Run(() => game.RequestExit(false)));
            Exit.Bind(() => Run(() => game.RequestExit(true)));
        }
        Details.text = $"{game.Stage}    /    Deaths: {game.Deaths}    /    {game.Duration}";
        Account.text = $"UID  {game.PlayerId}      /      RUN  {game.RunCode}";
        gameObject.SetActive(true);
        MenuPanelEntrance.Play(transform.Find("Page/LibraryBook") as RectTransform, Vector2.down * 88f);
    }

    private void Run(System.Action action)
    {
        if (!_game.Busy) action();
    }
}
