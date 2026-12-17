using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class HitCircle : MonoBehaviour
{
    private float approachRate = 1f;
    private float elapsedTime = 0f;
    private bool judged = false;
    [SerializeField] private GameObject button;
    private float PrimoWindow = 0.3f;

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
    }

    public void Init(float rate)
    {
        approachRate = Mathf.Max(rate, 0.01f);
        angle = Quaternion.Euler(0, 0, 90f);
    }

    void Update()
    {
        if (judged) return;

        elapsedTime += Time.deltaTime;

        float t = Mathf.Clamp01(elapsedTime / approachRate);
        ApproachCircle.transform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, t);
        ApproachCircle.transform.rotation = Quaternion.Slerp(Quaternion.identity, angle, t);
        Dite.transform.rotation = Quaternion.Slerp(Quaternion.identity, angle, t);
        button.transform.rotation = Quaternion.Euler(0, 0, 0);

        if (elapsedTime > approachRate + PrimoWindow)
            Judge(Pozde);
    }

    public void Naklik()
    {
        if (judged) return;
        if (elapsedTime < approachRate / 2f)
        {
            Judge(Brzo);
            smithingMan.ScoreAdd(25);
        }
        else if (elapsedTime < approachRate)
        {
            Judge(Mid);
            smithingMan.ScoreAdd(50);
        }
        else if (elapsedTime <= approachRate + PrimoWindow)
        {
            Judge(Primo);
            smithingMan.ScoreAdd(100);
        }
    }

    private void Judge(GameObject result)
    {
        judged = true;

        RectTransform circleRect = GetComponentInChildren<RectTransform>();

        result.GetComponent<RectTransform>().position = circleRect.position;
        result.SetActive(true);

        ApproachCircle.SetActive(false);
        Dite.SetActive(false);

        Destroy(gameObject, 0.4f);
    }
}