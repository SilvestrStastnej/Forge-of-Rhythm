using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public class HitCircle : MonoBehaviour
{
    // okna hodnoceni v sekundach od dobyti noty (GDD 5.2)
    private const double PrimoOkno = 0.10;
    private const double MidOkno = 0.20;
    private const double BrzoOkno = 0.35; // drivejsi klik se ignoruje

    private float approachRate = 1f;
    private double hitDspTime; // kdy ma byt nota trefena, v AudioSettings.dspTime
    private bool judged = false;
    [SerializeField] private GameObject button;

    private SmithingManager smithingMan;

    [SerializeField] private GameObject Brzo;
    [SerializeField] private GameObject Mid;
    [SerializeField] private GameObject Primo;
    [SerializeField] private GameObject Pozde;
    [SerializeField] private GameObject ApproachCircle;
    [SerializeField] private GameObject Dite;
    private Quaternion angle = Quaternion.identity;

    private void Awake()
    {
        smithingMan = FindAnyObjectByType<SmithingManager>();

        // Approach kruh kreslit nad kruhem (posledni sourozenec). Pod kruhem Out
        // zmizel presne v dobe dobyti, takze hrac klikal az na jeho zmizeni,
        // tedy pozde (Mid). Nad kruhem je videt, jak dosedne na okraj.
        ApproachCircle.transform.SetAsLastSibling();

        // Hodnotit pri stisku, ne pri pusteni: Button.onClick se vola az po
        // pusteni mysi, takze klik presne do rytmu vychazel pozde (Mid)
        // a klik o kousek drive jako Primo.
        var tlacitko = button.GetComponent<UnityEngine.UI.Button>();
        if (tlacitko != null)
        {
            for (int i = 0; i < tlacitko.onClick.GetPersistentEventCount(); i++)
                tlacitko.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            tlacitko.onClick.RemoveAllListeners();
        }

        var trigger = button.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = button.AddComponent<EventTrigger>();
        var stisk = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        stisk.callback.AddListener(data =>
        {
            if (((PointerEventData)data).button == PointerEventData.InputButton.Left)
                Naklik();
        });
        trigger.triggers.Add(stisk);
    }

    public void Init(float rate, double hitDsp)
    {
        approachRate = Mathf.Max(rate, 0.01f);
        hitDspTime = hitDsp;
        angle = Quaternion.Euler(0, 0, 90f);
    }

    void Update()
    {
        if (judged) return;

        // kladne = dobyti teprve prijde, zaporne = uz bylo
        double doDobyti = hitDspTime - AudioSettings.dspTime;

        float t = Mathf.Clamp01(1f - (float)(doDobyti / approachRate));
        ApproachCircle.transform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, t);
        ApproachCircle.transform.rotation = Quaternion.Slerp(Quaternion.identity, angle, t);
        Dite.transform.rotation = Quaternion.Slerp(Quaternion.identity, angle, t);
        button.transform.rotation = Quaternion.Euler(0, 0, 0);

        if (doDobyti < -MidOkno)
            Judge(0);
    }

    public void Naklik()
    {
        if (judged) return;

        // zaporne = kliknuto pred dobou, kladne = po dobe
        double odchylka = AudioSettings.dspTime - hitDspTime;
        double vzdalenost = System.Math.Abs(odchylka);

        if (vzdalenost <= PrimoOkno)
        {
            Judge(100);
            smithingMan.ScoreAdd(100);
        }
        else if (vzdalenost <= MidOkno)
        {
            Judge(50);
            smithingMan.ScoreAdd(50);
        }
        else if (odchylka < 0 && vzdalenost <= BrzoOkno)
        {
            Judge(25);
            smithingMan.ScoreAdd(25);
        }
        // jinak moc brzo: klik se ignoruje, pozdni minuti resi Update
    }

    private void Judge(int body)
    {
        judged = true;

        RectTransform circleRect = GetComponentInChildren<RectTransform>();

        // cislo, jiskry a zvuk misto napisu Brzo / Mid / Primo / Pozde
        EfektZasahu.Ukaz(body, transform.parent, circleRect.position, smithingMan.cam2);

        ApproachCircle.SetActive(false);
        Dite.SetActive(false);

        Destroy(gameObject, 0.4f);
    }
}