public class Drevo : Character
{
    // Obycejna klidna chuze.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 5,
        DelkaKroku = 0.42f,
        Vyska = 0.35f,
        Naklon = 3f,
        Stlaceni = 0.012f,
        Chodidla = 3.69f
    };
}
