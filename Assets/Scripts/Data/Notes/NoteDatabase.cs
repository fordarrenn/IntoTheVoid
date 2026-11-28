// shall be integrated with the notepickup and so on
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NoteDatabase", menuName = "Game/Note Database")]

public class NoteDatabase : ScriptableObject
{
    [System.Serializable]
    public class NoteEntry
    {
        public string noteId = "Note_01";
        public string title = "Torn Letter";
        [TextArea(5, 20)] public string body = "...";
    }

    [SerializeField] private List<NoteEntry> notes = new();

    private Dictionary<string, NoteEntry> _lookup;

    void OnEnable()
    {
        _lookup = new Dictionary<string, NoteEntry>();
        foreach (var n in notes)
            if (!string.IsNullOrEmpty(n.noteId))
                _lookup[n.noteId] = n;
    }

    public NoteEntry Get(string noteId)
    {
        if (_lookup == null) OnEnable();
        return _lookup.TryGetValue(noteId, out var n) ? n : null;
    }

    public IEnumerable<NoteEntry> All => notes;
}