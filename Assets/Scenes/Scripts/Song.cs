using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Song", menuName = "Scriptable Objects/Song")]
public class Song : ScriptableObject
{
    public enum HitType
    {
        Circle,
        Slider
    }

    [Serializable]
    public struct HitObjectData
    {
        public HitType type;
        public float timeInSong;
        public float ApproachRate;
        public Vector2 position;

        // jen pro slider
        public List<Vector2> sliderPoints;
        public float sliderDuration; // cely slider vcetne otocek
        public int sliderRepeats;    // kolikrat se kulicka otoci (0 = jen tam)
    }

    [Header("Informace o skladbě")]
    public string songTitle;
    public string songId;
    public AudioClip audioClip;

    [Header("Nastavení editoru")]
    [Min(1f)] public float bpm = 120f;
    [Tooltip("Čas (s) první doby v písničce.")]
    public float offset = 0f;
    [Tooltip("Musí odpovídat velikosti SpawnArea (RectTransform) ve scéně.")]
    public Vector2 playfieldSize = new Vector2(1600f, 900f);

    [Header("Seznam not")]
    public List<HitObjectData> hitObjects = new List<HitObjectData>();

    public void SortHitObjects()
    {
        hitObjects.Sort((a, b) => a.timeInSong.CompareTo(b.timeInSong));
    }
}