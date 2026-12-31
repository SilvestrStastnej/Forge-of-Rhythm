using System.Collections.Generic;
using UnityEngine;

// Druha pulka tvaru pro dvorek (GDD 7.1): cesta od mezery v plotu, vesnice, hrad na kopci
// a drevena konstrukce u cesty, na kterou si hrac povesi vetsi ceduli (GDD 7.3).
public partial class GeometrieDvorku
{
    // Misto, na kterem cedule visi. Stejne hodnoty ma Pribijeni.cs, menit je na obou mistech.
    private static readonly Vector3 StredCedule = new Vector3(1.45f, 7.35f, -21.23f);
    private static readonly Vector3 NormalaCedule = new Vector3(-0.17f, 0f, 0.985f);

    // kudy vede cesta od kovarny do vesnice (x, z)
    private static readonly Vector2[] Cesta =
    {
        new Vector2(-3.7f, -14f), new Vector2(-4.7f, -19f), new Vector2(-4.6f, -25f), new Vector2(1.5f, -33f),
        new Vector2(5f, -44f), new Vector2(3f, -54f), new Vector2(6f, -66f), new Vector2(14f, -78f)
    };

    // casti vesnice, kazda ma jiny material
    public class Vesnice
    {
        public readonly GeometrieDvorku Zdi = new GeometrieDvorku(61);     // svetlejsi prkna
        public readonly GeometrieDvorku Strechy = new GeometrieDvorku(62); // tmava prkna
        public readonly GeometrieDvorku Tramy = new GeometrieDvorku(63);   // skoro cerne drevo
        public readonly GeometrieDvorku Kamen = new GeometrieDvorku(64);
        public readonly GeometrieDvorku Okna = new GeometrieDvorku(65);    // sviti
        public readonly GeometrieDvorku Kopec = new GeometrieDvorku(66);
        public readonly List<Vector3> Svetla = new List<Vector3>();        // zare z oken pred domy
    }

    // mistni souradnice domu: x do strany, y nahoru, z dopredu ke kovarne
    private readonly struct Misto
    {
        private readonly Vector3 stred, vpravo, dopredu;

        public Misto(float x, float z, float uhel, float y = 0f)
        {
            stred = new Vector3(x, y, z);
            dopredu = new Vector3(Mathf.Sin(uhel), 0f, Mathf.Cos(uhel));
            vpravo = new Vector3(Mathf.Cos(uhel), 0f, -Mathf.Sin(uhel));
        }

        public Vector3 Bod(float x, float y, float z) => stred + Smer(x, y, z);
        public Vector3 Smer(float x, float y, float z) => vpravo * x + Vector3.up * y + dopredu * z;
    }

    public static Vesnice PostavVesnici()
    {
        var v = new Vesnice();
        //        x      z     uhel   sirka hloubka vyska kamenny okna (1 vpravo, 2 vlevo, 4 ve stitu)
        Dum(v, -6f, -45f, 0.25f, 6f, 7f, 3.6f, false, 3);
        Dum(v, 12.5f, -42f, -0.45f, 6.5f, 8f, 3.8f, true, 5);
        Dum(v, -3.5f, -60f, 0.3f, 7f, 7f, 4f, true, 1);
        Dum(v, 13.5f, -56f, -0.35f, 6f, 7f, 3.6f, false, 7);
        Dum(v, 22f, -50f, -0.6f, 6.5f, 7f, 3.8f, false, 2);
        Dum(v, -13f, -56f, 0.5f, 6.5f, 8f, 3.8f, false, 5);
        Dum(v, 6.5f, -76f, 0.05f, 6.5f, 7f, 4f, false, 3);
        Dum(v, 24f, -66f, -0.4f, 7f, 8f, 4f, true, 3);
        Kostel(v);
        Hrad(v);
        return v;
    }

