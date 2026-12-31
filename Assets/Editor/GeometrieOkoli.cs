using System.Collections.Generic;
using UnityEngine;

// Treti cast tvaru pro dvorek (GDD 7.1): co je videt mezerami mezi stromy. Hustsi les s kerovim,
// kopce kolem dokola, na dvou z nich vesnicky se svetly v oknech, a vlci nory na kraji lesa.
public partial class GeometrieDvorku
{
    // travnaty kopec: x, z, polomer, vyska nad zemi
    private readonly struct Kopecek
    {
        public readonly float X, Z, R, Vyska;
        private const float Pata = -6f; // pod zemi, at z ni kopec nevychazi kolmo

        public Kopecek(float x, float z, float r, float vyska)
        {
            X = x;
            Z = z;
            R = r;
            Vyska = vyska;
        }

        public void Postav(GeometrieDvorku g) => g.Kupole(new Vector3(X, Pata, Z), R, Vyska - Pata);

        public float VyskaV(float x, float z)
        {
            float d = ((x - X) * (x - X) + (z - Z) * (z - Z)) / (R * R);
            return d >= 1f ? Pata : Pata + (Vyska - Pata) * Mathf.Sqrt(1f - d);
        }
    }

    // prvni dva maji vesnicku; na jihu je misto pro vesnici a hrad z GeometrieVesnice
    private static readonly Kopecek[] Kopce =
    {
        new Kopecek(-135f, -47f, 56f, 27f), new Kopecek(-10f, 140f, 58f, 28f),
        new Kopecek(-150f, 25f, 60f, 21f), new Kopecek(-122f, 88f, 54f, 26f), new Kopecek(-66f, 132f, 50f, 19f),
        new Kopecek(50f, 132f, 52f, 21f), new Kopecek(104f, 92f, 58f, 27f), new Kopecek(126f, 24f, 58f, 22f),
        new Kopecek(120f, -48f, 54f, 25f), new Kopecek(-104f, -108f, 52f, 20f)
    };

    // odkud hrac na vesnicky kouka (x, z); v tomhle pruhledu stromy nerostou
    private static readonly Vector2[] Vyhledy = { new Vector2(-33f, 7f), new Vector2(-20f, 14f) };
    private const float SirkaVyhledu = 9.5f; // na kazdou stranu, koruny do nej jeste kus zasahuji

    // x, z a uhel, kam se nora otvira
    private static readonly Vector3[] MistaNor = { new Vector3(-49f, 13f, 1.95f), new Vector3(-31f, 38.5f, 2.75f) };

    public static GeometrieDvorku KopceVDali()
    {
        var g = new GeometrieDvorku(71);
        foreach (Kopecek k in Kopce)
            k.Postav(g);
        return g;
    }

    // domky vesnicky: uhel od smeru k hracovi, vzdalenost od vrcholu kopce
    private static readonly Vector2[] Domky =
    {
        new Vector2(-0.62f, 40f), new Vector2(-0.3f, 34f), new Vector2(0.02f, 41f), new Vector2(0.33f, 35f),
        new Vector2(0.64f, 41f), new Vector2(-0.52f, 24f), new Vector2(0.1f, 24f), new Vector2(0.62f, 22f)
    };

    private static float SmerKHraci(int i)
    {
        return Mathf.Atan2(Vyhledy[i].x - Kopce[i].X, Vyhledy[i].y - Kopce[i].Z);
    }

    // Domky stupnovite na svahu privracenem k hracovi. Svetla nemaji, z dalky staci svitici okna.
    public static Vesnice VesniceVDali()
    {
        var v = new Vesnice();
        for (int i = 0; i < Vyhledy.Length; i++)
        {
            Kopecek k = Kopce[i];
            float kHraci = SmerKHraci(i);
            foreach (Vector2 d in Domky)
            {
                float smer = kHraci + d.x;
                float x = k.X + Mathf.Sin(smer) * d.y, z = k.Z + Mathf.Cos(smer) * d.y;
                Dum(v, x, z, kHraci + v.Zdi.Mezi(-0.35f, 0.35f), v.Zdi.Mezi(6f, 7.5f), v.Zdi.Mezi(6.5f, 8f), 3.8f,
                    v.Zdi.nahoda.Next(3) == 0, new[] { 3, 5, 7, 3 }[v.Zdi.nahoda.Next(4)], k.VyskaV(x, z));
            }
        }
        return v;
    }

