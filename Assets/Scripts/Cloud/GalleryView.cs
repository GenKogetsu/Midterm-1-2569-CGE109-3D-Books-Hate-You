using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GalleryView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    [SerializeField] internal GameObject Entry, Star, Menu, Photos;
    [SerializeField] internal Button Open, DeathPhotos, Replay, Back, BackFromPhotos, Previous, Next;
    [SerializeField] internal TMP_Text ReplayStatus, PhotoStatus;
    [SerializeField] internal RawImage Photo;
    [SerializeField] internal AspectRatioFitter PhotoAspect;

    private string[] _photos = Array.Empty<string>();
    private int _index;
    private Texture2D _texture;
    private Vector2 _dragStart;

    internal void Bind(Action open, Action back, Action replay)
    {
        Open.onClick.AddListener(() => open());
        Back.onClick.AddListener(() => back());
        DeathPhotos.onClick.AddListener(OpenPhotos);
        Replay.onClick.AddListener(() => replay());
        BackFromPhotos.onClick.AddListener(() => ShowMenu(Vector2.left));
        Previous.onClick.AddListener(() => Move(-1));
        Next.onClick.AddListener(() => Move(1));
    }

    internal void ShowEntry(bool visible, bool unlocked)
    {
        Entry.SetActive(visible);
        Star.SetActive(visible && unlocked);
        if (visible) gameObject.SetActive(true);
    }

    internal void OpenMenu(bool unlocked)
    {
        gameObject.SetActive(true);
        Replay.interactable = unlocked;
        ReplayStatus.text = unlocked ? "Ending unlocked" : "Win the game to unlock the ending";
        ShowMenu(Vector2.right);
    }

    internal void Hide()
    {
        Entry.SetActive(false);
        Menu.SetActive(false);
        Photos.SetActive(false);
        ReleasePhoto();
        gameObject.SetActive(false);
    }

    private void ShowMenu(Vector2 direction)
    {
        Photos.SetActive(false);
        ReleasePhoto();
        Menu.SetActive(true);
        MenuPanelEntrance.Play(Menu.transform.Find("LibraryBook") as RectTransform, direction * 100f);
    }

    private void OpenPhotos()
    {
        _photos = DeathPhotoArchive.ListPhotos();
        _index = 0;
        Menu.SetActive(false);
        Photos.SetActive(true);
        MenuPanelEntrance.Play(Photos.transform.Find("LibraryBook") as RectTransform, Vector2.right * 100f);
        DisplayPhoto();
    }

    private void Move(int direction)
    {
        int next = _index + direction;
        if (!Photos.activeInHierarchy || next < 0 || next >= _photos.Length) return;
        _index = next;
        DisplayPhoto();
    }

    private void DisplayPhoto()
    {
        ReleasePhoto();
        Previous.interactable = _index > 0;
        Next.interactable = _index + 1 < _photos.Length;
        Photo.enabled = false;
        if (_photos.Length == 0)
        {
            PhotoStatus.text = "No death photos yet.";
            return;
        }
        string path = _photos[_index];
        byte[] data = DeathPhotoArchive.ReadPhoto(path);
        if (data != null)
        {
            _texture = new Texture2D(2, 2);
            if (_texture.LoadImage(data, true))
            {
                Photo.texture = _texture;
                PhotoAspect.aspectRatio = (float)_texture.width / _texture.height;
                Photo.enabled = true;
            }
            else ReleasePhoto();
        }

        string[] parts = Path.GetFileNameWithoutExtension(path).Split('_');
        string scene = parts.Length >= 5 ? parts[3] : "Death photo";
        PhotoStatus.text = $"{_index + 1} / {_photos.Length}   |   {scene}" +
            (Photo.enabled ? "" : "   |   Could not open photo");
    }

    private void ReleasePhoto()
    {
        if (Photo) Photo.texture = null;
        if (_texture) Destroy(_texture);
        _texture = null;
    }

    private void OnDestroy() => ReleasePhoto();

    public void OnBeginDrag(PointerEventData eventData) => _dragStart = eventData.position;
    public void OnDrag(PointerEventData eventData) { }
    public void OnEndDrag(PointerEventData eventData)
    {
        float distance = eventData.position.x - _dragStart.x;
        if (Mathf.Abs(distance) >= 40) Move(distance < 0 ? 1 : -1);
    }
    public void OnScroll(PointerEventData eventData)
    {
        float delta = Mathf.Abs(eventData.scrollDelta.x) > Mathf.Abs(eventData.scrollDelta.y)
            ? -eventData.scrollDelta.x : eventData.scrollDelta.y;
        if (!Mathf.Approximately(delta, 0)) Move(delta > 0 ? -1 : 1);
    }
}
