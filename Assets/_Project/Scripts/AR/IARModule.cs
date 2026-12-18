using System;

/// <summary>
/// Kontrak antara aplikasi dan modul AR (Modul 5). Versi kontrak: 1.0
/// </summary>
public interface IARModule
{
    void Initialize(string storyId);
    void StartSession();
    void StopSession();
    event Action<string, int> OnObjectiveCompleted;
    event Action<string> OnSessionError;
}
