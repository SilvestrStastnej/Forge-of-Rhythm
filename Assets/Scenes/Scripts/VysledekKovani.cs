// Jak je zakaznik spokojeny s predmetem (GDD 5.5). Zadna = nic nedostal, hrac ho odmitl.
public enum Nalada
{
    Zadna,
    Nastvany,   // 50 % a min
    Spokojeny,  // do 80 %
    Nadseny,    // pod 100 %
    Uneseny     // presne 100 %
}

// Vysledek jednoho kovani. Zije jen behem hry, neuklada se do assetu Song.
public class VysledekKovani
{
    public string songId;
    public int score;
    public int pocetNot;

    // 100 bodu za notu = 100 %
    public float Acuracy => pocetNot > 0 ? (float)score / pocetNot : 0f;

    // Pasma presnosti. Porovnava cela cisla, aby presnost na hranici pasma nezkazilo zaokrouhleni.
    public Nalada Nalada
    {
        get
        {
            if (score <= 50 * pocetNot) return Nalada.Nastvany;
            if (score <= 80 * pocetNot) return Nalada.Spokojeny;
            if (score < 100 * pocetNot) return Nalada.Nadseny;
            return Nalada.Uneseny;
        }
    }

    // Kolik zlataku zakaznik zaplati za predmet s danou beznou cenou (GDD 5.5).
    public int Platba(int cena)
    {
        switch (Nalada)
        {
            case Nalada.Spokojeny: return cena;
            case Nalada.Nadseny: return cena * 3 / 2;
            case Nalada.Uneseny: return cena * 2;
            default: return 0;
        }
    }

    public VysledekKovani(string songId, int pocetNot)
    {
        this.songId = songId;
        this.pocetNot = pocetNot;
    }
}
