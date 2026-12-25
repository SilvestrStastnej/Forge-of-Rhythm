using System.Collections.Generic;
using UnityEngine;

// Tvary pro dvorek za pultem (GDD 7.1). Jen pocita body a trojuhelniky, objekty
// a materialy z nich dela StavbaDvorku. Souradnice jsou rovnou souradnice sceny.
public class GeometrieDvorku
{
    public readonly List<Vector3> Body = new List<Vector3>();
    public readonly List<Vector3> Normaly = new List<Vector3>();
    public readonly List<Vector2> Uv = new List<Vector2>();
    public readonly List<int> Trojuhelniky = new List<int>();

    // Prkna.png ma 8 radku: 0-5 prkna, 6-7 kulatina. Cela sirka obrazku je tolik jednotek sveta:
    private const int Radku = 8;
    private const int Prken = 6;
    private const float DelkaTextury = 9f;

    private readonly System.Random nahoda;

    // rohovy sloup kovarny je na x = -10, z = -10.46
    private const float ZastenaX = -10.42f;
    private const float ZastenaOd = -10.95f;
    private const float ZastenaDo = -18.3f;

    private const float PlotZ = -18.3f;
    private const float PlotZapad = -60f;
    private const float PlotVychod = 14f;
    // mezera v plotu, kudy zakaznik prichazi
    private const float MezeraOd = -7f;
    private const float MezeraDo = -0.4f;

    private GeometrieDvorku(int seminko)
    {
        nahoda = new System.Random(seminko);
    }

    // vysoka prkenna zastena: schova zakaznika pri pohledu z cesty zapadne od kovarny
    public static GeometrieDvorku Zastena()
    {
        var g = new GeometrieDvorku(5);

        bool vpredu = false;
        for (float z = ZastenaOd; z > ZastenaDo;)
        {
            float sirka = g.Mezi(0.62f, 0.88f);
            float vyska = g.Mezi(7.9f, 8.7f);
            float x = ZastenaX - (vpredu ? 0.09f : 0f); // stridave pres sebe, at mezi prkny neni skvira
            float naklon = g.Mezi(-0.06f, 0.06f);
            g.Prkno(new Vector3(x, -0.1f, z - sirka / 2f), new Vector3(x, vyska, z - sirka / 2f + naklon),
                Vector3.forward, sirka + 0.14f, 0.09f, g.Mezi(-0.16f, 0.16f));
            z -= sirka;
            vpredu = !vpredu;
        }

        foreach (float y in new[] { 1.3f, 4.3f, 7.2f })
            g.Klada(new Vector3(-10.2f, y, -10.9f), new Vector3(-10.2f, y + 0.1f, ZastenaDo - 0.5f), 0.15f, 0.13f);

        foreach (float z in new[] { -12.1f, -15.2f, ZastenaDo })
            g.Klada(new Vector3(-9.86f, -0.2f, z), new Vector3(-9.9f, 8.3f, z + 0.05f), 0.27f, 0.21f);

        // vzpery jako u kovarny
        g.Klada(new Vector3(-9.86f, 4.6f, -12.2f), new Vector3(-9.95f, 7.2f, -14.2f), 0.13f, 0.12f);
        g.Klada(new Vector3(-9.86f, 4.6f, -18.2f), new Vector3(-9.95f, 7.2f, -16.2f), 0.13f, 0.12f);
        return g;
    }

    // nizky plot z planek kolem dvorku, s mezerou pro zakazniky
    public static GeometrieDvorku Plot()
    {
        var g = new GeometrieDvorku(11);
        g.UsekPlotu(PlotZapad, MezeraOd);
        g.UsekPlotu(MezeraDo, PlotVychod);
        return g;
    }

    private void UsekPlotu(float od, float po)
    {
        int poli = Mathf.Max(1, Mathf.RoundToInt((po - od) / 3.3f));
        for (int i = 0; i <= poli; i++)
        {
            float x = Mathf.Lerp(od, po, (float)i / poli);
            Klada(new Vector3(x, -0.2f, PlotZ - 0.2f), new Vector3(x + Mezi(-0.08f, 0.08f), Mezi(3.5f, 3.9f), PlotZ - 0.2f), 0.2f, 0.16f);
        }

        foreach (float y in new[] { 0.9f, 2.5f })
            for (int i = 0; i < poli; i++)
                Klada(new Vector3(Mathf.Lerp(od, po, (float)i / poli) - 0.2f, y + Mezi(-0.08f, 0.08f), PlotZ - 0.02f),
                    new Vector3(Mathf.Lerp(od, po, (i + 1f) / poli) + 0.2f, y + Mezi(-0.08f, 0.08f), PlotZ - 0.02f), 0.1f, 0.08f);

        for (float x = od + 0.25f; x < po - 0.1f; x += Mezi(0.38f, 0.5f))
        {
            float sirka = Mezi(0.24f, 0.34f);
            Prkno(new Vector3(x, -0.1f, PlotZ + 0.12f), new Vector3(x + Mezi(-0.07f, 0.07f), Mezi(2.9f, 3.5f), PlotZ + 0.12f),
                Vector3.right, sirka, 0.07f, Mezi(-0.12f, 0.12f));
        }
    }

