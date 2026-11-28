using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonAudio : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler, ISubmitHandler
{
    private static AudioClip _selectSfx;
    private static AudioClip _clickSfx;

    private static float _lastClickTime = -999f;
    private static float _lastSelectTime = -999f;
    private static GameObject _lastSelectedObject;
    public static float SuppressSelectUntilTime = 0f;

    public static void LoadAudio()
    {
        if (_selectSfx == null)
            _selectSfx = AudioUtility.LoadClip("menu_select_sfx");

        if (_clickSfx == null)
            _clickSfx = AudioUtility.LoadClip("menu_click_sfx");
    }

    public static void PlaySelect(GameObject source = null)
    {
        if (Time.unscaledTime < SuppressSelectUntilTime) return;
        if (Time.unscaledTime - _lastClickTime < 0.12f) return;
        if (source != null && source == _lastSelectedObject && Time.unscaledTime - _lastSelectTime < 0.08f) return;

        _lastSelectedObject = source;
        _lastSelectTime = Time.unscaledTime;

        LoadAudio();
        PlayClip(_selectSfx);
    }

    public static void PlayClick()
    {
        _lastClickTime = Time.unscaledTime;
        LoadAudio();
        PlayClip(_clickSfx);
    }

    private static void PlayClip(AudioClip clip) => AudioUtility.PlaySFX(clip, Vector3.zero);

    public void OnPointerEnter(PointerEventData eventData)
    {
        PlaySelect(gameObject);
    }

    public void OnSelect(BaseEventData eventData)
    {
        PlaySelect(gameObject);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PlayClick();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        PlayClick();
    }
}
