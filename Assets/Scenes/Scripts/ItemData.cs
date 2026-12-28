using System;
using System.Collections.Generic;
using UnityEngine;
using static Song;


[CreateAssetMenu(fileName = "NewItem", menuName = "Item")]
public class ItemData : ScriptableObject
{
    public GameObject model;
    public int cena; // bezna cena ve zlatakach (GDD 5.5), suda, aby 1,5nasobek vysel cely
    public List<Song> songs = new List<Song>();
}