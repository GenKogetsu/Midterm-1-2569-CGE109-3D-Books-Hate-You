using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LeaderboardView : MonoBehaviour
{
    [SerializeField] internal TMP_InputField SearchInput;
    [SerializeField] internal Button Search, Paste, Clear, Back, Sort, Previous, Next;
    [SerializeField] internal TMP_Text SortLabel, Message;
    [SerializeField] internal RectTransform[] Rows;
    [SerializeField] internal TMP_Text[] Cells;

    private CloudGame _game;
    private bool _descending;
    private int _offset, _pageSize;
    private string _uid;

    internal void Bind(CloudGame game, Action goBack)
    {
        if (_game == game) return;
        _game = game;
        Back.onClick.AddListener(() => goBack());
        Search.onClick.AddListener(() => SearchUid(SearchInput.text));
        SearchInput.onSubmit.AddListener(SearchUid);
        Paste.onClick.AddListener(PasteUid);
        Clear.onClick.AddListener(() => SearchUid(""));
        Sort.onClick.AddListener(() => _game.ShowLeaderboardPage(!_descending, 0, _uid));
        Previous.onClick.AddListener(() => _game.ShowLeaderboardPage(_descending, _offset - _pageSize, _uid));
        Next.onClick.AddListener(() => _game.ShowLeaderboardPage(_descending, _offset + _pageSize, _uid));
    }

    private void SearchUid(string uid) => _game.ShowLeaderboardPage(_descending, 0, uid);

    private void PasteUid()
    {
        string uid = GUIUtility.systemCopyBuffer.Trim();
        if (uid.Length != SearchInput.characterLimit)
        {
            Message.text = "Copy an 8-character UID first.";
            return;
        }
        Message.text = "";
        SearchInput.text = uid;
        SearchInput.ActivateInputField();
        SearchInput.MoveTextEnd(false);
    }

    internal void Show(IEnumerable<JToken> players, bool descending, int offset, int pageSize, bool hasMore, string uid)
    {
        _descending = descending;
        _offset = offset;
        _pageSize = pageSize;
        _uid = uid;
        bool opening = !gameObject.activeInHierarchy;
        gameObject.SetActive(true);
        if (opening)
            MenuPanelEntrance.Play(transform.Find("Page/LibraryBook") as RectTransform, Vector2.right * 104f);
        SearchInput.SetTextWithoutNotify(uid);
        SearchInput.ActivateInputField();
        SortLabel.text = descending ? "DEATHS   /   DESC" : "DEATHS   /   ASC";
        Clear.transform.parent.gameObject.SetActive(uid.Length > 0);
        Previous.transform.parent.gameObject.SetActive(offset > 0);
        Next.transform.parent.gameObject.SetActive(hasMore);

        int row = 0;
        foreach (var player in players)
        {
            if (row >= Rows.Length) break;
            Rows[row].gameObject.SetActive(true);
            int cell = row * 8;
            Cells[cell++].text = uid.Length == 0 ? (offset + row + 1).ToString("00") : "—";
            Cells[cell++].text = (string)player["user_name"];
            Cells[cell++].text = (string)player["player_id"] ?? (string)player["uid"];
            Cells[cell++].text = (string)player["run_code"] ?? "—";
            Cells[cell++].text = (bool)player["finished"] ? "FINISHED" : "IN PROGRESS";
            Cells[cell++].text = player["death_count"].ToString();
            Cells[cell++].text = CloudGame.Clock((long)player["play_time"]);
            Cells[cell].text = ((DateTime)player["last_online"]).ToLocalTime()
                .ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture);
            row++;
        }
        for (int i = row; i < Rows.Length; i++) Rows[i].gameObject.SetActive(false);
        Message.text = row != 0 ? "" : uid.Length == 0 ? "No runs yet." : "No run found for this UID.";
    }
}
