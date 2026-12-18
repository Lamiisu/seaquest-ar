using System;
using UnityEngine;

/// <summary>
/// Dasar modul pemindai halaman buku. ARScanController hanya mengenal kelas ini,
/// jadi mesin AR (Vuforia atau AR Foundation) bisa diganti tanpa mengubah UI.
/// </summary>
public abstract class ScanModuleBase : MonoBehaviour, IARModule
{
    public abstract event Action<string, int> OnObjectiveCompleted;
    public abstract event Action<string> OnSessionError;
    /// <summary>Dipicu saat seekor hewan terdeteksi stabil.</summary>
    public abstract event Action<AnimalInfo> OnAnimalFound;
    /// <summary>Dipicu saat marker hewan terakhir hilang dari kamera.</summary>
    public abstract event Action<AnimalInfo> OnAnimalLost;

    public abstract void Initialize(string storyId);
    public abstract void StartSession();
    public abstract void StopSession();
}
