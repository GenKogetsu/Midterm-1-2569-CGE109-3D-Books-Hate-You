using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuView : MonoBehaviour
{
    [SerializeField] internal GameObject SignIn, Account, SigningIn, ConfirmNew;
    [SerializeField] internal Button Google, GitHub, Continue, NewGame, Leaderboard, Logout;
    [SerializeField] internal Button CancelLogin, StartOver, CancelStartOver, RetryUpload;
    [SerializeField] internal HoldToExit[] ExitButtons;
    [SerializeField] internal TMP_Text Profile, ContinueLabel, NoSave, SigningInMessage;
    [SerializeField] internal string ContinueFormat = "CONTINUE     /     {0}";
    [SerializeField] internal string ProfileFormat = "{0}    /    {1} of 5 achievements";
    [SerializeField] internal string RestoreMessage = "Restoring your account...";

    private void Awake()
    {
        if (CloudGame.WindowsMenu) CloudGame.Open();
        else gameObject.SetActive(false);
    }

    internal void Show(GameObject page)
    {
        gameObject.SetActive(true);
        SignIn.SetActive(page == SignIn);
        Account.SetActive(page == Account);
        SigningIn.SetActive(page == SigningIn);
        ConfirmNew.SetActive(page == ConfirmNew);
    }
}