    // hlina kolem kovarny, tesne pod jeji podlahou
    public static GeometrieDvorku Zem()
    {
        var g = new GeometrieDvorku(17);
        const int dilku = 60;
        const float pul = 90f;
        for (int i = 0; i <= dilku; i++)
            for (int k = 0; k <= dilku; k++)
            {
                float x = -10f + Rozlozeni(i / (float)dilku) * pul;
                float z = Rozlozeni(k / (float)dilku) * pul;
                g.Body.Add(new Vector3(x, -0.05f - g.Mezi(0f, 0.12f), z));
                g.Normaly.Add(Vector3.up);
                g.Uv.Add(new Vector2(x / 7f, z / 7f));
            }

        for (int i = 0; i < dilku; i++)
            for (int k = 0; k < dilku; k++)
            {
                int a = i * (dilku + 1) + k;
                int b = a + dilku + 1;
                g.Trojuhelniky.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        return g;
    }

    // -1 az 1, uprostred huste a na krajich ridce
    private static float Rozlozeni(float t)
    {
        float s = t * 2f - 1f;
        return s * (0.35f + 0.65f * s * s);
    }

    // ploche kameny v hline zapadne od kovarny a u zakaznika
    public static GeometrieDvorku Kameny()
    {
        var g = new GeometrieDvorku(23);
        var stredy = new List<Vector3>();
        for (int pokus = 0; pokus < 900 && stredy.Count < 150; pokus++)
        {
            float x = -10.8f - 15f * g.Mezi(0f, 1f) * g.Mezi(0f, 1f);
            float z = g.Mezi(-17.5f, 9.5f);
            if (stredy.Count % 5 == 4) // cast kamenu pod zakaznika
            {
                x = g.Mezi(-9f, 3f);
                z = g.Mezi(-17.5f, -11.8f);
            }

            float r = g.Mezi(0.4f, 0.85f);
            bool volno = true;
            foreach (Vector3 s in stredy) // v y je polomer
                if ((s.x - x) * (s.x - x) + (s.z - z) * (s.z - z) < (s.y + r) * (s.y + r) * 0.95f)
                    volno = false;
            if (!volno)
                continue;

            stredy.Add(new Vector3(x, r, z));
            g.Kamen(x, z, r);
        }
        return g;
    }

    private void Kamen(float x, float z, float r)
    {
        int n = nahoda.Next(6, 9);
        float vyska = Mezi(-0.01f, 0.05f);
        float otoceni = Mezi(0f, 6.28f);
        var nahore = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float uhel = otoceni - i * 2f * Mathf.PI / n; // po smeru hodin pri pohledu shora
            float d = r * Mezi(0.78f, 1.05f);
            nahore[i] = new Vector3(x + Mathf.Cos(uhel) * d, vyska + Mezi(-0.015f, 0.015f), z + Mathf.Sin(uhel) * d);
        }

        var posun = new Vector2(Mezi(0f, 1f), Mezi(0f, 1f));
        for (int i = 0; i < n; i++)
        {
            Vector3 a = nahore[i];
            Vector3 b = nahore[(i + 1) % n];
            Trojuhelnik(new Vector3(x, vyska + 0.02f, z), a, b, Vector3.up,
                posun, posun + new Vector2(a.x - x, a.z - z) / 3f, posun + new Vector2(b.x - x, b.z - z) / 3f);

            Vector3 ven = new Vector3((a.x + b.x) / 2f - x, 0f, (a.z + b.z) / 2f - z).normalized;
            Vector3 dolu = Vector3.down * 0.25f + ven * 0.06f;
            Vector2 u = posun + new Vector2(i * 0.2f, 0f);
            Stena(a, b, b + dolu, a + dolu, ven, u, u + new Vector2(0.2f, 0f), u + new Vector2(0.2f, 0.08f), u + new Vector2(0f, 0.08f));
        }
    }

