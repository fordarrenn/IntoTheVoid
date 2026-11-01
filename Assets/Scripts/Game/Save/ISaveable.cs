public interface ISaveable
{
    string GetId();
    object CaptureState();
    void RestoreState(object state);
}
