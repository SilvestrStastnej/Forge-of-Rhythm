using UnityEngine;

// Kratky otres kamery, napr. pri kroku rytire. Hybe jen pozici, otaceni kamery patri Controlz.
public class OtresKamery : MonoBehaviour
{
    private const float Doba = 0.4f;

    private float sila;
    private float cas = Doba;
    private Vector3 posun;

    public static void Zatres(float sila)
    {
        Camera kamera = Camera.main;
        if (kamera == null) return;

        if (!kamera.TryGetComponent(out OtresKamery otres))
            otres = kamera.gameObject.AddComponent<OtresKamery>();

        otres.sila = sila;
        otres.cas = 0f;
    }

    private void LateUpdate()
    {
        transform.localPosition -= posun;
        posun = Vector3.zero;
        if (cas >= Doba) return;

        cas += Time.deltaTime;
        float utlum = Mathf.Clamp01(1f - cas / Doba);
        posun = new Vector3(Mathf.Sin(cas * 47f) * 0.3f, -Mathf.Cos(cas * 38f), 0f) * (sila * utlum * utlum);
        transform.localPosition += posun;
    }
}
