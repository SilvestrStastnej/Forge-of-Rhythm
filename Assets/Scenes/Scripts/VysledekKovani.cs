// Vysledek jednoho kovani. Zije jen behem hry, neuklada se do assetu Song.
public class VysledekKovani
{
    public string songId;
    public int score;
    public int pocetNot;

    // 100 bodu za notu = 100 %
    public float Acuracy => pocetNot > 0 ? (float)score / pocetNot : 0f;

    // Kolik zlataku zakaznik zaplati za predmet s danou beznou cenou (GDD 5.5).
    // Porovnava cela cisla, aby presnost na hranici pasma nezkazilo zaokrouhleni.
    public int Platba(int cena)
    {
        if (score <= 50 * pocetNot) return 0;
        if (score <= 80 * pocetNot) return cena;
        if (score < 100 * pocetNot) return cena * 3 / 2;
        return cena * 2;
    }

    public VysledekKovani(string songId, int pocetNot)
    {
        this.songId = songId;
        this.pocetNot = pocetNot;
    }
}
