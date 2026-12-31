using System.Collections.Generic;
using UnityEngine;

// Tvary pro dvorek za pultem (GDD 7.1). Jen pocita body a trojuhelniky, objekty
// a materialy z nich dela StavbaDvorku. Souradnice jsou rovnou souradnice sceny.
public partial class GeometrieDvorku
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
    private bool bezVesnice; // vynechava stromy ve vyhledu na vesnici

    // rohovy sloup kovarny je na x = -10, z = -10.46
    private const float ZastenaX = -10.42f;
    private const float ZastenaOd = -10.95f;
    private const float ZastenaDo = -18.3f;

    private const float PlotZ = -18.3f;
    private const float PlotZapad = -60f;
    private const float PlotVychod = 14f;
    // mezera v plotu, kudy zakaznik prichazi; na zapad je sirsi, protoze obchazi sloup cedule
    private const float MezeraOd = -8.6f;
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

    // zem kolem kovarny, tesne pod jeji podlahou. Hlina a trava jsou dve casti jedne site:
    // travnate trojuhelniky ma jedna, zbytek druha. Hranici mezi nimi zakryvaji trsy travy.
    public static GeometrieDvorku Zem(bool travnata)
    {
        var g = new GeometrieDvorku(17); // stejne seminko pro obe casti, at na sebe navazuji
        const int dilku = 120;
        const float pul = 90f;
        for (int i = 0; i <= dilku; i++)
            for (int k = 0; k <= dilku; k++)
            {
                float x = -10f + Rozlozeni(i / (float)dilku) * pul;
                float z = Rozlozeni(k / (float)dilku) * pul;
                g.Body.Add(new Vector3(x, -0.05f - g.Mezi(0f, 0.1f), z));
                g.Normaly.Add(Vector3.up);
                g.Uv.Add(new Vector2(x / 7f, z / 7f));
            }

        for (int i = 0; i < dilku; i++)
            for (int k = 0; k < dilku; k++)
            {
                int a = i * (dilku + 1) + k;
                int b = a + dilku + 1;
                g.DilekZeme(a, a + 1, b + 1, travnata);
                g.DilekZeme(a, b + 1, b, travnata);
            }
        return g;
    }

    private void DilekZeme(int a, int b, int c, bool travnata)
    {
        Vector3 stred = (Body[a] + Body[b] + Body[c]) * (1f / 3f);
        if (Travnatost(stred.x, stred.z) > 0f == travnata)
            Trojuhelniky.AddRange(new[] { a, b, c });
    }

    // kladne cislo = trava, zaporne = vyslapana hlina
    private static float Travnatost(float x, float z)
    {
        float predKovarnou = OdUsecky(x, z, -12.5f, -13f, -12.5f, 10f) - 3.2f;
        float zakaznik = OdUsecky(x, z, -3.7f, -12f, -3.7f, -32f) - 2.4f;
        float cesta = Mathf.Min(OdUsecky(x, z, -9f, 14.13f, -32.97f, 14.13f), OdUsecky(x, z, -32.97f, 14.13f, -32.97f, 0f)) - 2.2f;
        float vlneni = Mathf.Sin(x * 0.9f + 1.3f * Mathf.Sin(z * 0.6f)) * 0.6f + Mathf.Sin(z * 1.7f + x * 0.5f) * 0.4f;
        return Mathf.Min(predKovarnou, Mathf.Min(zakaznik, cesta)) + vlneni;
    }

    private static float OdUsecky(float x, float z, float ax, float az, float bx, float bz)
    {
        float dx = bx - ax, dz = bz - az;
        float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
        float ox = x - ax - dx * t, oz = z - az - dz * t;
        return Mathf.Sqrt(ox * ox + oz * oz);
    }

    // podlaha kovarny a trziste, tam nic neroste
    private static bool Uvnitr(float x, float z)
    {
        return x > -11.1f && x < 11f && z > -11.2f && z < 31f;
    }

    // Rostliny.png, 4 x 2 obrazky: 0 trava, 1 vysoka trava, 2 kopretiny, 3 zlute kvety,
    // 4 siroke listy, 5 kapradi, 6 trava s klasy, 7 fialove kvety
    public static GeometrieDvorku Rostliny()
    {
        var g = new GeometrieDvorku(31);
        int zasazeno = 0;
        for (int pokus = 0; pokus < 20000 && zasazeno < 3000; pokus++)
        {
            float x = g.Mezi(-48f, 13f);
            float z = g.Mezi(-30f, 32f);
            float travnatost = Travnatost(x, z);
            if (Uvnitr(x, z) || travnatost < -0.25f)
                continue;

            // u pesiny husteji, dal od ni ridce
            if (g.Mezi(0f, 1f) > 1.15f - travnatost * 0.07f)
                continue;

            double los = g.nahoda.NextDouble();
            int druh = los < 0.58 ? 0 : los < 0.8 ? 1 : los < 0.825 ? 2 : los < 0.85 ? 3 : los < 0.89 ? 4 : los < 0.98 ? 6 : 7;
            float velikost = druh == 0 ? g.Mezi(0.9f, 1.5f) : g.Mezi(1.2f, 1.9f);
            if (travnatost < 0.6f)
            {
                druh = 0;
                velikost *= 0.75f;
            }
            g.Kriz(x, -0.12f, z, velikost * 1.15f, velikost, druh % 4, druh / 4, 4, 2);
            zasazeno++;
        }

        // vyssi porost u paty zasteny a plotu
        for (float z = ZastenaOd - 0.4f; z > ZastenaDo; z -= g.Mezi(0.5f, 0.9f))
            g.Vysoka(-10.9f - g.Mezi(0f, 0.35f), z);
        for (float x = PlotZapad; x < PlotVychod; x += g.Mezi(0.7f, 1.3f))
            if (x < MezeraOd || x > MezeraDo)
                g.Vysoka(x, PlotZ + g.Mezi(0.3f, 0.8f));
        return g;
    }

    private void Vysoka(float x, float z)
    {
        int druh = new[] { 1, 1, 6, 4, 5, 2 }[nahoda.Next(6)];
        float v = Mezi(1.4f, 2.4f);
        Kriz(x, -0.12f, z, v * 1.1f, v, druh % 4, druh / 4, 4, 2);
    }

    // Stromy.png, 2 x 2 obrazky: 0 dub, 1 briza, 2 smrk, 3 liska
    public static GeometrieDvorku Stromy()
    {
        var g = new GeometrieDvorku(43);

        // co by stalo ve vyhledu na vesnici nebo na vesnicky na kopcich, se vynecha (viz Obrazek); zbytek lesa se tim nezmeni
        g.bezVesnice = true;
        g.Platno(-6.6f, -24.6f, 10.5f, 9.6f, 0.15f, 3);
        g.Platno(-1.2f, -25f, 10f, 9.2f, -0.2f, 3);
        g.Platno(-3.9f, -25.6f, 10.5f, 10f, 0f, 3);

        // mensi kere podel plotu
        for (float x = -58f; x < 12f; x += g.Mezi(4f, 8f))
            if (x < -9.5f || x > 2f)
            {
                float v = g.Mezi(4f, 6.5f);
                g.Kriz(x, -0.3f, PlotZ - g.Mezi(2.5f, 4f), v * 1.1f, v, 1, 1, 2, 2);
            }

        // les za plotem, na zapade za cestou a na severu
        for (float x = -70f; x < 30f; x += g.Mezi(3.5f, 6f))
            g.Strom(x, g.Mezi(-42f, -29f));
        for (float z = -30f; z < 50f; z += g.Mezi(3.5f, 6f))
            g.Strom(g.Mezi(-64f, -46f), z);
        for (float x = -50f; x < 30f; x += g.Mezi(4f, 7f))
            g.Strom(x, g.Mezi(40f, 54f));

        // lisky v zatacce cesty, zpoza nich zakaznik prichazi; jsou natocene k pultu
        g.bezVesnice = false;
        g.Platno(4.2f, -30f, 10f, 9.2f, 0.3f, 3);
        g.Platno(6.8f, -30.8f, 9.5f, 8.4f, 0.5f, 3);

        // az za vsim ostatnim, at se drive zasazene stromy nepohnou
        g.LesNaVychode();
        return g;
    }

    // hluboky les vychodne od kovarny a stanku, navazuje na severni radu stromu
    private void LesNaVychode()
    {
        bezVesnice = true;
        const float roztec = 6.5f;
        for (float x = 21f; x < 72f; x += roztec)
            for (float z = -44f; z < 58f; z += roztec)
            {
                float sx = x + Mezi(-2.4f, 2.4f), sz = z + Mezi(-2.4f, 2.4f);
                if (sx > 30f || sz < 38f) // jinde uz stoji severni rada
                    Strom(sx, sz);
            }

        // kere na okraji lesa
        for (float z = -17f; z < 38f; z += Mezi(3.5f, 6.5f))
        {
            float v = Mezi(3.5f, 6f);
            Kriz(Mezi(15.5f, 18.5f), -0.3f, z, v * 1.1f, v, 1, 1, 2, 2);
        }
        bezVesnice = false;
    }

    private void Strom(float x, float z)
    {
        int druh = new[] { 0, 0, 1, 2, 2 }[nahoda.Next(5)];
        float v = druh == 2 ? Mezi(17f, 25f) : Mezi(14f, 20f);
        Kriz(x, -0.3f, z, v, v, druh % 2, druh / 2, 2, 2);
    }

    // dva zkrizene obrazky, at je rostlina videt ze vsech stran
    private void Kriz(float x, float y, float z, float sirka, float vyska, int sloupec, int radek, int sloupcu, int radku)
    {
        float uhel = Mezi(0.45f, 1.1f);
        Obrazek(x, y, z, sirka, vyska, uhel, sloupec, radek, sloupcu, radku);
        Obrazek(x, y, z, sirka, vyska, uhel + Mathf.PI / 2f, sloupec, radek, sloupcu, radku);
    }

    private void Platno(float x, float z, float sirka, float vyska, float uhel, int druh)
    {
        Obrazek(x, -0.3f, z, sirka, vyska, uhel, druh % 2, druh / 2, 2, 2);
    }

    // stojici obdelnik s obrazkem; material je oboustranny a normala miri nahoru,
    // aby byly rostliny osvetlene stejne jako zem
    private void Obrazek(float x, float y, float z, float sirka, float vyska, float uhel, int sloupec, int radek, int sloupcu, int radku)
    {
        var pul = new Vector3(Mathf.Cos(uhel), 0f, Mathf.Sin(uhel)) * (sirka / 2f);
        var dole = new Vector3(x, y, z);
        Vector3 nahoru = Vector3.up * vyska;

        const float okraj = 0.004f;
        float u0 = (float)sloupec / sloupcu + okraj, u1 = (sloupec + 1f) / sloupcu - okraj;
        float v0 = 1f - (radek + 1f) / radku + okraj, v1 = 1f - (float)radek / radku - okraj;
        if (nahoda.Next(2) == 0)
            (u0, u1) = (u1, u0);

        if (NaCeste(x, z) || VNore(x, z) || bezVesnice && (VeVesnici(x, z) || VeVyhledu(x, z, SirkaVyhledu)))
            return;

        int i = Body.Count;
        Body.AddRange(new[] { dole - pul, dole + pul, dole + pul + nahoru, dole - pul + nahoru });
        Uv.AddRange(new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) });
        Normaly.AddRange(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        Trojuhelniky.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
    }

    // sudy, kolo od vozu, naradi a drevo u zasteny (drevene casti)
    public static GeometrieDvorku VeciDrevo()
    {
        var g = new GeometrieDvorku(53);
        foreach (Vector3 s in Sudy)
            g.Sud(s.x, s.z, s.y, false);

        g.Kolo(false);

        // naradi oprene o zastenu
        foreach (float z in Naradi)
            g.Klada(new Vector3(-11.75f, -0.05f, z), new Vector3(-10.68f, 5.1f, z - 0.25f), 0.07f, 0.055f);

        // hranicka polen
        for (int rada = 0; rada < 4; rada++)
            for (int i = 0; i < 6 - rada; i++)
            {
                float r = g.Mezi(0.2f, 0.25f);
                float z = -17.9f + 0.47f * (i + rada * 0.5f);
                float y = 0.18f + rada * 0.41f;
                float x = -13f + g.Mezi(-0.12f, 0.12f);
                g.Klada(new Vector3(x, y, z), new Vector3(x + 1.9f, y, z + g.Mezi(-0.04f, 0.04f)), r, r * 0.95f);
            }
        return g;
    }

    // obruce, kovani, hroty a retezy
    public static GeometrieDvorku VeciKov()
    {
        var g = new GeometrieDvorku(59);
        foreach (Vector3 s in Sudy)
            g.Sud(s.x, s.z, s.y, true);

        g.Kolo(true);

        // vidle a lopata
        Vector3 vidle = new Vector3(-10.68f, 5.1f, Naradi[0] - 0.25f);
        g.Klada(vidle + new Vector3(0f, 0f, -0.32f), vidle + new Vector3(0f, 0f, 0.32f), 0.045f, 0.045f);
        for (int i = -1; i <= 1; i++)
            g.Klada(vidle + new Vector3(0f, 0f, i * 0.3f), vidle + new Vector3(0.05f, 1.1f, i * 0.26f), 0.04f, 0.012f);
        Vector3 lopata = new Vector3(-10.7f, 4.9f, Naradi[1] - 0.25f);
        g.Prkno(lopata, lopata + new Vector3(0.06f, 1.15f, 0f), Vector3.forward, 0.52f, 0.05f, 0f);

        // retezy povesene na zastene
        g.Retez(new Vector3(-10.68f, 6.9f, -14.7f), 2.6f);
        g.Retez(new Vector3(-10.68f, 6.7f, -15.15f), 1.8f);
        return g;
    }

    // x, vyska, z
    private static readonly Vector3[] Sudy =
    {
        new Vector3(-12f, 2.5f, -12.1f), new Vector3(-13.6f, 2.2f, -13.4f), new Vector3(-12.2f, 1.6f, -14.3f)
    };
    private static readonly float[] Naradi = { -13.2f, -14.05f };

    private void Sud(float x, float z, float vyska, bool obruce)
    {
        const int hran = 16;
        float r = vyska * 0.36f;
        float[] vysky = obruce ? new[] { 0.06f, 0.14f, 0.3f, 0.38f, 0.62f, 0.7f, 0.86f, 0.94f }
            : new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f };
        float pridat = obruce ? 0.025f : 0f;
        float u0 = Mezi(0f, 1f);

        for (int k = 0; k < vysky.Length - 1; k += obruce ? 2 : 1)
            for (int i = 0; i < hran; i++)
            {
                float t0 = i * 2f * Mathf.PI / hran, t1 = (i + 1) * 2f * Mathf.PI / hran;
                Vector3 s0 = new Vector3(Mathf.Cos(t0), 0f, Mathf.Sin(t0)), s1 = new Vector3(Mathf.Cos(t1), 0f, Mathf.Sin(t1));
                float ha = vysky[k], hb = vysky[k + 1];
                float ra = r * Bricho(ha) + pridat, rb = r * Bricho(hb) + pridat;
                Vector3 da = new Vector3(x, ha * vyska - 0.05f, z), db = new Vector3(x, hb * vyska - 0.05f, z);

                Vector2 ua, ub, uc, ud;
                if (obruce)
                {
                    ua = new Vector2(i * 0.12f, 0f);
                    ub = ua + new Vector2(0.12f, 0f);
                    uc = ua + new Vector2(0.12f, 0.08f);
                    ud = ua + new Vector2(0f, 0.08f);
                }
                else
                {
                    int radek = i * 5 % Prken; // kazda duzina je jine prkno
                    float du = u0 + i * 0.13f;
                    ua = new Vector2(du + ha * 0.25f, V(radek, 0.04f));
                    ub = new Vector2(du + ha * 0.25f, V(radek, 0.96f));
                    uc = new Vector2(du + hb * 0.25f, V(radek, 0.96f));
                    ud = new Vector2(du + hb * 0.25f, V(radek, 0.04f));
                }
                Stena(da + s0 * ra, da + s1 * ra, db + s1 * rb, db + s0 * rb, s0 + s1, ua, ub, uc, ud);
            }

        if (obruce)
            return;

        // viko kousek pod okrajem a vnitrek okraje
        float rv = r * Bricho(1f);
        for (int i = 0; i < hran; i++)
        {
            float t0 = i * 2f * Mathf.PI / hran, t1 = (i + 1) * 2f * Mathf.PI / hran;
            Vector3 s0 = new Vector3(Mathf.Cos(t0), 0f, Mathf.Sin(t0)) * rv, s1 = new Vector3(Mathf.Cos(t1), 0f, Mathf.Sin(t1)) * rv;
            Vector3 okraj = new Vector3(x, vyska - 0.05f, z), viko = new Vector3(x, vyska - 0.2f, z);
            Vector2 us = new Vector2(u0, V(2, 0.5f));
            Trojuhelnik(viko, viko + s0, viko + s1, Vector3.up, us,
                us + new Vector2(s0.x * 0.1f, s0.z * 0.05f), us + new Vector2(s1.x * 0.1f, s1.z * 0.05f));
            Stena(okraj + s0, okraj + s1, viko + s1, viko + s0, -(s0 + s1), us, us + new Vector2(0.03f, 0f), us + new Vector2(0.03f, 0.02f), us + new Vector2(0f, 0.02f));
        }
    }

    private static float Bricho(float t)
    {
        return 0.82f + 0.18f * Mathf.Sin(t * Mathf.PI);
    }

    // kolo od vozu oprene o zastenu
    private void Kolo(bool obruc)
    {
        const int dilku = 18;
        const float r = 1.75f;
        Vector3 stred = new Vector3(-11.2f, 1.68f, -16.6f);
        Vector3 e1 = Vector3.forward;
        Vector3 e2 = new Vector3(0.3f, 0.954f, 0f); // nahore se opira o prkna
        Vector3 osa = new Vector3(-0.954f, 0.3f, 0f);

        for (int i = 0; i < dilku; i++)
        {
            float t0 = i * 2f * Mathf.PI / dilku, t1 = (i + 1) * 2f * Mathf.PI / dilku;
            Vector3 s0 = e1 * Mathf.Cos(t0) + e2 * Mathf.Sin(t0), s1 = e1 * Mathf.Cos(t1) + e2 * Mathf.Sin(t1);
            if (obruc)
                Prkno(stred + s0 * (r + 0.02f), stred + s1 * (r + 0.02f), osa, 0.24f, 0.05f, 0f);
            else
                Prkno(stred + s0 * (r - 0.13f), stred + s1 * (r - 0.13f), osa, 0.2f, 0.25f, 0f);
        }

        if (obruc)
        {
            Klada(stred + osa * 0.32f, stred + osa * 0.37f, 0.2f, 0.2f);
            return;
        }

        Klada(stred - osa * 0.25f, stred + osa * 0.33f, 0.28f, 0.22f);
        for (int i = 0; i < 9; i++)
        {
            float t = i * 2f * Mathf.PI / 9f + 0.2f;
            Vector3 s = e1 * Mathf.Cos(t) + e2 * Mathf.Sin(t);
            Klada(stred + s * 0.2f, stred + s * (r - 0.2f), 0.075f, 0.06f);
        }
    }

    // svisly retez, clanky jsou stridave otocene
    private void Retez(Vector3 nahore, float delka)
    {
        const float roztec = 0.24f;
        int clanku = Mathf.RoundToInt(delka / roztec);
        for (int i = 0; i < clanku; i++)
        {
            Vector3 stred = nahore + Vector3.down * (roztec * i);
            Vector3 bok = i % 2 == 0 ? Vector3.forward : Vector3.right;
            for (int k = 0; k < 8; k++)
            {
                float t0 = k * 2f * Mathf.PI / 8f, t1 = (k + 1) * 2f * Mathf.PI / 8f;
                Klada(stred + bok * (Mathf.Cos(t0) * 0.09f) + Vector3.up * (Mathf.Sin(t0) * 0.16f),
                    stred + bok * (Mathf.Cos(t1) * 0.09f) + Vector3.up * (Mathf.Sin(t1) * 0.16f), 0.028f, 0.028f);
            }
        }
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