    // dalsi rady stromu za puvodnim lesem, kere mezi kmeny a stromy na kopcich
    public static GeometrieDvorku LesVDali()
    {
        var g = new GeometrieDvorku(73);
        const float roztec = 7f;
        for (float x = -88f; x < 32f; x += roztec)
            for (float z = -62f; z < 84f; z += roztec)
            {
                float sx = x + g.Mezi(-2.5f, 2.5f), sz = z + g.Mezi(-2.5f, 2.5f);
                bool zapad = sx < -65f;
                bool sever = sz > 56f;
                bool jihozapad = sz < -43f && sx < -26f;
                if ((zapad || sever || jihozapad) && !VeVyhledu(sx, sz, SirkaVyhledu))
                    g.Strom(sx, sz);
            }

        // kerovi pod korunami
        for (float z = -30f; z < 50f; z += g.Mezi(2f, 3.6f))
            g.Ker(g.Mezi(-66f, -51f), z);
        for (float x = -50f; x < 18f; x += g.Mezi(2f, 3.6f))
            g.Ker(x, g.Mezi(44f, 57f));

        foreach (Kopecek k in Kopce)
            for (int i = 0; i < 34; i++)
            {
                float smer = g.Mezi(0f, 2f * Mathf.PI), d = k.R * 0.85f * Mathf.Sqrt(g.Mezi(0f, 1f));
                float x = k.X + Mathf.Sin(smer) * d, z = k.Z + Mathf.Cos(smer) * d;
                if (VeVyhledu(x, z, 24f) && d > 15f) // na svahu s vesnickou jen na vrcholu
                    continue;
                int druh = new[] { 0, 1, 2, 2 }[g.nahoda.Next(4)];
                float v = g.Mezi(9f, 15f);
                g.Kriz(x, k.VyskaV(x, z) - 0.6f, z, v, v, druh % 2, druh / 2, 2, 2);
            }

        // kere a smrcky mezi domky na kopcich
        for (int i = 0; i < Vyhledy.Length; i++)
            for (int pokus = 0; pokus < 90; pokus++)
            {
                float smer = SmerKHraci(i) + g.Mezi(-1.1f, 1.1f), d = g.Mezi(16f, 53f);
                bool volno = true;
                foreach (Vector2 dum in Domky)
                {
                    float bok = Mathf.Sin(smer - SmerKHraci(i)) * d - Mathf.Sin(dum.x) * dum.y;
                    float vpred = Mathf.Cos(smer - SmerKHraci(i)) * d - Mathf.Cos(dum.x) * dum.y;
                    if (Mathf.Abs(bok) < 5.5f && vpred > -6f && vpred < 9f) // ani tesne pred okny
                        volno = false;
                }
                if (!volno)
                    continue;
                float x = Kopce[i].X + Mathf.Sin(smer) * d, z = Kopce[i].Z + Mathf.Cos(smer) * d;
                int druh = g.nahoda.Next(4) == 0 ? 2 : 3;
                float v = druh == 2 ? g.Mezi(6f, 9f) : g.Mezi(2.5f, 5f);
                g.Kriz(x, Kopce[i].VyskaV(x, z) - 0.6f, z, v * 1.1f, v, druh % 2, druh / 2, 2, 2);
            }
        return g;
    }

    private void Ker(float x, float z)
    {
        float v = Mezi(3f, 5.5f);
        foreach (Vector3 n in MistaNor)
            if ((x - n.x) * (x - n.x) + (z - n.y) * (z - n.y) < 49f)
                return;
        Kriz(x, -0.3f, z, v * 1.15f, v, 1, 1, 2, 2);
    }

    private static bool VeVyhledu(float x, float z, float pul)
    {
        for (int i = 0; i < Vyhledy.Length; i++)
            if (OdUsecky(x, z, Vyhledy[i].x, Vyhledy[i].y, Kopce[i].X, Kopce[i].Z) < pul)
                return true;
        return false;
    }

    // --- vlci nory ---

    // casti nor, kazda ma jiny material
    public class Nory
    {
        public readonly GeometrieDvorku Zem = new GeometrieDvorku(81);   // travnaty pahorek
        public readonly GeometrieDvorku Kamen = new GeometrieDvorku(82);
        public readonly GeometrieDvorku Tma = new GeometrieDvorku(83);   // vchod
        public readonly GeometrieDvorku Oci = new GeometrieDvorku(84);   // sviti
        public readonly GeometrieDvorku Kosti = new GeometrieDvorku(85);
    }

    public static Nory PostavNory()
    {
        var n = new Nory();
        foreach (Vector3 kde in MistaNor)
            Nora(n, new Misto(kde.x, kde.y, kde.z));
        return n;
    }

