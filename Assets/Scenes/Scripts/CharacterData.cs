using System.Collections.Generic;
using UnityEngine;
using static Song;

[CreateAssetMenu(fileName = "CharacterData", menuName = "CharacterData")]
public class CharacterData : ScriptableObject
{
    public string characterTypeName;
    public List<ItemData> items = new List<ItemData>();
}
