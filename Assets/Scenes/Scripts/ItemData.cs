using System;
using System.Collections.Generic;
using UnityEngine;
using static Song;


[CreateAssetMenu(fileName = "NewItem", menuName = "Item")]
public class ItemData : ScriptableObject
{
    public GameObject model;
    public List<Song> songs = new List<Song>();
}