    private static void Nora(Nory n, Misto m)
    {
        n.Zem.Kupole(m.Bod(0f, -0.6f, -0.9f), 4.5f, 4.3f);

        // cerny vchod mezi balvany
        const int dilku = 10;
        Vector3 stred = m.Bod(0f, 0f, 3.7f);
        for (int i = 0; i < dilku; i++)
        {
            float a = Mathf.PI * i / dilku, b = Mathf.PI * (i + 1) / dilku;
            n.Tma.Trojuhelnik(stred, m.Bod(Mathf.Cos(a) * 1.7f, Mathf.Sin(a) * 2.3f, 3.7f), m.Bod(Mathf.Cos(b) * 1.7f, Mathf.Sin(b) * 2.3f, 3.7f),
                m.Smer(0f, 0f, 1f), Vector2.zero, Vector2.zero, Vector2.zero);
        }

        n.Kamen.Balvan(m.Bod(-1.95f, 0.6f, 3.7f), 0.95f, 1.35f, 1.05f);
        n.Kamen.Balvan(m.Bod(2f, 0.5f, 3.7f), 1f, 1.25f, 1.1f);
        n.Kamen.Balvan(m.Bod(-1.3f, 2.05f, 3.4f), 0.95f, 0.7f, 1.1f);
        n.Kamen.Balvan(m.Bod(1.35f, 2f, 3.4f), 0.95f, 0.75f, 1.1f);
        n.Kamen.Balvan(m.Bod(0.05f, 2.6f, 3.3f), 1.25f, 0.65f, 1.15f);
        n.Kamen.Balvan(m.Bod(-3.5f, 0.2f, 2.9f), 1f, 0.8f, 0.9f);
        n.Kamen.Balvan(m.Bod(3.7f, 0.15f, 2.6f), 1.1f, 0.7f, 0.9f);
        n.Kamen.Balvan(m.Bod(2.7f, 0f, 5.1f), 0.5f, 0.4f, 0.5f);

        // dva pary oci ve tme
        Oci(n, m, 0.35f, 1.1f, 0.17f);
        Oci(n, m, -0.6f, 0.75f, 0.12f);

        // ohlodane kosti pred vchodem
        for (int i = 0; i < 7; i++)
        {
            float uhel = n.Kosti.Mezi(0f, Mathf.PI), delka = n.Kosti.Mezi(0.25f, 0.45f);
            Vector3 s = m.Bod(n.Kosti.Mezi(-1.6f, 1.6f), 0.1f, n.Kosti.Mezi(4.7f, 6.3f));
            Vector3 p = new Vector3(Mathf.Cos(uhel), 0.08f, Mathf.Sin(uhel)) * delka;
            n.Kosti.Klada(s - p, s + p, 0.07f, 0.055f);
            n.Kosti.Balvan(s - p, 0.13f, 0.1f, 0.13f);
            n.Kosti.Balvan(s + p, 0.12f, 0.1f, 0.12f);
        }
    }

    private static void Oci(Nory n, Misto m, float x, float y, float roztec)
    {
        for (int strana = -1; strana <= 1; strana += 2)
        {
            Vector3 s = m.Bod(x + strana * roztec, y, 3.75f);
            Vector3 vedle = m.Smer(roztec * 0.5f, strana * roztec * 0.18f, 0f); // vnejsi koutek vys
            Vector3 vys = Vector3.up * (roztec * 0.27f);
            n.Oci.Stena(s - vedle, s - vys, s + vedle, s + vys, m.Smer(0f, 0f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }
    }

    // nepravidelny hranaty kamen
    private void Balvan(Vector3 stred, float rx, float ry, float rz)
    {
        const int kolem = 9, nahoru = 6;
        var body = new Vector3[nahoru + 1, kolem];
        for (int k = 0; k <= nahoru; k++)
        {
            float pol = Mezi(0.88f, 1.08f); // na polech je jen jeden bod
            for (int i = 0; i < kolem; i++)
            {
                float a = i * 2f * Mathf.PI / kolem, b = (k / (float)nahoru - 0.5f) * Mathf.PI;
                float r = k == 0 || k == nahoru ? pol : Mezi(0.84f, 1.12f);
                body[k, i] = stred + new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * rx, Mathf.Sin(b) * ry, Mathf.Sin(a) * Mathf.Cos(b) * rz) * r;
            }
        }

        var posun = new Vector2(Mezi(0f, 1f), Mezi(0f, 1f));
        float du = (rx + rz) / 3f / kolem * 3f, dv = ry / nahoru;
        for (int k = 0; k < nahoru; k++)
            for (int i = 0; i < kolem; i++)
            {
                int j = (i + 1) % kolem;
                Vector3 a = body[k, i], b = body[k, j], c = body[k + 1, j], d = body[k + 1, i];
                Vector3 ven = (a + b + c + d) * 0.25f - stred;
                Stena(a, b, c, d, ven, posun + new Vector2(i * du, k * dv), posun + new Vector2((i + 1) * du, k * dv),
                    posun + new Vector2((i + 1) * du, (k + 1) * dv), posun + new Vector2(i * du, (k + 1) * dv));
            }
    }

    // uvnitr pahorku a pred vchodem trava neroste
    private static bool VNore(float x, float z)
    {
        foreach (Vector3 n in MistaNor)
        {
            float px = n.x + Mathf.Sin(n.z) * 1.6f, pz = n.y + Mathf.Cos(n.z) * 1.6f;
            if ((x - px) * (x - px) + (z - pz) * (z - pz) < 27f)
                return true;
        }
        return false;
    }
}
