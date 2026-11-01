using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Handles audio feedback for Main Menu and Pause Menu buttons:
/// - menu_select_sfx: played when selecting or hovering a button
/// - menu_click_sfx: played when clicking or pressing Enter/Submit on a button
/// </summary>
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
            _selectSfx = Resources.Load<AudioClip>("Audio/SFX/menu_select_sfx")
                         ?? Resources.Load<AudioClip>("Audio/menu_select_sfx");

        if (_clickSfx == null)
            _clickSfx = Resources.Load<AudioClip>("Audio/SFX/menu_click_sfx")
                        ?? Resources.Load<AudioClip>("Audio/menu_click_sfx");

#if UNITY_EDITOR
        if (_selectSfx == null)
            _selectSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/menu_select_sfx.wav")
                         ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/menu_select_sfx.wav");

        if (_clickSfx == null)
            _clickSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/menu_click_sfx.mp3")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/menu_click_sfx.mp3");
#endif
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

    private static void PlayClip(AudioClip clip)
    {
        if (clip == null) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip);
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, Vector3.zero);
        }
    }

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
