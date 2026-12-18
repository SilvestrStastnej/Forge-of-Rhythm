using UnityEngine;
using UnityEngine.UI;

public class Armor : Character
{
    [SerializeField] private GameObject SpeachBubble;
    Character Chara;
    [SerializeField] private GameObject ShortSwordUI;
    [SerializeField] private GameObject LongSwordUI;
    private GameObject newFab;

    protected override void Speak(bool Start)
    {
        charManager = FindAnyObjectByType<CharManager>();
        if (Start)
        {
            charManager.Moznosti.text += "\n1.\tprijmout\n2.\todmitnout";
            newFab = Instantiate(SpeachBubble);
            ItemUIRoll();
        }
        else
        {
            StartCoroutine(SpeakAndLeap());
            Destroy(newFab);
        }
    }

    private void ItemUIRoll()
    {
        // prepinat ikonky na spawnute kopii, ne na prefabu (jinak se meni asset)
        foreach (Transform child in newFab.transform)
        {
            bool match = child.name == RequestedItem.name;
            child.gameObject.SetActive(match);
        }
    }
}
