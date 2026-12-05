using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a world-space interaction prompt above an object when the player is within range.
/// </summary>
public class WorldInteractPrompt : MonoBehaviour
{
    [Header("Prompt")]
    [SerializeField] private string promptText = "Press \"E\"";
    [SerializeField] private float showDistance = 2.5f;
    [SerializeField] private float heightOffset = 0.45f;
    [SerializeField] private float worldScale = 0.004f;

    private Transform _player;
    private IInteractable _interactable;
    private Collider _collider;
    private Renderer _renderer;
    private Camera _cam;
    private GameObject _promptRoot;

    void Awake()
    {
        _interactable = GetComponent<IInteractable>();
        _collider = GetComponentInChildren<Collider>();
        _renderer = GetComponentInChildren<Renderer>();

        BuildPrompt();
        _promptRoot.SetActive(false);
    }

    void BuildPrompt()
    {
        _promptRoot = new GameObject($"{name}_WorldPrompt", typeof(RectTransform), typeof(Canvas));
        var canvas = _promptRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 35;

        var rt = _promptRoot.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(180f, 52f);
        rt.localScale = Vector3.one * worldScale;

        var bg = HorrorUI.Image(_promptRoot.transform, "Bg", HorrorUI.Panel);
        var outline = bg.gameObject.AddComponent<Outline>();
        outline.effectColor = HorrorUI.Line;
        outline.effectDistance = new Vector2(1f, -1f);

        HorrorUI.Label(_promptRoot.transform, "Text", promptText, 24f, HorrorUI.Active, TextAlignmentOptions.Center, 3f);
    }

    void LateUpdate()
    {
        if (_promptRoot == null) return;

        if (_player == null)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) _player = playerObj.transform;
        }

        if (_cam == null) _cam = Camera.main;

        bool canShow = _player != null
                       && !GameEvents.IsInputBlocked
                       && (PauseManager.Instance == null || !PauseManager.Instance.IsPaused)
                       && Vector3.Distance(_player.position, GetAnchorCenter()) <= showDistance
                       && (_interactable == null || _interactable.CanInteract(_player.gameObject));

        if (_promptRoot.activeSelf != canShow)
            _promptRoot.SetActive(canShow);

        if (canShow)
        {
            _promptRoot.transform.position = GetPromptPosition();
            if (_cam != null)
                _promptRoot.transform.rotation = _cam.transform.rotation;
        }
    }

    Vector3 GetAnchorCenter()
    {
        if (_collider != null) return _collider.bounds.center;
        if (_renderer != null) return _renderer.bounds.center;
        return transform.position;
    }

    Vector3 GetPromptPosition()
    {
        if (_collider != null)
            return new Vector3(_collider.bounds.center.x, _collider.bounds.max.y + heightOffset, _collider.bounds.center.z);
        if (_renderer != null)
            return new Vector3(_renderer.bounds.center.x, _renderer.bounds.max.y + heightOffset, _renderer.bounds.center.z);
        return transform.position + Vector3.up * heightOffset;
    }

    void OnDisable()
    {
        if (_promptRoot != null) _promptRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (_promptRoot != null) Destroy(_promptRoot);
    }
}
