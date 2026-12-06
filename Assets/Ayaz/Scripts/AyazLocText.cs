using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AyazAta
{
    public static class AyazLoc
    {
        public const string StartHint = "ALMATY - KARAGANDA - ASTANA\nIN EVERY CITY: COLLECT THE GIFTS AND REACH THE SHANYRAK BEFORE 00:00\n\nA/D - RUN    SPACE - JUMP\nE - BUILD SNOW BLOCK (MELTS!)    X - ROLL SNOWBALL    ESC - PAUSE\nRUN ON SNOW TO GET MORE SNOW.  ICE IS SLIPPERY!";

        const string PrefKey = "ayaz_lang";
        static int lang = -1;

        public static event Action Changed;

        public static int Lang
        {
            get
            {
                if (lang < 0) lang = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 1), 0, 2);
                return lang;
            }
            set
            {
                lang = Mathf.Clamp(value, 0, 2);
                PlayerPrefs.SetInt(PrefKey, lang);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static string T(string en)
        {
            if (string.IsNullOrEmpty(en))
                return en;
            if (Lang == 0)
                return english.TryGetValue(en, out var e) ? e : en;
            return table.TryGetValue(en, out var tr) ? tr[Lang - 1] : en;
        }

        static readonly Dictionary<string, string> english = new Dictionary<string, string>
        {
            { "AYAZ ATA", "THE NUTCRACKER" },
            { "SAVE THE NEW YEAR", "SAVE THE NEW YEAR NIGHT FROM THE RAT KING" },
            { "ZHALMAUYZ KEMPIR STOLE THE HOLIDAY!", "THE RAT KING STOLE THE HOLIDAY!" },
            { "NEW YEAR SQUARE: ZHALMAUYZ KEMPIR STOLE THE HOLIDAY!", "NEW YEAR SQUARE: THE RAT KING STOLE THE HOLIDAY!" },
            { "X - SNOWBALL HURTS HER.  JUMP ON HER HEAD.  HIDE BEHIND SNOW BLOCKS!", "X - SNOWBALL HURTS HIM.  JUMP ON HIS CROWN.  HIDE BEHIND SNOW BLOCKS!" },
            { "DEFEAT ZHALMAUYZ KEMPIR FIRST!", "DEFEAT THE RAT KING FIRST!" },
            { "KEMPIR DEFEATED!  ", "RAT KING DEFEATED!  " },
            { "KEMPIR ", "RAT KING " },
            { "HAPPY NEW YEAR!\nAYAZ ATA SAVED NEW YEAR IN ALL CITIES", "HAPPY NEW YEAR!\nTHE NUTCRACKER SAVED NEW YEAR IN ALL CITIES" },
            { "ZHALMAUYZ KEMPIR IS DEFEATED! RUN TO THE SHANYRAK!", "THE RAT KING IS DEFEATED! RUN TO THE SHANYRAK!" },
            { "DECEMBER 31. ALL OF KAZAKHSTAN IS WAITING FOR NEW YEAR. CHILDREN IN ALMATY, KARAGANDA AND ASTANA ARE WAITING FOR AYAZ ATA.", "DECEMBER 31. ALL OF KAZAKHSTAN IS WAITING FOR NEW YEAR. GIFTS LIE UNDER THE TREES IN ALMATY, KARAGANDA AND ASTANA." },
            { "BUT EVIL ZHALMAUYZ KEMPIR HATES THE HOLIDAY! SHE STOLE THE GIFTS AND SENT A BURAN TO THE CITIES.", "BUT THE EVIL RAT KING HATES THE HOLIDAY! HE STOLE THE GIFTS AND SENT A BURAN TO THE CITIES." },
            { "TWO MINUTES TO MIDNIGHT. AYAZ ATA, ONLY YOU CAN SAVE NEW YEAR!", "TWO MINUTES TO MIDNIGHT. NUTCRACKER, ONLY YOU CAN SAVE NEW YEAR!" },
        };

        public static string F(string en, params object[] args) => string.Format(T(en), args);

        static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
        {
            { "AYAZ ATA", new[] { "ЩЕЛКУНЧИК", "ЩЕЛКУНЧИК" } },
            { "SAVE THE NEW YEAR", new[] { "СПАСИ НОВОГОДНЮЮ НОЧЬ ОТ КРЫСИНОГО КОРОЛЯ", "ЖАҢА ЖЫЛ ТҮНІН ЕГЕУҚҰЙРЫҚ ПАТШАСЫНАН ҚҰТҚАР" } },
            { StartHint, new[] {
                "АЛМАТЫ - КАРАГАНДА - АСТАНА\nВ КАЖДОМ ГОРОДЕ: СОБЕРИ ПОДАРКИ И ДОЙДИ ДО ШАНЫРАКА ДО 00:00\n\nA/D - БЕГ    ПРОБЕЛ - ПРЫЖОК\nE - СНЕЖНЫЙ БЛОК (ТАЕТ!)    X - КАТИТЬ СНЕЖОК    ESC - ПАУЗА\nБЕГАЙ ПО СНЕГУ - ЗАПАС СНЕГА РАСТЁТ.  ЛЁД СКОЛЬЗКИЙ!",
                "АЛМАТЫ - ҚАРАҒАНДЫ - АСТАНА\nӘР ҚАЛАДА: СЫЙЛЫҚТАРДЫ ЖИНАП, 00:00-ГЕ ДЕЙІН ШАҢЫРАҚҚА ЖЕТ\n\nA/D - ЖҮГІРУ    БОС ОРЫН - СЕКІРУ\nE - ҚАР БЛОГЫ (ЕРИДІ!)    X - ҚАР КЕСЕГІН ДОМАЛАТУ    ESC - КІДІРІС\nҚАР ҮСТІМЕН ЖҮГІРСЕҢ - ҚАР ҚОРЫ ТОЛАДЫ.  МҰЗ ТАЙҒАҚ!" } },
            { "PLAY", new[] { "ИГРАТЬ", "ОЙНАУ" } },
            { "HOW TO PLAY", new[] { "КАК ИГРАТЬ", "ҚАЛАЙ ОЙНАУ" } },
            { "BACK", new[] { "НАЗАД", "АРТҚА" } },
            { "STORY", new[] { "ИСТОРИЯ", "ХИКАЯ" } },
            { "SKIP", new[] { "ПРОПУСТИТЬ", "ӨТКІЗУ" } },
            { "CLICK / SPACE - NEXT", new[] { "КЛИК / ПРОБЕЛ - ДАЛЬШЕ", "БАСУ / БОС ОРЫН - ӘРІ ҚАРАЙ" } },
            { "DECEMBER 31. ALL OF KAZAKHSTAN IS WAITING FOR NEW YEAR. CHILDREN IN ALMATY, KARAGANDA AND ASTANA ARE WAITING FOR AYAZ ATA.", new[] { "31 ДЕКАБРЯ. ВЕСЬ КАЗАХСТАН ЖДЁТ НОВЫЙ ГОД. ПОД ЁЛКАМИ В АЛМАТЫ, КАРАГАНДЕ И АСТАНЕ ЛЕЖАТ ПОДАРКИ.", "31 ЖЕЛТОҚСАН. БҮКІЛ ҚАЗАҚСТАН ЖАҢА ЖЫЛДЫ КҮТУДЕ. АЛМАТЫ, ҚАРАҒАНДЫ МЕН АСТАНАДАҒЫ ШЫРШАЛАР АСТЫНДА СЫЙЛЫҚТАР ЖАТЫР." } },
            { "BUT EVIL ZHALMAUYZ KEMPIR HATES THE HOLIDAY! SHE STOLE THE GIFTS AND SENT A BURAN TO THE CITIES.", new[] { "НО ЗЛОЙ КРЫСИНЫЙ КОРОЛЬ НЕНАВИДИТ ПРАЗДНИК! ОН УКРАЛ ПОДАРКИ И НАСЛАЛ НА ГОРОДА БУРАН.", "БІРАҚ ЗҰЛЫМ ЕГЕУҚҰЙРЫҚ ПАТШАСЫ МЕРЕКЕНІ ЖЕК КӨРЕДІ! ОЛ СЫЙЛЫҚТАРДЫ ҰРЛАП, ҚАЛАЛАРҒА БОРАН ЖІБЕРДІ." } },
            { "TWO MINUTES TO MIDNIGHT. AYAZ ATA, ONLY YOU CAN SAVE NEW YEAR!", new[] { "ДО ПОЛУНОЧИ ДВЕ МИНУТЫ. ЩЕЛКУНЧИК, ТОЛЬКО ТЫ МОЖЕШЬ СПАСТИ НОВЫЙ ГОД!", "ТҮН ЖАРЫМЫНА ЕКІ МИНУТ ҚАЛДЫ. ЩЕЛКУНЧИК, ЖАҢА ЖЫЛДЫ ТЕК СЕН ҚҰТҚАРА АЛАСЫҢ!" } },
            { "COLLECT THE GIFTS, BUILD SNOW BRIDGES AND REACH THE SHANYRAK BEFORE 00:00. ALGA!", new[] { "СОБЕРИ ПОДАРКИ, СТРОЙ СНЕЖНЫЕ МОСТЫ И УСПЕЙ К ШАНЫРАКУ ДО 00:00. АЛҒА!", "СЫЙЛЫҚТАРДЫ ЖИНА, ҚАР КӨПІРЛЕРІН САЛ ЖӘНЕ 00:00-ГЕ ДЕЙІН ШАҢЫРАҚҚА ҮЛГЕР. АЛҒА!" } },
            { "COLLECT THE GIFTS - BEAT MIDNIGHT", new[] { "СОБЕРИ ПОДАРКИ - УСПЕЙ ДО ПОЛУНОЧИ", "СЫЙЛЫҚТАРДЫ ЖИНА - ТҮН ЖАРЫМЫНА ДЕЙІН ҮЛГЕР" } },
            { "PLAY AGAIN", new[] { "ИГРАТЬ СНОВА", "ҚАЙТА ОЙНАУ" } },
            { "NEXT CITY", new[] { "ДАЛЬШЕ", "КЕЛЕСІ ҚАЛА" } },
            { "TRY AGAIN", new[] { "ЕЩЁ РАЗ", "ҚАЙТАЛАУ" } },
            { "PAUSE", new[] { "ПАУЗА", "КІДІРІС" } },
            { "ESC - CONTINUE", new[] { "ESC - ПРОДОЛЖИТЬ", "ESC - ЖАЛҒАСТЫРУ" } },
            { "CONTINUE", new[] { "ПРОДОЛЖИТЬ", "ЖАЛҒАСТЫРУ" } },
            { "RESTART CITY", new[] { "ГОРОД ЗАНОВО", "ҚАЙТА БАСТАУ" } },
            { "MAIN MENU", new[] { "ГЛАВНОЕ МЕНЮ", "БАСТЫ МӘЗІР" } },
            { "SOUND: ON (M)", new[] { "ЗВУК: ВКЛ (M)", "ДЫБЫС: ҚОСУЛЫ (M)" } },
            { "SOUND: OFF (M)", new[] { "ЗВУК: ВЫКЛ (M)", "ДЫБЫС: ӨШІРУЛІ (M)" } },
            { "JUMP", new[] { "ПРЫЖОК", "СЕКІРУ" } },
            { "E BLOCK", new[] { "E БЛОК", "E БЛОК" } },
            { "X BALL", new[] { "X СНЕЖОК", "X ҚАР" } },

            { "ALMATY", new[] { "АЛМАТЫ", "АЛМАТЫ" } },
            { "KARAGANDA", new[] { "КАРАГАНДА", "ҚАРАҒАНДЫ" } },
            { "ASTANA", new[] { "АСТАНА", "АСТАНА" } },
            { "NEW YEAR SQUARE", new[] { "НОВОГОДНЯЯ ПЛОЩАДЬ", "ЖАҢА ЖЫЛ АЛАҢЫ" } },
            { "LEARN THE SNOW UNDER ALATAU", new[] { "УЧИМСЯ ДРУЖИТЬ СО СНЕГОМ У АЛАТАУ", "АЛАТАУ БАУРАЙЫНДА ҚАРМЕН ТАНЫСАМЫЗ" } },
            { "CITY OF MINERS", new[] { "ГОРОД ШАХТЁРОВ", "КЕНШІЛЕР ҚАЛАСЫ" } },
            { "THE CAPITAL. MINUS 40 AND ONE LAST SHANYRAK", new[] { "СТОЛИЦА. МИНУС 40 И ПОСЛЕДНИЙ ШАНЫРАК", "ЕЛОРДА. МИНУС 40 ЖӘНЕ СОҢҒЫ ШАҢЫРАҚ" } },
            { "ZHALMAUYZ KEMPIR STOLE THE HOLIDAY!", new[] { "КРЫСИНЫЙ КОРОЛЬ УКРАЛ ПРАЗДНИК!", "ЕГЕУҚҰЙРЫҚ ПАТШАСЫ МЕРЕКЕНІ ҰРЛАДЫ!" } },

            { "A/D - RUN   SPACE - JUMP", new[] { "A/D - БЕГ   ПРОБЕЛ - ПРЫЖОК", "A/D - ЖҮГІРУ   БОС ОРЫН - СЕКІРУ" } },
            { "JUMP ON A SNOWMAN TO STOP HIM", new[] { "ПРЫГНИ НА СНЕГОВИКА, ЧТОБЫ ОСТАНОВИТЬ ЕГО", "АҚҚАЛАНЫ ТОҚТАТУ ҮШІН ҮСТІНЕ СЕКІР" } },
            { "ICE IS SLIPPERY. RUNNING ON SNOW REFILLS YOUR SNOW", new[] { "ЛЁД СКОЛЬЗКИЙ. БЕГ ПО СНЕГУ ПОПОЛНЯЕТ ЗАПАС СНЕГА", "МҰЗ ТАЙҒАҚ. ҚАР ҮСТІМЕН ЖҮГІРСЕҢ, ҚАР ҚОРЫ ТОЛАДЫ" } },
            { "TOO HIGH? JUMP, THEN E - A SNOW STEP UNDER YOU", new[] { "ВЫСОКО? ПРЫГНИ И НАЖМИ E - СНЕЖНАЯ СТУПЕНЬКА ПОД НОГАМИ", "БИІК ПЕ? СЕКІРІП, E БАС - АЯҚ АСТЫНДА ҚАР БАСПАЛДАҒЫ" } },
            { "ICY SNOWMAN? X - ROLL A SNOWBALL", new[] { "ЛЕДЯНОЙ СНЕГОВИК? X - КАТИ СНЕЖОК", "МҰЗ АҚҚАЛА МА? X - ҚАР КЕСЕГІН ДОМАЛАТ" } },
            { "TOO WIDE? E - BUILD A SNOW BRIDGE. BLOCKS MELT!", new[] { "ШИРОКО? E - СТРОЙ СНЕЖНЫЙ МОСТ. БЛОКИ ТАЮТ!", "КЕҢ БЕ? E - ҚАР КӨПІРІН САЛ. БЛОКТАР ЕРИДІ!" } },
            { "HE THROWS SNOWBALLS! HIDE BEHIND A SNOW BLOCK (E) OR STOMP HIM", new[] { "ОН КИДАЕТ СНЕЖКИ! СПРЯЧЬСЯ ЗА СНЕЖНЫМ БЛОКОМ (E) ИЛИ ПРЫГНИ НА НЕГО", "ОЛ ҚАР ЛАҚТЫРАДЫ! ҚАР БЛОГЫНЫҢ (E) АРТЫНА ТЫҒЫЛ НЕМЕСЕ ҮСТІНЕ СЕКІР" } },
            { "ALL RED GIFTS = THE SHANYRAK OPENS", new[] { "ВСЕ КРАСНЫЕ ПОДАРКИ = ШАНЫРАК ОТКРЫТ", "БАРЛЫҚ ҚЫЗЫЛ СЫЙЛЫҚТАР = ШАҢЫРАҚ АШЫЛАДЫ" } },

            { "KARAGANDA - CITY OF MINERS", new[] { "КАРАГАНДА - ГОРОД ШАХТЁРОВ", "ҚАРАҒАНДЫ - КЕНШІЛЕР ҚАЛАСЫ" } },
            { "AN OLD MINE SHAFT! BRIDGE IT WITH SNOW", new[] { "СТАРЫЙ ШАХТНЫЙ СТВОЛ! ПЕРЕКРОЙ ЕГО СНЕЖНЫМ МОСТОМ", "ЕСКІ ШАХТА ОҚПАНЫ! ҚАР КӨПІРІМЕН ЖАП" } },
            { "MINERS CLIMB - SO CAN YOU", new[] { "ШАХТЁРЫ ПОДНИМАЮТСЯ - И ТЫ СМОЖЕШЬ", "КЕНШІЛЕР КӨТЕРІЛЕДІ - СЕН ДЕ КӨТЕРІЛЕСІҢ" } },
            { "TWO ICY ONES - ROLL SNOWBALLS", new[] { "ДВА ЛЕДЯНЫХ - КАТИ СНЕЖКИ", "ЕКІ МҰЗ АҚҚАЛА - ҚАР КЕСЕГІН ДОМАЛАТ" } },
            { "GO, SHAKHTER! BUILD THE BRIDGE!", new[] { "ВПЕРЁД, «ШАХТЁР»! СТРОЙ МОСТ!", "АЛҒА, «ШАХТЁР»! КӨПІР САЛ!" } },
            { "GLORY TO THE MINERS - HAPPY NEW YEAR!", new[] { "СЛАВА ШАХТЁРАМ - С НОВЫМ ГОДОМ!", "КЕНШІЛЕРГЕ ДАҢҚ - ЖАҢА ЖЫЛ ҚҰТТЫ БОЛСЫН!" } },

            { "ASTANA - THE CAPITAL. MINUS 40 TONIGHT!", new[] { "АСТАНА - СТОЛИЦА. СЕГОДНЯ НОЧЬЮ МИНУС 40!", "АСТАНА - ЕЛОРДА. БҮГІН ТҮНДЕ МИНУС 40!" } },
            { "FROZEN ISHIM - DON'T SLIDE OFF THE ICE", new[] { "ЗАМЁРЗШИЙ ИШИМ - НЕ СОСКОЛЬЗНИ СО ЛЬДА", "ҚАТҚАН ЕСІЛ - МҰЗДАН ТАЙЫП КЕТПЕ" } },
            { "LAST BRIDGE BEFORE THE SQUARE", new[] { "ПОСЛЕДНИЙ МОСТ ПЕРЕД ПЛОЩАДЬЮ", "АЛАҢ АЛДЫНДАҒЫ СОҢҒЫ КӨПІР" } },
            { "BAITEREK IS WATCHING - THE LAST SHANYRAK!", new[] { "БАЙТЕРЕК СМОТРИТ - ПОСЛЕДНИЙ ШАНЫРАК!", "БӘЙТЕРЕК ҚАРАП ТҰР - СОҢҒЫ ШАҢЫРАҚ!" } },

            { "NEW YEAR SQUARE: ZHALMAUYZ KEMPIR STOLE THE HOLIDAY!", new[] { "НОВОГОДНЯЯ ПЛОЩАДЬ: КРЫСИНЫЙ КОРОЛЬ УКРАЛ ПРАЗДНИК!", "ЖАҢА ЖЫЛ АЛАҢЫ: ЕГЕУҚҰЙРЫҚ ПАТШАСЫ МЕРЕКЕНІ ҰРЛАДЫ!" } },
            { "X - SNOWBALL HURTS HER.  JUMP ON HER HEAD.  HIDE BEHIND SNOW BLOCKS!", new[] { "X - СНЕЖОК БЬЁТ ЕГО.  ПРЫГАЙ НА КОРОНУ.  ПРЯЧЬСЯ ЗА СНЕЖНЫМИ БЛОКАМИ!", "X - ҚАР КЕСЕГІ ОҒАН ТИЕДІ.  ТӘЖІНЕ СЕКІР.  ҚАР БЛОКТАРЫНЫҢ АРТЫНА ТЫҒЫЛ!" } },

            { "MIDNIGHT!\nNEW YEAR DID NOT COME TO {0}", new[] { "ПОЛНОЧЬ!\nНОВЫЙ ГОД НЕ ПРИШЁЛ: {0}", "ТҮН ОРТАСЫ!\nЖАҢА ЖЫЛ КЕЛМЕДІ: {0}" } },
            { "GIFT DROPPED!  -", new[] { "ПОДАРОК ВЫПАЛ!  -", "СЫЙЛЫҚ ТҮСІП ҚАЛДЫ!  -" } },
            { "FELL!  -", new[] { "УПАЛ!  -", "ҚҰЛАДЫҢ!  -" } },
            { " SEC", new[] { " СЕК", " СЕК" } },
            { "CHECKPOINT!", new[] { "ЧЕКПОИНТ!", "БАҚЫЛАУ НҮКТЕСІ!" } },
            { "DEFEAT ZHALMAUYZ KEMPIR FIRST!", new[] { "СНАЧАЛА ПОБЕДИ КРЫСИНОГО КОРОЛЯ!", "АЛДЫМЕН ЕГЕУҚҰЙРЫҚ ПАТШАСЫН ЖЕҢ!" } },
            { "COLLECT ALL GIFTS FIRST!", new[] { "СНАЧАЛА СОБЕРИ ВСЕ ПОДАРКИ!", "АЛДЫМЕН БАРЛЫҚ СЫЙЛЫҚТАРДЫ ЖИНА!" } },
            { "STARS {0}/3     SCORE +{1}  ({2} SEC LEFT)", new[] { "ЗВЁЗДЫ {0}/3     ОЧКИ +{1}  (ОСТАЛОСЬ {2} СЕК)", "ЖҰЛДЫЗДАР {0}/3     ҰПАЙ +{1}  ({2} СЕК ҚАЛДЫ)" } },
            { "{0} IS READY FOR NEW YEAR!", new[] { "{0}: ГОРОД ГОТОВ К НОВОМУ ГОДУ!", "{0} ЖАҢА ЖЫЛҒА ДАЙЫН!" } },
            { "NEXT CITY: {0}", new[] { "ДАЛЬШЕ: {0}", "КЕЛЕСІ: {0}" } },
            { "HAPPY NEW YEAR!\nAYAZ ATA SAVED NEW YEAR IN ALL CITIES", new[] { "С НОВЫМ ГОДОМ!\nЩЕЛКУНЧИК СПАС НОВЫЙ ГОД ВО ВСЕХ ГОРОДАХ", "ЖАҢА ЖЫЛ ҚҰТТЫ БОЛСЫН!\nЩЕЛКУНЧИК БАРЛЫҚ ҚАЛАДА ЖАҢА ЖЫЛДЫ ҚҰТҚАРДЫ" } },
            { "TOTAL STARS {0}/{1}     TOTAL SCORE {2}", new[] { "ВСЕГО ЗВЁЗД {0}/{1}     ВСЕГО ОЧКОВ {2}", "БАРЛЫҚ ЖҰЛДЫЗ {0}/{1}     БАРЛЫҚ ҰПАЙ {2}" } },
            { "NEW RECORD!", new[] { "НОВЫЙ РЕКОРД!", "ЖАҢА РЕКОРД!" } },
            { "BEST {0}", new[] { "РЕКОРД {0}", "РЕКОРД {0}" } },
            { "SNOW ", new[] { "СНЕГ ", "ҚАР " } },
            { "GIFTS ", new[] { "ПОДАРКИ ", "СЫЙЛЫҚТАР " } },
            { "   BONUS ", new[] { "   БОНУС ", "   БОНУС " } },
            { "KEMPIR DEFEATED!  ", new[] { "КРЫСИНЫЙ КОРОЛЬ ПОВЕРЖЕН!  ", "ЕГЕУҚҰЙРЫҚ ПАТШАСЫ ЖЕҢІЛДІ!  " } },
            { "KEMPIR ", new[] { "КОРОЛЬ ", "ПАТША " } },
            { "ZHALMAUYZ KEMPIR IS DEFEATED! RUN TO THE SHANYRAK!", new[] { "КРЫСИНЫЙ КОРОЛЬ ПОВЕРЖЕН! БЕГИ К ШАНЫРАКУ!", "ЕГЕУҚҰЙРЫҚ ПАТШАСЫ ЖЕҢІЛДІ! ШАҢЫРАҚҚА ЖҮГІР!" } },
            { "NO SNOW! RUN ON SNOW TO GET MORE", new[] { "НЕТ СНЕГА! ПОБЕГАЙ ПО СНЕГУ", "ҚАР ЖОҚ! ҚАР ҮСТІМЕН ЖҮГІР" } },
            { "BURAN! HIDE BEHIND A SNOW BLOCK (E)", new[] { "БУРАН! СПРЯЧЬСЯ ЗА СНЕЖНЫМ БЛОКОМ (E)", "БОРАН! ҚАР БЛОГЫНЫҢ (E) АРТЫНА ТЫҒЫЛ" } },
        };
    }

    public class AyazLocText : MonoBehaviour
    {
        [TextArea] public string source;

        TMP_Text label;

        void OnEnable()
        {
            AyazLoc.Changed += Apply;
            Apply();
        }

        void OnDisable()
        {
            AyazLoc.Changed -= Apply;
        }

        public void Set(string text)
        {
            source = text;
            Apply();
        }

        void Apply()
        {
            if (label == null) label = GetComponent<TMP_Text>();
            if (label != null && !string.IsNullOrEmpty(source))
                label.text = AyazLoc.T(source);
        }
    }
}
