// contract
public interface ISaveable
{
    /// <summary>Unique ID for this object.</summary>
    string GetId();

    /// <summary>Called when saving. Return the data to persist.</summary>
    object CaptureState();

    /// <summary>Called when loading. Apply the data you saved.</summary>
    void RestoreState(object state);
}