    private static void Dum(Vesnice v, float x, float z, float uhel, float sirka, float hloubka, float vyska, bool kamenny, int okna, float y = 0f)
    {
        var m = new Misto(x, z, uhel, y);
        float w = sirka / 2f, d = hloubka / 2f, stit = sirka * 0.62f;

        // zdi, dole kamenna podezdivka
        if (kamenny)
            v.Kamen.Kvadr(m, 0f, 0f, 0f, sirka, vyska, hloubka);
        else
            for (int strana = -1; strana <= 1; strana += 2)
            {
                v.Zdi.StenaZPrken(m.Bod(-w, 0f, d * strana), m.Smer(1f, 0f, 0f), sirka, vyska, m.Smer(0f, 0f, strana));
                v.Zdi.StenaZPrken(m.Bod(w * strana, 0f, -d), m.Smer(0f, 0f, 1f), hloubka, vyska, m.Smer(strana, 0f, 0f));
            }
        v.Kamen.Kvadr(m, 0f, 0f, 0f, sirka + 0.15f, vyska * 0.28f, hloubka + 0.15f);
        if (y > 0f) // na svahu jde podezdivka hloubeji, at dum vepredu nevisi ve vzduchu
            v.Kamen.Kvadr(m, 0f, -3.5f, 0f, sirka + 0.15f, 3.5f, hloubka + 0.15f);

        // stity
        for (int strana = -1; strana <= 1; strana += 2)
        {
            Vector2 u = new Vector2(v.Zdi.Mezi(0f, 1f), V(3, 0.5f));
            const int pasu = 8; // svisla prkna
            for (int i = 0; i < pasu; i++)
            {
                float a = -w + sirka * i / pasu, b = -w + sirka * (i + 1) / pasu;
                float ha = stit * (1f - Mathf.Abs(a) / w), hb = stit * (1f - Mathf.Abs(b) / w);
                float v0 = V(i % Prken, 0.04f), v1 = V(i % Prken, 0.96f);
                v.Zdi.Stena(m.Bod(a, vyska, d * strana), m.Bod(b, vyska, d * strana), m.Bod(b, vyska + hb, d * strana), m.Bod(a, vyska + ha, d * strana),
                    m.Smer(0f, 0f, strana), new Vector2(u.x, v0), new Vector2(u.x, v1), new Vector2(u.x + hb / DelkaTextury, v1), new Vector2(u.x + ha / DelkaTextury, v0));
            }
        }

        // strecha: dlouha prkna pres sebe, od okapu k hrebeni
        const int rad = 7;
        const float presah = 0.6f;
        for (int strana = -1; strana <= 1; strana += 2)
        {
            Vector3 okap = m.Bod(strana * (w + presah), vyska - stit * presah / w, 0f);
            Vector3 hreben = m.Bod(0f, vyska + stit, 0f);
            Vector3 nahoru = (hreben - okap).normalized;
            Vector3 ven = Vector3.Cross(nahoru, m.Smer(0f, 0f, 1f)).normalized;
            if (ven.y < 0f)
                ven = -ven;
            Vector3 podel = m.Smer(0f, 0f, d + 0.55f);
            float sirkaPrkna = (hreben - okap).magnitude / rad;
            for (int i = 0; i < rad; i++)
            {
                Vector3 s = okap + (hreben - okap) * ((i + 0.5f) / rad) + ven * 0.1f;
                Vector3 naSirku = (nahoru - ven * 0.12f).normalized; // spodni hrana prekryva prkno pod ni
                v.Strechy.Prkno(s - podel, s + podel, naSirku, sirkaPrkna * 1.15f, 0.1f, 0f);
            }
        }

        // tramy, dvere a okna na stitu ke kovarne
        float cil = d + 0.03f;
        for (int strana = -1; strana <= 1; strana += 2)
            v.Tramy.Prkno(m.Bod(strana * (w - 0.12f), 0f, cil + 0.05f), m.Bod(strana * (w - 0.12f), vyska, cil + 0.05f), m.Smer(1f, 0f, 0f), 0.24f, 0.12f, 0f);
        v.Tramy.Prkno(m.Bod(-w, vyska, cil + 0.05f), m.Bod(w, vyska, cil + 0.05f), Vector3.up, 0.24f, 0.12f, 0f);
        v.Tramy.Prkno(m.Bod(-w * 0.1f, 0f, cil + 0.06f), m.Bod(-w * 0.1f, 2.2f, cil + 0.06f), m.Smer(1f, 0f, 0f), 1.1f, 0.12f, 0f);
        if ((okna & 1) != 0)
            Okno(v, m, sirka * 0.3f, vyska * 0.58f, cil + 0.09f);
        if ((okna & 2) != 0)
            Okno(v, m, -sirka * 0.33f, vyska * 0.58f, cil + 0.09f);
        if ((okna & 4) != 0)
            Okno(v, m, 0f, vyska + stit * 0.35f, cil + 0.09f);

        v.Kamen.Kvadr(m, sirka * 0.22f, vyska + stit * 0.85f - 1.2f, -hloubka * 0.2f, 0.8f, 2.4f, 0.8f); // komin
        v.Svetla.Add(m.Bod(0f, 2.6f, d + 1.8f));
    }

