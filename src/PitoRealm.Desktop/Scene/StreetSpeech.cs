using static PitoRealm.Desktop.Scene.StreetLife;

namespace PitoRealm.Desktop.Scene;

internal static class StreetSpeech
{
    internal const uint Paper = 0xFFFFFFFF;
    private const uint Edge = 0xFF20283B;
    private static readonly Dictionary<Icon, string[]> Symbols = new()
    {
        [Icon.Heart] = [
            ".rr...rr.","rpprrrrrr","rprrrrrrr",".rrrrrrr.","..rdddr..","...ddd...","....d...."],
        [Icon.Apple] = [
            "....kgg..","....kg...",".rrr.rrr.","rpprrrrrr","rprrrrrrr",".rrrrrrd.","..dd.dd.."],
        [Icon.Idea] = [
            "...kkk...","..kyyyk..","..kyoyk..","..kyyyk..","...kok...","...kkk...","....k...."],
        [Icon.Music] = [
            "...bbbbk.","...bkkbk.","...b..b..","...b..b..",".bbb.bb..","bbbk.bb..","kbk......"],
        [Icon.Sun] = [
            "o...o...o","...yyy...","..yyooy..","o.yoooy.o","..yyooy..","...yyy...","o...o...o"],
        [Icon.Moon] = [
            "...bb....","..bb...o.",".bb......",".bb......",".bbb.....","..bbbbbb.","...bbbb.."],
        [Icon.Star] = [
            "....o....","...oyo...","oooyyyooo",".oyyyyyo.","..oyyyo..","..oy.yr..",".oo...oo."],
        [Icon.Cat] = [
            ".k.....k.",".ko...ok.",".koooook.",".okoooko.","ooookoooo",".pooooop.","..ooooo.."],
        [Icon.Fish] = [
            "...bbb...","..bcccb.b",".bckccbbb","bcccccbbb",".bbbbbb.b","...bb....","........."],
        [Icon.Coffee] = [
            "...s.s...","..s.s....","rrrrrrr..","rppprr.rr","rppprrrrr",".rrrrr...","kkkkkkkk."],
        [Icon.Smile] = [
            "..ooooo..",".oyyyyyo.","oykyyykyo","oyyyyyyyo","oykyyykyo",".oykkkyo.","..ooooo.."],
        [Icon.Seedling] = [
            ".....gggg","gggg.ggg.","ggggggg..",".gggg....","....g....","....g....","..ooooo.."],
        [Icon.Rain] = [
            "...bbb...","..bcccb..",".bcccccb.","bcccccccb",".........","..b.b.b..",".b.b.b..."],
        [Icon.Umbrella] = [
            "....k....","..rrrrr..",".rprrprr.","rrrrrrrrr","....k....","..k.k....","...k....."],
        [Icon.Fire] = [
            "....r....","...rrr...","...ror.r.","..roorrr.",".rooyoor.",".royyyor.","..rooor.."],
        [Icon.Clock] = [
            "..kkkkk..",".k..b..k.","k...b...k","k...bbb.k","k.......k",".k.....k.","..kkkkk.."],
        [Icon.Planet] = [
            "...bbb...","..bbccb.o",".bcccbbo.","bbcccoo..",".boooob..","oo.bbb...","...bb...."],
        [Icon.Rocket] = [
            "......rrr","....bbccr","..bbbkccr",".rrbbbbb.","...bbbb..",".o..rr...","o.o.r...."],
        [Icon.Bread] = [
            ".....ooo.","...ooyoyo","..oyoyyyo",".oyyoyyo.","oyoyyoo..","oyyoo....",".oo......"],
        [Icon.Bell] = [
            "....k....","...ooo...","..oyyyo..","..oyyyo..",".oyyyyyo.","ooooooooo","....k...."],
        [Icon.Flower] = [
            "...rrr...","..rrrrr..","..ryyyr..","...rrr...","gg..g..gg",".ggggggg.","....g...."]
    };

    private static uint Pigment(char c) => c switch
    {
        'r' => 0xFFF25555,
        'd' => 0xFFC33852,
        'p' => 0xFFFFB8B3,
        'o' => 0xFFDB731C,
        'y' => 0xFFFFD455,
        'b' => 0xFF356FBC,
        'c' => 0xFF67C6EC,
        'g' => 0xFF329667,
        'k' => Edge,
        's' => 0xFF6B7A90,
        _ => throw new ArgumentOutOfRangeException(nameof(c))
    };

    internal static void Draw(PixelCanvas canvas, int x, Icon icon, int age, bool thought)
    {
        int cx = Math.Clamp(x, 8, canvas.Width - 9);
        int y = (thought ? 6 : 8) + (age == 0 ? 1 : age < 3 ? -1 : 0);
        void Block(int px, int py, int w, int h, uint ink)
        {
            canvas.Fill(px + 2, py, w - 4, h, ink);
            canvas.Fill(px + 1, py + 1, w - 2, h - 2, ink);
            canvas.Fill(px, py + 2, w, h - 4, ink);
        }
        Block(cx - 7, y, 15, 11, Edge);
        Block(cx - 6, y + 1, 13, 9, Paper);
        if (thought)
        {
            canvas.Fill(cx + 1, y + 11, 4, 4, Edge);
            canvas.Fill(cx + 2, y + 12, 2, 2, Paper);
            canvas.Set(x, y + 15, Paper);
        }
        else
        {
            canvas.Fill(cx - 2, y + 10, 5, 1, Edge);
            canvas.Fill(cx - 1, y + 10, 3, 1, Paper);
            canvas.Fill(cx - 1, y + 11, 3, 1, Edge);
            canvas.Set(cx, y + 11, Paper);
            canvas.Set(cx, y + 12, Edge);
        }
        var rows = Symbols[icon];
        for (int j = 0; j < 7; j++)
            for (int i = 0; i < 9; i++)
                if (rows[j][i] != '.') canvas.Set(cx - 4 + i, y + 2 + j, Pigment(rows[j][i]));
    }
}