    // prkno od-po; sikmo = o kolik je jeden roh horniho konce vys nez druhy
    private void Prkno(Vector3 od, Vector3 po, Vector3 naSirku, float sirka, float tloustka, float sikmo)
    {
        Vector3 osa = (po - od).normalized;
        Vector3 w = naSirku * (sirka / 2f);
        Vector3 n = Vector3.Cross(osa, naSirku).normalized * (tloustka / 2f);
        Vector3 s = osa * sikmo;

        Vector3 a = od - w, b = od + w, c = po + w + s, d = po - w - s;
        float delka = (po - od).magnitude;
        float u0 = Mezi(0f, 1f);
        float u1 = u0 + delka / DelkaTextury;
        int radek = nahoda.Next(Prken);
        float v0 = V(radek, 0.03f), v1 = V(radek, 0.97f), vk = V(radek, 0.1f);

        Vector2 ua = new Vector2(u0, v0), ub = new Vector2(u0, v1), uc = new Vector2(u1, v1), ud = new Vector2(u1, v0);
        Stena(a + n, b + n, c + n, d + n, n, ua, ub, uc, ud);
        Stena(a - n, b - n, c - n, d - n, -n, ua, ub, uc, ud);
        Stena(a + n, a - n, d - n, d + n, -w, ua, new Vector2(u0, vk), new Vector2(u1, vk), ud);
        Stena(b + n, b - n, c - n, c + n, w, ua, new Vector2(u0, vk), new Vector2(u1, vk), ud);
        Stena(d + n, d - n, c - n, c + n, osa, ua, new Vector2(u0 + 0.01f, v0), new Vector2(u0 + 0.01f, v1), ub);
    }

    // osmihranna kulatina, na konci tenci
    private void Klada(Vector3 od, Vector3 po, float polomerOd, float polomerPo)
    {
        const int hran = 8;
        Vector3 osa = (po - od).normalized;
        Vector3 e1 = Vector3.Cross(osa, Mathf.Abs(osa.y) > 0.7f ? Vector3.right : Vector3.up).normalized;
        Vector3 e2 = Vector3.Cross(osa, e1).normalized;

        float u0 = Mezi(0f, 1f);
        float u1 = u0 + (po - od).magnitude / DelkaTextury;
        int radek = nahoda.Next(Prken, Radku);
        for (int i = 0; i < hran; i++)
        {
            float t0 = i * 2f * Mathf.PI / hran, t1 = (i + 1) * 2f * Mathf.PI / hran;
            Vector3 s0 = e1 * Mathf.Cos(t0) + e2 * Mathf.Sin(t0);
            Vector3 s1 = e1 * Mathf.Cos(t1) + e2 * Mathf.Sin(t1);
            // radek jde po obvodu tam a zpet, at na kulatine neni sev
            float v0 = V(radek, 0.15f + 0.7f * Mathf.Abs(i - hran / 2f) / (hran / 2f));
            float v1 = V(radek, 0.15f + 0.7f * Mathf.Abs(i + 1 - hran / 2f) / (hran / 2f));

            Vector3 a = od + s0 * polomerOd, b = od + s1 * polomerOd, c = po + s1 * polomerPo, d = po + s0 * polomerPo;
            Stena(a, b, c, d, s0 + s1, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));

            Vector2 stred = new Vector2(u0, V(radek, 0.5f));
            Trojuhelnik(po, d, c, osa, stred, stred + new Vector2(0.004f, 0f), stred + new Vector2(0f, 0.02f));
            Trojuhelnik(od, a, b, -osa, stred, stred + new Vector2(0.004f, 0f), stred + new Vector2(0f, 0.02f));
        }
    }

    // radek 0 je v obrazku nahore, v UV se pocita odspodu
    private static float V(int radek, float t)
    {
        return 1f - (radek + t) / Radku;
    }

    private void Stena(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 ven, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        Trojuhelnik(a, b, c, ven, ua, ub, uc);
        Trojuhelnik(a, c, d, ven, ua, uc, ud);
    }

    // ven = kam se trojuhelnik diva, podle toho se srovna poradi bodu
    private void Trojuhelnik(Vector3 a, Vector3 b, Vector3 c, Vector3 ven, Vector2 ua, Vector2 ub, Vector2 uc)
    {
        Vector3 normala = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normala, ven) < 0f)
        {
            (b, c) = (c, b);
            (ub, uc) = (uc, ub);
            normala = -normala;
        }

        int i = Body.Count;
        Body.AddRange(new[] { a, b, c });
        Uv.AddRange(new[] { ua, ub, uc });
        Normaly.AddRange(new[] { normala, normala, normala });
        Trojuhelniky.AddRange(new[] { i, i + 1, i + 2 });
    }

    private float Mezi(float od, float po)
    {
        return od + (float)nahoda.NextDouble() * (po - od);
    }
}
