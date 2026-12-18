// Vysledek jednoho kovani. Zije jen behem hry, neuklada se do assetu Song.
public class VysledekKovani
{
    public string songId;
    public int score;
    public int pocetNot;

    // 100 bodu za notu = 100 %
    public float Acuracy => pocetNot > 0 ? (float)score / pocetNot : 0f;

    public VysledekKovani(string songId, int pocetNot)
    {
        this.songId = songId;
        this.pocetNot = pocetNot;
    }
}