    // svitici okno s tmavym krizem
    private static void Okno(Vesnice v, Misto m, float x, float y, float z)
    {
        v.Okna.Sklo(m.Bod(x, y, z), m.Smer(1f, 0f, 0f), m.Smer(0f, 0f, 1f), 0.8f, 0.9f);
        v.Tramy.Prkno(m.Bod(x, y - 0.47f, z + 0.03f), m.Bod(x, y + 0.47f, z + 0.03f), m.Smer(1f, 0f, 0f), 0.08f, 0.04f, 0f);
        v.Tramy.Prkno(m.Bod(x - 0.42f, y, z + 0.03f), m.Bod(x + 0.42f, y, z + 0.03f), Vector3.up, 0.08f, 0.04f, 0f);
    }

    private static void Kostel(Vesnice v)
    {
        var m = new Misto(-1f, -76f, 0.1f);
        v.Kamen.Kvadr(m, 0f, 0f, 0f, 4f, 13f, 4f);
        v.Strechy.Kuzel(m.Bod(0f, 13f, 0f), 3.3f, 0f, 8f, 4, 0.1f + Mathf.PI / 4f, false);
        v.Okna.Sklo(m.Bod(0f, 9.8f, 2.04f), m.Smer(1f, 0f, 0f), m.Smer(0f, 0f, 1f), 0.9f, 1.9f);
    }

    private static void Hrad(Vesnice v)
    {
        const float x = 30f, z = -140f, zem = 14f;
        v.Kopec.Kupole(new Vector3(x, -6f, z), 52f, 21.8f);

        var m = new Misto(x, z, 0f);
        Hradba(v, m, 0f, zem, 6f, 26f, 7f, 2f);
        Hradba(v, m, 2f, zem, -2f, 13f, 13f, 9f);
        Vez(v, m, -13f, zem - 2f, 6f, 2.8f, 13f, true);
        Vez(v, m, 13f, zem - 2f, 6f, 2.8f, 12f, true);
        Vez(v, m, -3.2f, zem, 6.5f, 2f, 10f, false);
        Vez(v, m, 3.2f, zem, 6.5f, 2f, 10f, false);
        Vez(v, m, -6f, zem, -3f, 3.2f, 20f, true);
    }

    // zed s cimburim
    private static void Hradba(Vesnice v, Misto m, float x, float y, float z, float sirka, float vyska, float hloubka)
    {
        v.Kamen.Kvadr(m, x, y, z, sirka, vyska, hloubka);
        for (float zub = -sirka / 2f + 0.6f; zub < sirka / 2f; zub += 1.8f)
            v.Kamen.Kvadr(m, x + zub, y + vyska, z, 0.9f, 1f, hloubka + 0.2f);
    }

    private static void Vez(Vesnice v, Misto m, float x, float y, float z, float r, float vyska, bool strecha)
    {
        v.Kamen.Kuzel(m.Bod(x, y, z), r * 1.08f, r, vyska, 14, 0f, true);
        if (strecha)
            v.Strechy.Kuzel(m.Bod(x, y + vyska, z), r * 1.3f, 0f, r * 2.6f, 14, 0f, false);
        else
            v.Kamen.Kuzel(m.Bod(x, y + vyska - 0.2f, z), r * 1.18f, r * 1.18f, 1.4f, 14, 0f, true);

        foreach (Vector2 okno in new[] { new Vector2(0f, 0.72f), new Vector2(0.5f, 0.45f) })
        {
            float s = Mathf.Sin(okno.x), c = Mathf.Cos(okno.x);
            v.Okna.Sklo(m.Bod(x + s * r * 1.1f, y + vyska * okno.y, z + c * r * 1.1f), m.Smer(c, 0f, -s), m.Smer(s, 0f, c), 0.7f, 1.5f);
        }
    }

    // pas hliny tesne nad travou
    public static GeometrieDvorku CestaDoVesnice()
    {
        var g = new GeometrieDvorku(67);
        const int dilku = 70;
        for (int i = 0; i <= dilku; i++)
        {
            Vector2 stred = BodCesty(i / (float)dilku);
            Vector2 a = BodCesty((i - 0.5f) / dilku), b = BodCesty((i + 0.5f) / dilku);
            Vector3 podel = new Vector3(b.x - a.x, 0f, b.y - a.y).normalized;
            for (int strana = -1; strana <= 1; strana += 2)
            {
                float pul = 1.9f + Mathf.Sin(i * 1.7f + strana) * 0.22f;
                g.Body.Add(new Vector3(stred.x - podel.z * pul * strana, -0.02f, stred.y + podel.x * pul * strana));
                g.Normaly.Add(Vector3.up);
                g.Uv.Add(new Vector2(0.5f + strana * 0.35f, i * 0.35f));
            }

            if (i == dilku)
                continue;
            int k = i * 2;
            g.Trojuhelniky.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
        }
        return g;
    }

