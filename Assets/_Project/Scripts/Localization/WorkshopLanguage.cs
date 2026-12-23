using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastMinute
{
    public enum Language { English, Russian }

    /// <summary>English copy is also the lookup key. The two languages ship in
    /// the player. No network, asset loading or scene restart is required.</summary>
    public static class WorkshopLanguage
    {
        const string Preference = "LastMinute.Language";
        static bool loaded;
        static Language selected;
        public static Language Current
        {
            get
            {
                if (!loaded)
                {
                    var fallback = Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en";
                    selected = PlayerPrefs.GetString(Preference, fallback) == "ru" ? Language.Russian : Language.English;
                    loaded = true;
                }
                return selected;
            }
        }

        public static bool Russian => Current == Language.Russian;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Start()
        {
            loaded = false;
            Changed = null;
        }

        public static void Select(Language choice, bool remember = true)
        {
            selected = choice;
            loaded = true;
            if (remember)
            {
                PlayerPrefs.SetString(Preference, Russian ? "ru" : "en");
                PlayerPrefs.Save();
            }
            Changed?.Invoke();
        }

        public static bool HasTranslation(string source) => source != null && Lines.ContainsKey(source);

        public static string Translate(string source)
        {
            if (string.IsNullOrEmpty(source)) return string.Empty;
            return Russian && Lines.TryGetValue(source, out string translated) ? translated : source;
        }

        public static IEnumerable<KeyValuePair<string,string>> Entries => Lines;

        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Spring bars", "Шпильки" },
            { "Alarm keys", "Барашки" },
            { "Hands", "Стрелки" },
            { "Screws", "Винты" },
            { "Wheels", "Колёса" },
            { "Crystals", "Стёкла" },
            { "Pins", "Шпильки" },
            { "Orders", "Заказы" },
            { "WATCH REPAIR", "РЕМОНТ ЧАСОВ" },
            { "OPEN", "ОТКРЫТО" },
            { "For parts", "На запчасти" },
            { "Crystal", "Стекло" },
            { "No. 047", "№ 047" },
            { "Ani     crystal", "Ани     стекло" },
            { "Gagik    repair", "Гагик    рем." },
            { "Sevak   axle", "Севак   ось" },
            { "Aram   winding", "Арам   завод" },
            { "Rosa    repair", "Роза    рем." },
            { "ALARM", "ЗВОНОК" },
            { "TIME", "ХОД" },
            // Menus, letter and inscription
            { "CLOCK WORK", "CLOCK WORK" },
            { "Take a seat", "Сесть за верстак" },
            { "Resume", "Продолжить" },
            { "Restart", "Начать заново" },
            { "About", "Об игре" },
            { "19 December 2003  ·  A shift in a watch repair shop", "19 декабря 2003 года  ·  Смена в часовой мастерской" },
            { "VOLUME", "ГРОМКОСТЬ" },
            { "SENSITIVITY", "ЧУВСТВИТЕЛЬНОСТЬ" },
            { "Drag to turn   ·   Scroll to zoom   ·   Right-click to put down or step back",
              "Левая кнопка — повернуть   ·   Колёсико — приблизить   ·   Правая кнопка — отложить или отдалиться" },
            { "TIME, RESTORED.", "ВРЕМЯ СНОВА ИДЁТ." },
            { "Thank you for your work.", "Спасибо за вашу работу." },
            { "REPAIR TIME", "ВРЕМЯ РЕМОНТА" },
            { "Credits", "Об игре" },
            { "Back", "Назад" },
            { "Created by Nikolay Shapoval", "Создано Николаем Шаповалом" },
            { "for Mandragora", "для Mandragora" },
            { "Please make it run again.", "Пожалуйста, почините часы." },
            { "It belonged to someone\nvery important to me.", "Они принадлежали очень\nдорогому мне человеку." },
            { "FOR E. — ALWAYS.", "ДЛЯ Е. — НАВЕКИ." },

            // The service window and television
            { "Pick up the remote", "Взять пульт" },
            { "Put the remote down", "Положить пульт" },
            { "Power", "Вкл. / Выкл." },
            { "Television tuning", "Настройка телевизора" },
            { "Television volume", "Громкость телевизора" },
            { "Television cabinet", "Корпус телевизора" },
            { "Lamp switch", "Выключатель лампы" },
            { "Coffee cup", "Кружка кофе" },
            { "Volume down", "Тише" },
            { "Volume up", "Громче" },
            { "Previous channel", "Предыдущий канал" },
            { "Next channel", "Следующий канал" },
            { "Radio", "Радио" },
            { "Switch on the radio", "Включить радио" },
            { "Change station", "Сменить станцию" },
            { "Off · Scroll for volume", "Выкл. · Колёсико — громкость" },
            { "No reception", "Нет сигнала" },
            { "Public Radio of Armenia", "Общественное радио Армении" },
            { "NO SIGNAL", "НЕТ СИГНАЛА" },
            { "Service window", "Окошко" },
            { "JANUARY", "ЯНВАРЯ" },
            { "FEBRUARY", "ФЕВРАЛЯ" },
            { "MARCH", "МАРТА" },
            { "APRIL", "АПРЕЛЯ" },
            { "MAY", "МАЯ" },
            { "JUNE", "ИЮНЯ" },
            { "JULY", "ИЮЛЯ" },
            { "AUGUST", "АВГУСТА" },
            { "SEPTEMBER", "СЕНТЯБРЯ" },
            { "OCTOBER", "ОКТЯБРЯ" },
            { "NOVEMBER", "НОЯБРЯ" },
            { "DECEMBER", "ДЕКАБРЯ" },
            { "Put out the cigarette", "Затушить бычок" },
            { "Someone is knocking.", "В окошко стучат." },
            { "Pull the handle to the left.", "Потяните ручку влево." },
            { "Banknotes", "Купюры" },
            { "Pull the money towards you.", "Потяните деньги к себе." },
            { "It stopped. I need it urgently.", "Не идут. Нужны срочно." },
            { "Catch!", "Лови!" },
            { "CATCH!", "ПОЙМАТЬ!" },
            { "Thanks. I really need it soon.", "Спасибо. Очень срочно." },
            { "What are you doing?!", "Ты чего?!" },
            { "If you broke something, you’ll fix that too.", "Если что-то сломал — починишь тоже." },

            // Objects on the workbench
            { "Examine the watch", "Осмотреть часы" },
            { "Read the letter", "Прочитать записку" },
            { "Close cover", "Закрыть крышку" },
            { "Latch", "Защёлка" },
            { "Magnifying glass", "Лупа" },
            { "Screwdriver", "Отвёртка" },
            { "Tweezers", "Пинцет" },
            { "Winding key", "Заводной ключ" },
            { "Regulating tool", "Регулировочная отвёртка" },
            { "Parts tray", "Лоток для деталей" },
            { "Retaining bridge", "Мост колеса" },
            { "Retaining screw", "Крепёжный винт" },
            { "Damaged wheel", "Повреждённое колесо" },
            { "Spare wheel", "Запасное колесо" },
            { "Mainspring barrel", "Заводной барабан" },
            { "Centre wheel", "Центральное колесо" },
            { "Escape wheel", "Анкерное колесо" },
            { "Fourth wheel", "Секундное колесо" },
            { "Balance", "Баланс" },
            { "Wheel shaft", "Ось колеса" },
            { "Winding arbor", "Заводной вал" },
            { "Regulator screw", "Регулировочный винт" },

            // Inspection and diagnosis
            { "Examine the watch.", "Осмотрите часы." },
            { "Select the watch to look closer.", "Нажмите на часы, чтобы рассмотреть их поближе." },
            { "Drag to turn  ·  Scroll to zoom", "Потяните, чтобы повернуть  ·  Колёсико меняет масштаб" },
            { "Click to put the letter down.", "Щёлкните, чтобы отложить записку." },
            { "Right-click to put the tool down.", "Щёлкните правой кнопкой, чтобы отложить инструмент." },
            { "Scroll out or right-click to return to the bench.", "Уменьшите масштаб или щёлкните правой кнопкой, чтобы вернуться к столу." },
            { "Open the cover at the small brass latch.", "Нажмите на латунную защёлку, чтобы открыть крышку." },
            { "Open the latch", "Открыть защёлку" },
            { "Take the magnifying glass. Examine the movement.", "Возьмите лупу и осмотрите механизм." },
            { "Look through the magnifying glass.", "Рассмотрите механизм через лупу." },
            { "Pass the glass slowly over each wheel.", "Медленно проведите лупой над каждым колесом." },
            { "Right-click to put the magnifying glass back.", "Щёлкните правой кнопкой, чтобы отложить лупу." },
            { "The balance wheel appears intact.", "Баланс выглядит исправным." },
            { "The spring is under tension.", "Пружина натянута." },
            { "The centre wheel turns freely.", "Центральное колесо вращается свободно." },
            { "The gear teeth are worn but functional.", "Зубья изношены, но ещё послужат." },
            { "A split rim. Two teeth are missing.", "Обод треснул. Не хватает двух зубьев." },
            { "A steel bridge holds the wheel in place.", "Стальной мост удерживает колесо." },
            { "A slotted retaining screw.", "Крепёжный винт с прямым шлицем." },
            { "This gear cannot transfer movement correctly.", "Из-за сломанных зубьев это колесо заедает." },

            // The retaining bridge and its two screws
            { "Take the screwdriver and loosen both screws.", "Возьмите отвёртку и выверните оба винта." },
            { "Loosen the other screw.", "Выверните второй винт." },
            { "These screws need the screwdriver.", "Для этих винтов нужна отвёртка." },
            { "Set the tip on a screw. Hold and circle anticlockwise.", "Зажмите кнопку на винте и крутите против часовой стрелки." },
            { "Hold and circle anticlockwise.", "Зажмите левую кнопку и ведите по кругу против часовой стрелки." },
            { "Hold and circle clockwise.", "Зажмите левую кнопку и ведите по кругу по часовой стрелке." },
            { "Hold and turn anticlockwise", "Зажмите и крутите против часовой стрелки" },
            { "Hold and turn clockwise", "Зажмите и крутите по часовой стрелке" },
            { "Go anticlockwise to loosen it.", "Чтобы вывернуть винт, крутите против часовой стрелки." },
            { "CLOCKWISE", "ПО ЧАСОВОЙ" },
            { "ANTICLOCKWISE", "ПРОТИВ ЧАСОВОЙ" },
            { "The screw is on the tip. Move it to the tray and click.", "Винт на кончике отвёртки. Перенесите его в лоток и щёлкните." },
            { "Lift screw", "Поднять винт" },
            { "Take it to the parts tray.", "Перенесите деталь в лоток." },
            { "Carry it to the wooden parts tray on the right.", "Перенесите деталь в деревянный лоток справа." },
            { "Set it safely in the tray on the right.", "Положите деталь в лоток справа." },
            { "Set in tray", "Положить в лоток" },
            { "Lift the retaining bridge into the parts tray.", "Снимите мост и положите его в лоток." },
            { "Set the bridge in the parts tray.", "Положите мост в лоток." },
            { "Use the tweezers to lift the damaged wheel.", "Снимите повреждённое колесо пинцетом." },
            { "Use the tweezers. The teeth are fragile.", "Зубья хрупкие. Возьмите пинцет." },
            { "Pinch the wheel at its centre. Lift it away.", "Подхватите колесо за середину и снимите его." },
            { "Lift the damaged wheel", "Снять повреждённое колесо" },
            { "Set the damaged wheel in the parts tray.", "Положите сломанное колесо в лоток." },

            // Fitting the new wheel
            { "Take the spare", "Взять запасное колесо" },
            { "Fit the spare wheel to the empty shaft.", "Установите запасное колесо на свободную ось." },
            { "Match the marks. Scroll or right-drag to rotate.", "Поверните деталь колёсиком мыши и совместите метки." },
            { "Turn the wheel to match the two marks. Use the scroll wheel or right-drag.", "Для поворота зажмите правую кнопку и двигайте мышь вбок." },
            { "Scroll up to align", "Прокрутите колёсико вверх" },
            { "Scroll down to align", "Прокрутите колёсико вниз" },
            { "Match both holes. Scroll or right-drag to turn the bridge.", "Совместите отверстия. Поверните мост колёсиком мыши." },
            { "A sound wheel. Every tooth is present.", "Колесо исправно. Все зубья на месте." },
            { "Rotate until the marks meet. Scroll or hold the right button and drag.", "Поверните деталь колёсиком мыши, пока метки не совпадут." },
            { "Bring the part closer to its seat.", "Поднесите деталь ближе к месту установки." },
            { "Seat wheel", "Установить колесо" },
            { "Place", "Установить" },
            { "Seat the bridge on its two posts.", "Установите мост на обе опоры." },
            { "Line up the bridge with both posts.", "Совместите отверстия моста с обеими опорами." },
            { "Use the screwdriver to return both screws and tighten them.", "Верните оба винта на место и затяните их отвёрткой." },
            { "Lift a screw from the tray with the tip.", "Подхватите винт из лотка кончиком отвёртки." },
            { "Place it in an empty hole.", "Вставьте винт в свободное отверстие." },
            { "Hold the screw and circle clockwise to tighten.", "Зажмите кнопку на винте и крутите по часовой стрелке." },

            // Winding and timekeeping
            { "Fit the winding key to the square arbor.", "Наденьте заводной ключ на квадратный вал." },
            { "Hold over the square arbor. Turn clockwise into the green.", "Зажмите кнопку на валу и крутите по часовой стрелке до зелёной метки." },
            { "Hold and wind clockwise", "Зажмите и заводите по часовой стрелке" },
            { "Turn clockwise. Release in the green band.", "Крутите по часовой стрелке. Отпустите в зелёном секторе." },
            { "The ratchet turns clockwise.", "Храповик вращается по часовой стрелке." },
            { "Too tight. Release the key and try again.", "Пружина перетянута. Отпустите ключ и попробуйте снова." },
            { "The spring has eased. Wind a little further.", "Пружина ослабла. Подзаведите часы." },
            { "A little more. Hold and turn clockwise.", "Ещё немного. Зажмите кнопку и крутите по часовой стрелке." },
            { "TENSION", "ЗАВОД" },
            { "STOP IN GREEN", "ДО ЗЕЛЁНОЙ МЕТКИ" },
            { "RELEASE", "ОТПУСТИТЕ" },
            { "SLIP", "СРЫВ" },
            { "TOO TIGHT", "ПЕРЕТЯНУТО" },
            { "Take the screwdriver. Adjust the balance wheel.", "Возьмите отвёртку и отрегулируйте баланс." },
            { "Drag the regulator screw left or right. Match the pulse.", "Сдвигайте винт влево или вправо, пока ритмы не совпадут." },
            { "Drag the small screw beside the balance. Centre the needle.", "Сдвигайте винт рядом с балансом, пока стрелка не встанет по центру." },
            { "Hold and drag left or right", "Зажмите и тяните влево или вправо" },
            { "Drag sideways until the needle stays in the green.", "Двигайте мышь вбок, пока стрелка не замрёт в зелёном секторе." },
            { "TARGET", "ЭТАЛОН" },
            { "WATCH", "ЧАСЫ" },
            { "SLOW", "ОТСТАЮТ" },
            { "FAST", "СПЕШАТ" },
            { "STEADY", "ТОЧНО" },
            { "Slow  ·  slide right", "Отстают  ·  сдвиньте вправо" },
            { "Fast  ·  slide left", "Спешат  ·  сдвиньте влево" },
            { "Steady…", "Ровный ход…" },
            { "The watch is running. Close the cover.", "Часы пошли. Закройте крышку." },
            { "Close the cover", "Закрыть крышку" },
            { "A mark along the rim… Open it once more.", "На ободке что-то блеснуло… Откройте крышку ещё раз." }
        };
    }
}
