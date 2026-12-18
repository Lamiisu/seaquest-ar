using System.Collections.Generic;
using UnityEngine;

/// <summary>Daftar seluruh hewan yang dapat dipindai.</summary>
[CreateAssetMenu(fileName = "AnimalDatabase", menuName = "SeaQuest/Animal Database")]
public class AnimalDatabase : ScriptableObject
{
    public List<AnimalInfo> animals = new List<AnimalInfo>();

    public AnimalInfo FindByImageName(string imageName)
    {
        foreach (AnimalInfo a in animals)
            if (a != null && a.referenceImageName == imageName) return a;
        return null;
    }
}