    // hladka krivka pres body cesty, t = 0 u kovarny, 1 ve vesnici
    private static Vector2 BodCesty(float t)
    {
        int useku = Cesta.Length - 1;
        float kde = Mathf.Clamp01(t) * useku;
        int i = Mathf.Min((int)kde, useku - 1);
        float f = kde - i;
        Vector2 a = Cesta[Mathf.Max(i - 1, 0)], b = Cesta[i], c = Cesta[i + 1], d = Cesta[Mathf.Min(i + 2, useku)];
        return (b * 2f + (c + a * -1f) * f + (a * 2f + b * -5f + c * 4f + d * -1f) * (f * f)
            + (a * -1f + b * 3f + c * -3f + d) * (f * f * f)) * 0.5f;
    }

    private static bool NaCeste(float x, float z)
    {
        for (int i = 1; i < 5; i++)
            if (OdUsecky(x, z, Cesta[i].x, Cesta[i].y, Cesta[i + 1].x, Cesta[i + 1].y) < 1.7f)
                return true;
        return false;
    }

    // pruhled od pultu na vesnici, tam les neroste
    private static bool VeVesnici(float x, float z)
    {
        return z < -19f && z > -45f && x < 34f && x > -15f + (z + 19f) * 0.1f;
    }

    // dva sloupy, tram a striska u cesty; stoji porad, cedule na ni pribude az po koupi
    public static GeometrieDvorku RamCedule()
    {
        var g = new GeometrieDvorku(68);
        Vector3 n = NormalaCedule.normalized;
        Vector3 vpravo = Vector3.Cross(Vector3.up, n).normalized;
        Vector3 Bod(float x, float y, float z) => StredCedule + vpravo * x + Vector3.up * y + n * z;

        const float hloubka = -0.29f; // cedule visi kousek pred tramem
        const float hrebiky = 1.82f;  // vyska rady hrebiku
        for (int strana = -1; strana <= 1; strana += 2)
        {
            g.Prkno(Bod(strana * 2.8f, -StredCedule.y - 0.2f, hloubka), Bod(strana * 2.8f, hrebiky + 0.55f, hloubka), vpravo, 0.42f, 0.42f, 0f);
            g.Prkno(Bod(strana * 2.7f, hrebiky - 1.1f, hloubka), Bod(strana * 2.0f, hrebiky, hloubka), vpravo, 0.2f, 0.2f, 0f);
            Vector3 sklon = (n * strana + Vector3.up * -0.6f).normalized;
            Vector3 stred = Bod(0f, hrebiky + 0.72f, hloubka + strana * 0.38f);
            g.Prkno(stred - vpravo * 3.45f, stred + vpravo * 3.45f, sklon, 0.98f, 0.1f, 0f);
        }
        g.Prkno(Bod(-3.25f, hrebiky + 0.1f, hloubka), Bod(3.25f, hrebiky + 0.1f, hloubka), Vector3.up, 0.46f, 0.38f, 0f);
        return g;
    }

    // --- pomocne tvary ---

