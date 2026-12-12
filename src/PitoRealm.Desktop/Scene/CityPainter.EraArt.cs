using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    internal const int EraArtCell = 34;

    // Every building has its own silhouette at native resolution. Lowercase l and e
    // mark light sources so power and structural damage can be rendered independently.
    private static readonly IReadOnlyDictionary<string, EraSprite> EraSprites =
        new Dictionary<string, EraSprite>(StringComparer.Ordinal)
        {
            // Nguyên thủy
            ["camp_shelter"] = new(
            [
                ".......#.#......",
                ".......###......",
                "......####......",
                "......#trw......",
                ".....#htrrw.....",
                ".....hthrrr.....",
                "....#htwdrrr....",
                "....hhtwdrrr....",
                "...hhhtdddrrr...",
                "..#hhtwdddrrr#..",
                "..hhhtdddddrrr..",
                ".#whtwdllddrar#.",
                ".swwtddllddrrrr.",
                "##sssddddddd####"
            ]),
            ["camp_hearth"] = new(
            [
                "........bb.....",
                ".........b.....",
                ".......t.bb....",
                ".........b.....",
                ".......ebb.....",
                ".......ebbb....",
                ".......ee.bt...",
                "......eel..e...",
                "....e.elleee...",
                "....eellllee...",
                "....eellllee...",
                "..####llll####.",
                "#btbbwweww#btb.",
                ".bbbbhhhhh#bbb#",
                "..###########.."
            ]),
            ["camp_watch"] = new(
            [
                "................",
                ".......#####....",
                ".......rrrrr#...",
                "....##rhhhhhr...",
                "...#rhhrrrrrr#..",
                "...rhrrrrrrrrr#.",
                "..#tttlltssttt#.",
                "...#wwllwssww##.",
                "....wwwwwwwww##.",
                "....#ww....we...",
                "...#ww.....ww...",
                "...#ww.....#ww..",
                "...#hw.....rrw..",
                "..##whh..rr.ww..",
                "..#ww..rr...ww..",
                ".##wwrr..hh.ww#.",
                ".##rr......hhww.",
                ".#ww.ttttttt.ww.",
                "##ww.......t.ww#",
                "ssss.......sssss"
            ]),
            ["camp_cave"] = new(
            [
                "...........#......",
                ".......###b##.....",
                ".....###wwwww##...",
                "...##bbwwhhhwbb#..",
                "...#bbbhhwwwhhb#..",
                "..##bhhwwwwbbbbb#.",
                "..#bhwwwwbbsbbbb#.",
                ".##whwwssssdsbbbb#",
                ".#aaawssdddddsbbb#",
                ".#awaasdddddddsbb#",
                ".#wwwsdlddddddsrr#",
                "#wwwwsdeddddddrbb#",
                "#wwwwsdedddlldsbb#",
                "#####sdddddddds###"
            ]),

            ["camp_woodpile"] = new(
            [
                "...#..............",
                "...#....#.........",
                "...#....#.........",
                "...#tttt#.........",
                "...#wwww#.........",
                "..t#wwww#..ttt....",
                ".#tttttt#.#www#...",
                "#hwwhwwh##hwww##..",
                "#wttwttw#twttww#..",
                "#twwtwwt#wtwwtw#..",
                "##sssssssssssssss#"
            ]),

            // Đồ đá
            ["stone_home"] = new(
            [
                "...........#.....",
                ".....#####wr#....",
                ".....#rrrrrrhh#..",
                "....#hhhhhhhhhh..",
                "...rhhhhhhrrrhhh.",
                ".#hhhrrrrrrrrrhr.",
                ".#whrrrrrrrrwwww#",
                ".ssssssttttsssss#",
                ".#wwswtddddtwsww#",
                "#wwwwwwddddwwwww#",
                "#ssssssdlldsssss#",
                "#wwswwwdlldwwwsw#",
                "#######dddd######"
            ]),
            ["stone_workshop"] = new(
            [
                "...................",
                "...........#.......",
                "........##hhhhh#...",
                "....###hhhhttthh...",
                "...hhhttttthhhtth..",
                "..httthhhhhhhhhhh..",
                ".hhhhhhh.....wwww..",
                "..#hwwww.....wwww#.",
                "..#wwwww.....wwww#.",
                ".##wwwww.....wwwww.",
                ".##wwttw....wwwlww#",
                ".#whhttw.aatwwwlww#",
                ".#whhhbbbaabbbweww#",
                "######brrbbbrr#####",
                "#######rr...rr#####"
            ]),
            ["stone_mammoth"] = new(
            [
                "..........................",
                "..........................",
                ".................#........",
                "................##b##.....",
                ".........########bbbb.....",
                ".......##bhhhhhhbbbbb#....",
                ".....###bhhhhhhhhrrbbb....",
                ".....#bhhhhhhhhhrrrdbb#...",
                ".....#bhhhhhhhhhrrrrbb#...",
                "....#bbhhhhhhhhhrrrrbb#...",
                "....#bbbbbbbhbbbbrrtbb#.t.",
                "r...###bbbbbbbbbbbbttttttr",
                "r...###bbbbbbbbbbb.bbbt.er",
                "r...r.#bbbbbbbbbb#.bb#...r",
                "hhllhh#bbb####bbb#.#b#hhhh",
                "r...r.#bb######bb#.#b#...r",
                "bbbbbb#bb##..##bb#..bb##bb",
                "r...r.#bb#....#bb#..####.r",
                "rsssss####....####..sssssr"
            ]),
            ["stone_store"] = new(
            [
                ".........#.....",
                "......###hw....",
                ".....##hhhhh#..",
                "...#wwhhhhhhw..",
                "..#whhhhhhhhh#.",
                "..#hhhhhhhhhw#.",
                ".#whhhhhhhhww#.",
                ".#hhhthhwwwwww.",
                ".#ssssssssssss#",
                ".#wwwwwwwwwwww#",
                ".#wwwbbbbbbwww#",
                ".#sssbdddddbss#",
                ".#wwwbdddddbww#",
                ".#wwwtdtttdwww#",
                ".#sllsdrrrdsss#",
                ".#wllwdtttdwww#",
                ".#wwwwdddddwww#",
                ".##rrrrrrrrrr##"
            ]),

            ["stone_woodcamp"] = new(
            [
                "........#...........",
                ".......rrr..........",
                "......rrrrr.........",
                ".....rrtttrr........",
                "....rrtttttrr.......",
                "...rrrrrrrrrrr......",
                "....#h#...#h#.......",
                "....#w#...#w#...tt..",
                "...##w#..l#w#..#hh#.",
                "..#ttt#.##tw#.##ww##",
                ".#hwwhw#hwwh##hwwww#",
                "##wttww#twttwwttwww#",
                "#ssssssssssssssssss#"
            ]),

            // Đồ đồng
            ["bronze_home"] = new(
            [
                ".....#####........",
                ".....#hhh#........",
                ".....#hhh#........",
                "..####hhh######...",
                ".#tttthhhttttt#...",
                "#wtttttttttttt#...",
                "#rrrrrrrrrrrrrr#..",
                "#wwwwwwwwwwwww####",
                "#wwllwwwwwaaatttt#",
                "#hhllddddhaaatttt#",
                "#wwwwddddwattttaa#",
                "#wwwwddddwattttaa#",
                "#wwwwddddwtbtaaea#",
                "#wwwwddddwtttaaaa#",
                "#####dddd#########"
            ]),
            ["bronze_foundry"] = new(
            [
                ".............####......",
                ".............wwww......",
                ".............wwww......",
                "............#wwww#.....",
                "............#rrrr#.....",
                "............#wwww#.....",
                "..........##wwwhw##....",
                "..........#wwhhhhwww#..",
                ".........#wwhhhhhhwww#.",
                "...#######wwhhhhhhwww#.",
                "..########whhhhhhhwwww#",
                ".#sssssssttrrrrrrrrrrr#",
                ".rrttttttswhhddddddwww#",
                ".#rreeeeeswhwdeeeedwww#",
                ".#rrrrrrsswwwdelledwww#",
                "##srrrrrsswwwdellelllw#",
                "##srsssssswwwdellelllw#",
                "##ssssssaswwwddddddwww#",
                "#########rrrrrrrrrrrrr#"
            ]),
            ["bronze_wall"] = new(
            [
                ".............#.............",
                "............###............",
                "............#w###..........",
                ".......######wt######......",
                ".......#wwwwwtatwwww#......",
                ".......#wwwwttaatwww#......",
                "...#####wwwttalattww####...",
                "...#whwwwwttaaaaatwwwhw#...",
                "...sshsssstabbbbbatsshss...",
                "...#whwwwtaaaaaaaaawwhw####",
                "####whwwttttttttttttwhwwww#",
                "#wwwwhwwttttttttttttwhwwww#",
                "#wwshsssssddddddddssshssww#",
                "#wwwhwwwwrrrrrrrrrrwwwhwww#",
                "#wwwhwwwwrrrrrrrrrrwwwhwww#",
                "#wwwhwwwwrrdddeedrrwwwhwww#",
                "#wwshslssrrdddeedrrssslsww#",
                "#wwwwwwwwrrddddddrrwwwhwww#",
                "#########dddddddddd########"
            ]),
            ["bronze_hall"] = new(
            [
                ".......................",
                "........########.......",
                "........##rrrrr#.......",
                ".....####rrttttr####...",
                "..######rrtrrrrtrrrr#..",
                ".##rttttttrrrrrrttttr#.",
                ".#ttrrrrrrrrrrrrrrrrt##",
                "#rrhhhhhhhhhhhhhhhhhhr.",
                "..#hhhhhhhhhhhhhhhhhh#.",
                "..#ahhdddhhdddhhdddhh#.",
                "..#ahhdddhhlldhhdddhh#.",
                "..#ahhdddhhlldhhdddhh#.",
                "..#ahhdddhhlldhhdddhh#.",
                "..#ahhdedhhdddhhdedhh#.",
                "..#ahhdddhhdddhhdddhh#.",
                "..tttttttttttttttttttt.",
                ".###ttttttttttttttt###.",
                ".wwwwwwwwwwwwwwwwwwwww#",
                "#wwwwwwwwwwwwwwwwwwwww#"
            ]),

            ["bronze_charcoal_kiln"] = new(
            [
                "..........bb........",
                "...........bbb......",
                ".........hhhhh......",
                ".........rrrrr......",
                ".......#rrrrrr#.....",
                ".....#rrtttttrrr#...",
                "....#rrtttrtttrrr#..",
                "...#rrtttrrrrrtrrr#.",
                "...#trr#ddddd#rrtr#.",
                "..#www#deeleed#www#.",
                ".#swww#dlleeld#www#.",
                "##swww#sssssss#www##",
                "#ssssssssssssssssss#"
            ]),

            // Trung cổ
            ["medieval_home"] = new(
            [
                ".........#.......",
                ".......#rr#......",
                "......#aaaa#.....",
                ".....#aaaaaa#....",
                ".....aaahraaa....",
                "....aaahssraa#...",
                "...#aahhsshraa#..",
                "..#aahhhsshhaaa#.",
                ".#aahhhlllhhhaaa.",
                "#aahhhslllshhhar#",
                "#rahhshlllhshhrr#",
                "###hshhhsshhss##.",
                "..hshhhhsshhhhs#.",
                ".ttttttttttttttt.",
                ".ttttttttttttttt.",
                "..#lllwddddweew#.",
                "..#lllwddddweew#.",
                ".##lllwddddweew#.",
                ".##wwwwddddwwww#.",
                ".##ssssssssssss#.",
                ".######dddd#####."
            ]),
            ["medieval_mill"] = new(
            [
                ".........#............",
                ".......#rr#...........",
                "......#rarr#..........",
                ".....#raraar#.........",
                "....#aarrrrar##.......",
                "...rarrrrrrraar#......",
                "..rarrrrrrrrr#####....",
                ".rarrrrrrrrr#sswss#...",
                "rrrrrrrrrrr#ssrwrss#..",
                "rrrrrrrrrr#swrrwrrws#.",
                "#hhhhhhhh#ssrwdwdwrss#",
                "#hssdddds#srrdtttdrrs#",
                "#hhhdlldh#ttttttttttt#",
                "#hhhdlldh#srrdtttdrrs#",
                "#hhhddddh#ssrwdwdwrss#",
                "#hhrrrrhhh#swrrwrrws#.",
                "#hhrrrrhhhh#ssrwrss#..",
                "#hhrrrrhhhhhesswss#...",
                "########bbbbbbbbbbbbbb"
            ]),
            ["medieval_keep"] = new(
            [
                "...................#aaaaa#.",
                "...................#aaaaa#.",
                "..................##aaa###.",
                "..................####.....",
                "................######..###",
                "................#hh###..hh#",
                "...............##hh###..hh#",
                "...............##hh#hh##hh#",
                ".####.####.....#whhwhhwwhh#",
                ".####.####.....#wwwwhhwwww#",
                "##hh##hh##.....#wwwwwwwwww#",
                "##hh##hh##.....#whhhhhhhhh#",
                "#whhwwhhw#.....#wwwwwwwwww#",
                "#wwwwwwww#.....#wwwwllwwww#",
                "#ssssssss#######wwwwllwwww#",
                "#wwwllwww#######wwwwllwwww#",
                "#wwwllwssssssssswwwwllwwww#",
                "#wwwllwssssssssswwwwwwwwww#",
                "#wwwllwssssssssswsssssssss#",
                "#wwwwwwssshhhhhswwwwwwwwww#",
                "#hhhhhhhhhdddddhhwaaaaaaaw#",
                "#wwwwwwhsdddddddwhawwwwwaw#",
                "#wwwwwwhdddddddddhawewwwaw#",
                "#wwwwwwhdddddddddhaawwwaaw#",
                "#wwlwwwsdddddddddwwwaaawww#",
                "#wwwwwwsdddddddddwwwwwwwww#",
                "########ddddddddd##########"
            ]),
            ["medieval_hall"] = new(
            [
                "..........###.........",
                ".........#rrr#........",
                "........#raaar#.......",
                "........#arrra#.......",
                ".......#rarrrar#......",
                "......#rarrhrrar#.....",
                ".....##rarhhhrra##....",
                ".....#rarhhlhhrra#....",
                ".....rarrhllhhrrar....",
                ".....rarhhlhlhhrra....",
                "...#rarhhhhlhhhhrrr#..",
                "..##rrrhhhhdhhhhrrr##.",
                ".##rrrrhhhdddhhhrrrr#.",
                "#wwwwwwhhhdddhhhwwwww#",
                "#wwllwwahdddddhawllww#",
                "#wwllwwahdddddhawllww#",
                "#wwllwwahdeeddhawllww#",
                "#wwllwwahdeeddhawllww#",
                "#wwwwwwahdeeddhawwwww#",
                "#wwwwwwhhdddddhhwwwww#",
                "#wwwwwwhhdddddhhwwwww#",
                "#ssssssssssssssssssss#"
            ]),

            ["medieval_oil_press"] = new(
            [
                ".........#............",
                "........rrr...........",
                "......rrrtrrr.........",
                ".....rrrtttrrr........",
                "...rrrrtttttrrrr......",
                "..rrrrrrrrrrrrrrr.....",
                "...#wwtstlstsww#......",
                "...#whw#eee#hww#..tt..",
                "...#wsddsssdwst#.#ww#.",
                "..##wsdwwttdwst##trr##",
                ".#ttwsdwwstdwst#twwww#",
                "#twwtwdssstdwst#rwwrr#",
                "#sssstsssssdssssssss##"
            ]),

            // Công nghiệp
            ["industrial_row"] = new(
            [
                "...........................",
                "...........................",
                "...........................",
                "...........................",
                "...........................",
                ".###...###.................",
                ".#w#...#w#...#...###...###.",
                ".#w##..#w#..#t#..#w#..##w#.",
                ".#w#tt##w#.ttrt###w##tt#w#.",
                ".#ttrrtt##trrrrtt##ttrrtt#.",
                "#trrrrrrttrrrrrrrttrrrrrrt#",
                "rrrrrrrrrsrrrrrrrsrrrrrrrrr",
                "#wlslwwwwslslwwwwslslwwwww#",
                "#wlslwwwwslslwwwwslslwwwww#",
                "#wlslwdddslslwdddslslwdddw#",
                "#wwwwwdddswwwwdddswwwwdddw#",
                "#wwwwwdedswwwwdedswwwwdedw#",
                "#wwwwwdddswwwwdddswwwwdddw#",
                "hhhhhhhhhhhhhhhhhhhhhhhhhhh"
            ]),
            ["industrial_plant"] = new(
            [
                ".......................bbb....",
                ".........................bbb..",
                "......................rhhhhhhr",
                "......................rrrrrrrr",
                "......................rrrrrrrr",
                "......................#swwwss#",
                "......................#swwwss#",
                "......................#swwwss#",
                "......................#tttttt#",
                "......................#swwwss#",
                ".....#......#......#..#swwwss#",
                "....#t#....#t#....#t#.#swwwss#",
                "...ttrt...ttrt#...trt##aaaaaa#",
                ".#trrrrt.trrrrtt.trrrttswwwss#",
                "#trrrrrrtrrrrrrrtrrrrrrswwwss#",
                "#rrrrrrrrrrrrrrrrrrrrrrswwwss#",
                "#rrrrrrrrrrrrrrrrrrrrrrswwwss#",
                "#wwddddwwddddwwddddwwwwswwwss#",
                "#wwdlldwwdlldwwdlldwwwwswwwss#",
                "#wwdlldwwdlldwwdlldwwwwswwwss#",
                "#wwdledwwdledwwdledwwwwswwwss#",
                "#wwddddwwddddwwdddddddwswwwss#",
                "#wwwwwwwwwwwwwwwwwddddwswwwss#",
                "#wwwwwwwwwwwwwwwwwdeedwswwwss#",
                "#wwwwwwwwwwwwwwwwwdeedwswwwss#",
                "#hhhhhhhhhhhhhhhhhhhhhhhhhhhh#",
                "##sssssssssssssssssssssssssss#"
            ]),
            ["industrial_barracks"] = new(
            [
                ".........................###.",
                "......................aaaat#.",
                "......................aaaat#.",
                "......................eeeat#.",
                "........................#tt#.",
                "........................#tt#.",
                "........................#tt#.",
                ".....#############......#tt#.",
                ".....#rrrrrrrrrrrr#....##tt#.",
                ".....#rbbbbbbbbbrr#....#t#t#.",
                "..###hhbbbbbbbbbhhhh####t#t#.",
                "..####rrrrrrrrrrrr#hwwwwtw##.",
                ".#hhhhhhhhhhhhhhhhhhwwwwwww##",
                ".#wssswwssswwssswwssswwwwwww#",
                "#wwdldwwdldwwdldwwdldweeeeww#",
                "#wwdldwwdldwwdldwwdldweeeeww#",
                "#wwdddwwdddwwdddwwdddwwwwwww#",
                "#wwdddwwdddwwdddwwdddwwwwwww#",
                "#wwdddwwdddwwdddwwdddwwwwwww#",
                "#wwwwwwwwwwwwwwwwwwwwwwwwwww#",
                "hhhhhhhhhhhhhhhhhhhhhhhhhhhhh"
            ]),
            ["industrial_shelter"] = new(
            [
                ".................",
                "..........s......",
                "..........tt.....",
                "..........tt.....",
                "......####tt##...",
                ".....#hhhhhhbb#..",
                ".....hhhhhhhhb#..",
                "....#hhtlltshbb#.",
                ".#bbhhsssssshhb#.",
                ".#bhhssddddeshhb.",
                ".bbhrrsddddsrrhb#",
                "#brrhssddddsshrr#",
                "#ssssssddddsshh##"
            ]),

            // Hiện đại
            ["modern_tower"] = new(
            [
                "..............l........",
                "..........#######......",
                "..........#hhhhh#......",
                "..........#hhhhh#......",
                "..........#hhhhh#####..",
                ".......####hhhhhaaaa#..",
                ".......#ttttttttsaaa#..",
                ".......#wwswwwwwsaaa#..",
                ".......#wwsllllwsaaa#..",
                "...#####wwswwwwwsaaa#..",
                "...#hhhhhwswwwwwsaaa#..",
                "...#rrrrwwseeeewsaaa#..",
                "...#reeewwswwwwwsaaa#..",
                "...#rrrrwwswwwwwsaaa#..",
                "...#rrrrwwsllllwsaaa#..",
                "...#reeewwswwwwwsaaa#..",
                "...#rrrrwwswwwwwsaaa#..",
                "...#rrrrwwseeeewsaaa###",
                "...#reeewwswwwwwsaaa###",
                "...#rrrrwwswwwwwsaabbb#",
                "...#rrrrwwsllllwsaabbb#",
                "...#reeewwswwwwwsaabbb#",
                "...#rrrrwwswwwwwsaabbb#",
                ".###rrrrwwseeeewsaabbb#",
                ".#wwwwwwwwwwwwwwwwwwww#",
                ".#wwwwwwwwwwwwdllldwww#",
                ".#wwwwwwwwwwwwdddddwww#",
                ".#wwwwwwwwwwwwdddddwww#",
                ".#sssssssssssssssssssss"
            ]),
            ["modern_grid"] = new(
            [
                ".....................lh....",
                "....................#wsh#..",
                "....................#rrr#..",
                "....................#wsh#..",
                "....................#wsh#..",
                "....................#wsh#..",
                "....................#rrr#..",
                "....................#wsh#..",
                "....................#wsh#..",
                "...................#rrr###.",
                "..#tttt#......#############",
                ".#twwass#....#trrrrrrrrrrr#",
                ".#wwasss#tttt#rrrrrrrrrrrr#",
                ".#wwass#twwass#llwwswllwww#",
                ".#ttttt#wwasss#llwwswllwww#",
                ".#wwass#wwasss#llwwswllwww#",
                ".#wwass#tttttt#wwwwdddwsss#",
                ".#wwass#wwasss#wwwwdddwsss#",
                ".#sssss#wwasss#wwwwdddwsss#",
                "..######wwasss#ssssdssssss#",
                ".......#ssssss##ssssssssss#",
                "rrrrrrrrrrrrrrrrrrrrrrrrrrr"
            ]),
            ["modern_police"] = new(
            [
                "..................",
                ".....######.......",
                ".....#hhhh#.......",
                ".....#llbb#.......",
                ".....#hhhh#.......",
                "..####aaaa#.......",
                ".#####aata#####...",
                ".tttttaaaatttt#...",
                "#aaaaaaaaaaaaa#...",
                "#wwwwwhhhhwwww####",
                "#wbbbbwwwwwwrrrrr#",
                "#wbeebwwwwwwrrrrl#",
                "#wbeebwwwwwwrdddr#",
                "#wbbbbwdlldwrdddr#",
                "#wwwwwwdlldwrdddr#",
                "#wwwwwwddddwrdddr#",
                "sssssssdddd#######"
            ]),
            ["modern_command"] = new(
            [
                ".....................e....",
                ".....................rr...",
                ".....................rr...",
                "#hh......ll........tttttt.",
                "#hh.....sll..........rr...",
                ".#hh...sss...........rr...",
                ".#hh..sss............rr...",
                ".#hhh.ss.............rr...",
                ".##hhsss.............rr...",
                "..##sss..............rr...",
                "...#hsh..............rr...",
                "...##hhh.....h.......rr...",
                "....##########.......rr...",
                ".......#rrrrrr########r...",
                "....####rrrrrrr######r#...",
                "...#rrrhhhhhhhhrrrrhhhrr#.",
                ".##rhhhrrrrrrrrhhhhrrrhh#.",
                "#rhhrrweeeeewwwllllrrrrrr#",
                "#rrrrrweeeeedddllllrrrrrr#",
                "#rrrrrwwwwwwdddwwwwrrlrrr#",
                "#rrrrrwwwwwwdddwwwwrrrrrr#",
                "#ssssssssssssssssssssssss#",
                "############ddd###########"
            ]),
            ["modern_shelter"] = new(
            [
                "....................",
                "....................",
                "....###########.....",
                "....#hhhhhhhhhh#....",
                "...#rrrrrrrrrrr#....",
                "...#rttrttrttrtt#...",
                "...hrrrrrrrrrrrh#...",
                "###hhhhhhhhhhhhhh###",
                "#wblllbbbbbbbblllbh#",
                "#wbbbbbbbbbbbbbbbbw#",
                "#wwwwwwwalaawwwwwww#",
                "#wwddddwlllawddddww#",
                "#wwddddwalaawddddww#",
                "#wwddddwalaawddddww#",
                "#ssssssssssssssssss#"
            ]),

            // Tương lai
            ["future_arcology"] = new(
            [
                ".............l............",
                "...........######.........",
                "...........#hhhh#.........",
                "...........#hhhh#.........",
                "........####llhh#.........",
                "........#wwwllwwwwww#.....",
                "........#wwwllwwwwww#.....",
                "........#wwwllwwwwww#.....",
                ".......#aaeeaeeaeeaaa.....",
                ".....###aaaaaaaaaaaaa.....",
                ".....#wwwwwbbbbbbbwwwww...",
                ".....#wwwwwbbbbbbbwwwww#..",
                ".....#wwwwwwwwwwwwwwwww#..",
                ".....aaeeaeeaeeaeeaeeaaa..",
                "....#aaaaaaaaaaaaaaaaaaa..",
                "..#wwwwwbbbbbbbbbbwwwwww..",
                "..#wwwwwbbbbbbbbbbwwwwww..",
                "..#wwwwwwwwwwwwwwwwwwwww..",
                "..aaeeaeeaeeaeeaeeaeeaeea.",
                "..aaaaaaaaaaaaaaaaaaaaaaa#",
                "..#wwwbbbbbbbbbbbwwwwwww##",
                ".rrrrrbbbbbbbbbbbrrrrrrrr#",
                "#rrrrrrrrrrrrrrrrrrrrrrrr#",
                "#aaeeaeeaeeaeeaeeaeeaeeaa#",
                "#aaaaaaaaaaaaaaaaaaaaaaaa#",
                "#rrrrrrrrrdllllldrrrrrrrr#",
                "#rrrrrrrrrdddddddrrrrrrrr#",
                "#ttttttttrdddddddrrrrrrrr#",
                "##########ddddddd#########"
            ]),
            ["future_reactor"] = new(
            [
                "..........#######..........",
                "........#lrrrrrrr##........",
                ".......#llltttttrrr#.......",
                "......lllltaaaaattrr#......",
                ".....llltaaaaaaaaattr#.....",
                "....#lltaaa#####aaattr#....",
                "...#rlltaa#.....#aattrr#...",
                "...#rllaa#...e...#aattr#...",
                "...#llta#....e....#attr#...",
                "..#rlla##...ttt...##attr#..",
                "..#rlla#...tlllt...#attr#..",
                "..#rtta#...tlllt...#attr#..",
                "..#rtta#...tlllt...#attr#..",
                "..#rtta#....ttt....#atll#..",
                "..#rttt##....e....##ttlr#..",
                "...#rtta#....e....#atll##..",
                "...#rttta#...e...#atllr##..",
                "...#rrttaa#.....#aalllr##..",
                "...#wwtttaa#####allllww##..",
                "...#wwrttttaaaaallltrww##..",
                "...#ww#rrttttttttlrr#ww##..",
                "...######################..",
                "..########dllllld########..",
                "#wweeeeeewdddddddweeeeeeww#",
                "#wwwwwwwwwdddddddwwwwwwwww#",
                "###########################"
            ]),
            ["future_hangar"] = new(
            [
                "..............................",
                "..............................",
                "...............#####..........",
                "..............#ttttt#.........",
                "........tttttttwwwwwttttt#....",
                "........#######wlllw######....",
                "........#######wwwww######....",
                "............e.#######.e.......",
                "...............#####......ll..",
                "..........................aa..",
                "....#############.........aa..",
                "...#ttttttttttttt#........aa..",
                "..#tttttttttttttttt#######aa..",
                ".ttttrrrrrrrreeeeeeetttttttt#.",
                "tttrrrrrrrreerrrrrrreeeeeeeee#",
                "#eeeeeeeeeerrrrrrrrrrrrrrrrrr#",
                "#rrrrsssssssssssssrrrrrrrrrrr#",
                "#rrrrsdddddddddddsrrrrrrrrrrr#",
                "#rrrrsddbllllbdddsrrrrrrrrrrr#",
                "#rrrrsddbbbbbbdddsrrrrrrrrrrr#",
                "#rrrrsdddddddddddsrlllllllllr#",
                "##############################"
            ]),
            ["future_dome"] = new(
            [
                ".............#..............",
                "...........##w#####.........",
                "........###wwllwwww##.......",
                ".......##wwlltblllww##......",
                "......##wblbtbtbbbllww##....",
                ".....##wllbbtbbtbbbblww##...",
                "....##wlbbbtbbbbtbbbbllw#...",
                "...##tlbbbtbbbbbbtbbbbbl##..",
                "...#wltbbtabbbbbbbtbbbbbl##.",
                "..##lbbtbtabbbbbbbbtttbblw#.",
                "..#lbbbttabbbbbbbbbbbbtttl#.",
                ".#lwtttbbabbbbbbbbbbbabbtlw#",
                ".#ttbbaaabtbb#bbbbbbbbatbwl#",
                ".#wbaabbbbtb#ll##tbbbbbabbw#",
                ".wwwwwwwww#ll##ll#ttwwtwwbw#",
                "#sseeeesss#l#####l#sseeeess#",
                "#sshhhhhhh#l#####l#hhhhhhss#",
                "###hhhhhhh#########hhhhhh###"
            ]),
            ["future_spire"] = new(
            [
                ".................#.............",
                "...............##ll............",
                "...............#rll............",
                "..............##rll............",
                "..............#rrll............",
                "..............#rrll............",
                "..............#rrll............",
                ".............#rrwll............",
                ".............#rrwll#...........",
                ".............#rrwlr#...........",
                "............#rrrllrr...........",
                "............#rrrllrr#..........",
                ".............#rrllrrr..........",
                "............a#rrllrrr#.........",
                "...........aa.#wllrr#..........",
                "...........aa.#wllr#...........",
                "..........aaa.#wllr#...........",
                ".........aeaa.rwwr#.......a....",
                "a......aaeeea.rwwr#......aaaaaa",
                ".eaaaaaaeeeaa#rwww#aaaaaaaaaea.",
                ".eeeaaaeeeaa.#wwww#aaaaaaaeee..",
                "..aeeeeeaa...rwwwwr#eeeeeeea...",
                "...aaeaaa....rwwwwr#eeeeeaa....",
                "....aaaa....#wwwwww#...a.......",
                "............rwwhhhwr#..........",
                ".......#####whddddhhh#####.....",
                "......#####hhwdlldwwwhh####....",
                "....##rrrrrrrrdlldrrrwrrrr##...",
                "...#####tttttttttttttttt#####.."
            ]),
        };

    private sealed record EraSprite(string[] Rows)
    {
        public int Width => Rows[0].Length;
        public int Height => Rows.Length;

        public void Paint(PixelCanvas canvas, Era era, bool powered)
        {
            EraMaterial material = EraMaterials[(int)era];
            int top = WorldArtFloor - Height + 1;
            for (int y = 0; y < Rows.Length; y++)
            {
                string row = Rows[y];
                for (int x = 0; x < row.Length; x++)
                {
                    uint pixel = material.Color(row[x], powered);
                    if (pixel != 0)
                        canvas.Set(x, top + y, pixel);
                }
            }
        }
    }

    private static readonly EraMaterial[] EraMaterials =
    [
        new(0xFF2D2326, 0xFF50352D, 0xFFAC6D4F, 0xFFDC9C68, 0xFF77503E, 0xFFEAC38B, 0xFFB9534E, 0xFF8C725E, 0xFFFFE4A6, 0xFFFF9A57),
        new(0xFF263233, 0xFF485751, 0xFF879383, 0xFFB8C1A5, 0xFF687E6D, 0xFFD6DBB7, 0xFF557F83, 0xFFAA8F76, 0xFFFFF0B3, 0xFFE9B673),
        new(0xFF382829, 0xFF754A3D, 0xFFD19664, 0xFFF0BE83, 0xFFAA674A, 0xFFF4CE9A, 0xFFAA5343, 0xFF528E85, 0xFFFFE18F, 0xFFFF9864),
        new(0xFF2D2830, 0xFF67463B, 0xFFB59572, 0xFFEED6A6, 0xFF743F46, 0xFFD6B787, 0xFFB95D56, 0xFF6DA4AE, 0xFFFFD884, 0xFFFFA66B),
        new(0xFF302630, 0xFF70434A, 0xFFAA6864, 0xFFD1A28D, 0xFF543943, 0xFF9DA8A5, 0xFFC87362, 0xFF738288, 0xFFFFCF7A, 0xFFF9A16D),
        new(0xFF202A3C, 0xFF3C5268, 0xFF7297B2, 0xFFB1CAD7, 0xFF475F78, 0xFFC8E1ED, 0xFF3E759A, 0xFF589F9E, 0xFFE1F7EB, 0xFF8BD7FB),
        new(0xFF212841, 0xFF384668, 0xFF75A3BA, 0xFFC8E4E8, 0xFF595688, 0xFFAAA5DF, 0xFF4C9997, 0xFF477181, 0xFF9FFFE1, 0xFFC4AAFF)
    ];

    private readonly record struct EraMaterial(uint Outline, uint Shadow, uint Wall, uint Highlight, uint Roof,
        uint Trim, uint Accent, uint Secondary, uint Light, uint SecondaryLight)
    {
        public uint Color(char pixel, bool powered) => pixel switch
        {
            '#' => Outline,
            's' => Shadow,
            'w' => Wall,
            'h' => Highlight,
            'r' => Roof,
            't' => Trim,
            'a' => Accent,
            'b' => Secondary,
            'd' => Rgba.Shade(Outline, 0.82),
            'l' => powered ? Light : Shadow,
            'e' => powered ? SecondaryLight : Outline,
            _ => 0
        };
    }
}