    // svisla prkna vedle sebe, bez tloustky
    private void StenaZPrken(Vector3 roh, Vector3 podel, float delka, float vyska, Vector3 ven)
    {
        int prken = Mathf.Max(1, Mathf.RoundToInt(delka / 0.6f));
        for (int i = 0; i < prken; i++)
        {
            Vector3 a = roh + podel * (delka * i / prken), b = roh + podel * (delka * (i + 1) / prken);
            Vector3 h = Vector3.up * vyska;
            int radek = nahoda.Next(Prken);
            float u0 = Mezi(0f, 1f), u1 = u0 + vyska / DelkaTextury, v0 = V(radek, 0.03f), v1 = V(radek, 0.97f);
            Stena(a, b, b + h, a + h, ven, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
        }
    }

    // kamenny kvadr bez spodku, y je spodni hrana; textura zdiva ma 4 x 4 jednotky
    private void Kvadr(Misto m, float x, float y, float z, float sirka, float vyska, float hloubka)
    {
        float w = sirka / 2f, d = hloubka / 2f;
        var posun = new Vector2(Mezi(0f, 1f), Mezi(0f, 1f));
        for (int strana = -1; strana <= 1; strana += 2)
        {
            Zed(m.Bod(x - w, y, z + d * strana), m.Smer(sirka, 0f, 0f), Vector3.up * vyska, m.Smer(0f, 0f, strana), posun);
            Zed(m.Bod(x + w * strana, y, z - d), m.Smer(0f, 0f, hloubka), Vector3.up * vyska, m.Smer(strana, 0f, 0f), posun);
        }
        Zed(m.Bod(x - w, y + vyska, z - d), m.Smer(sirka, 0f, 0f), m.Smer(0f, 0f, hloubka), Vector3.up, posun);
    }

    private void Zed(Vector3 roh, Vector3 a, Vector3 b, Vector3 ven, Vector2 posun)
    {
        float u = a.magnitude / 4f, v = b.magnitude / 4f;
        Stena(roh, roh + a, roh + a + b, roh + b, ven, posun, posun + new Vector2(u, 0f), posun + new Vector2(u, v), posun + new Vector2(0f, v));
    }

    private void Sklo(Vector3 stred, Vector3 vpravo, Vector3 ven, float sirka, float vyska)
    {
        Vector3 a = vpravo * (sirka / 2f), b = Vector3.up * (vyska / 2f);
        Stena(stred - a - b, stred + a - b, stred + a + b, stred - a + b, ven,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
    }

    // vez (kamen) nebo spicata strecha (prkna); horni polomer 0 = spicka
    private void Kuzel(Vector3 dole, float r0, float r1, float vyska, int hran, float otoceni, bool kamen)
    {
        for (int i = 0; i < hran; i++)
        {
            float t0 = otoceni + i * 2f * Mathf.PI / hran, t1 = otoceni + (i + 1) * 2f * Mathf.PI / hran;
            Vector3 s0 = new Vector3(Mathf.Sin(t0), 0f, Mathf.Cos(t0)), s1 = new Vector3(Mathf.Sin(t1), 0f, Mathf.Cos(t1));
            Vector3 h = dole + Vector3.up * vyska;
            Vector3 ven = s0 + s1 + Vector3.up * ((r0 - r1) / vyska);
            if (kamen)
            {
                float u0 = i * 2f * Mathf.PI * r0 / hran / 4f, u1 = (i + 1) * 2f * Mathf.PI * r0 / hran / 4f;
                Stena(dole + s0 * r0, dole + s1 * r0, h + s1 * r1, h + s0 * r1, ven,
                    new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, vyska / 4f), new Vector2(u0, vyska / 4f));
                Trojuhelnik(h, h + s0 * r1, h + s1 * r1, Vector3.up, new Vector2(0f, 0f), new Vector2(s0.x * r1, s0.z * r1) / 4f, new Vector2(s1.x * r1, s1.z * r1) / 4f);
            }
            else
            {
                float u = Mezi(0f, 1f);
                int radek = nahoda.Next(Prken);
                Trojuhelnik(dole + s0 * r0, dole + s1 * r0, h, ven, new Vector2(u, V(radek, 0.05f)), new Vector2(u, V(radek, 0.95f)),
                    new Vector2(u + vyska / DelkaTextury, V(radek, 0.5f)));
            }
        }
    }

    // travnaty kopec; normaly jsou hladke, at na nem nejsou videt hrany
    private void Kupole(Vector3 stred, float r, float vyska)
    {
        const int kolem = 32, nahoru = 10;
        int prvni = Body.Count; // kopcu muze byt v jedne siti vic
        for (int k = 0; k <= nahoru; k++)
            for (int i = 0; i <= kolem; i++)
            {
                float a = i * 2f * Mathf.PI / kolem, b = k * 0.5f * Mathf.PI / nahoru;
                var smer = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b));
                Vector3 bod = stred + new Vector3(smer.x * r, smer.y * vyska, smer.z * r);
                Body.Add(bod);
                Normaly.Add(new Vector3(smer.x / r, smer.y / vyska, smer.z / r).normalized);
                Uv.Add(new Vector2(bod.x / 7f, bod.z / 7f));
            }

        for (int k = 0; k < nahoru; k++)
            for (int i = 0; i < kolem; i++)
            {
                int a = prvni + k * (kolem + 1) + i, b = a + kolem + 1;
                Trojuhelniky.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
    }
}
