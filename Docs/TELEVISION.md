# Телевизор в мастерской

[English setup](#channel-setup) · [Запуск игры](../README.md) · [Проверки](TESTS.md)

В [Workshop](../Assets/_Project/Scenes/Workshop.unity) приёмник находится в правом углу. Возьмите пульт за нижнюю часть корпуса. Красная кнопка управляет питанием, **CH− / CH+** переключают программы по кругу, **VOL− / VOL+** меняют громкость телевизора. Щелчок вне пульта или правая кнопка возвращает его на стол. В меню паузы регулируется общая громкость.

Удар по включённому телевизору переключает один из пяти уровней приёма. При обычном начальном сигнале первые два удара улучшают картинку, следующий вызывает почти полную потерю синхронизации, затем качество постепенно возвращается к исходному. Каждая ступень также меняет полосу частот, искажения, шипение и кратковременные провалы громкости. Настройка антенны сохраняется при переключении программы и выключении телевизора до конца смены.

## Программы

| № | Запись | Начало в исходнике | Файл |
|---|---|---|---|
| 01 | Новости | 0:00, выпуск целиком | `News.mp4` |
| 02 | Песня года 2003 | 1:00:52 | `SongOfTheYear.mp4` |
| 03 | Бандитский Петербург | 0:05:55 | `GangsterPetersburg.mp4` |
| 04 | Шансон года 2003 | 1:42:46 | `ChansonOfTheYear.mp4` |
| 05 | Нибиру | 0:00:35 | `Nibiru.mp4` |
| 06 | Дудук | 0:03:00 | `Duduk.mp4` |
| 07 | Реклама | 0:17:10 | `Advertisements.mp4` |

Все семь записей из `D:\downloads\TV` находятся в [StreamingAssets/Television](../Assets/StreamingAssets/Television). Они воспроизводятся без интернета. Видео перекодированы в H.264 с разрешением 256 × 192, частотой 15 кадров в секунду и сильным сжатием. Звук AAC моно, пропорции кадра сохранены. В первый запуск приёмник включается на третьем канале «Бандитский Петербург». В последующих сеансах стартовый канал меняется по кругу. После передачи часов телевизор продолжает работать. Позиции просмотра сохраняются между запусками; при переключении и остановке телевизора они записываются сразу, в ходе воспроизведения — каждые пять секунд. В конце записи экран на 0,9 секунды заполняется помехами, затем включается следующая программа. Позиция досмотренного канала сбрасывается.

## Настройка в Unity

1. Откройте [Settings/Television](../Assets/_Project/Settings/Television). Измените существующий ресурс или создайте новый через **Create → The Last Minute → TV Channel**.
2. Укажите название в **Station**, прямую ссылку HTTPS в **Stream Url** и, по желанию, логотип в **Logo**. Ссылки на страницы сайтов, iframe, YouTube, защищённые и требующие авторизации потоки приёмник не открывает. Для локальной проверки разрешён HTTP на loopback.
3. Укажите путь относительно `Assets/StreamingAssets` в **Fallback Video**, например `Television/News.mp4`. Имя файла чувствительно к регистру на многих серверах. **Fallback Title** задаёт отдельную подпись для местного ролика. При отсутствии обоих источников остаются помехи.
4. **Browser Only** ограничивает сетевое воспроизведение веб-версией. В редакторе и настольной сборке такой канал сразу включает местный ролик. Для совместимого прямого MP4 снимите этот флажок. **Prefer Media Source** выбирает в HLS один вариант с низким битрейтом. Снимите его для воспроизведения через встроенную поддержку HLS, если она доступна. Для обычного MP4 оставьте флажок снятым.
5. Настройте **Default Volume**, **Signal** и **Available**. Регулятор на пульте действует поверх уровня канала. Выключенные и пустые позиции пропускаются.
6. Для дополнительного канала перетащите ресурс в массив **Channels** у **At the counter → Electron 51 → TV Controller**. Порядок задаётся массивом. **Start Channel** отсчитывается от нуля. Параметры **Picture** управляют шумом, строками, изгибом, разделением цветов, разрывами картинки, полосой помех, мерцанием и срывами синхронизации.
7. Сохраните изменения. Перезапустите Play Mode или соберите плеер заново. Генерировать сцену не требуется. В Play Mode раздел **Receiver diagnostics** показывает канал, проигрыватель, сигнал, громкость, статус подключения и резервного источника.

## Воспроизведение и ограничения

- [TVController](../Assets/_Project/Scripts/Opening/TV/TVController.cs) управляет одним активным источником. Переключение запускает короткую настройку с шумом. Начальный таймаут по умолчанию составляет 5,5 секунды для каждого источника. При остановке кадров примерно на 4 секунды включается местный ролик, затем при необходимости помехи. Заново настроиться можно кнопками пульта.
- В [WebGL](../Assets/Plugins/WebGL) браузер декодирует видео, обновляет текстуру 384 × 288 до 24 раз в секунду и подмешивает звук через контекст Unity. Для аудио нужно первое действие пользователя. Используются моно, фильтры, мягкое искажение и панорама по направлению на телевизор. Пауза и остановка времени приостанавливают видео и часы [шейдера ЭЛТ](../Assets/_Project/Art/Shaders/Receiver.shader).
- Для HLS с раздельными дорожками модуль [WorkshopHls](../Assets/Plugins/WebGL/WorkshopHls.jslib) поддерживает открытый прямой эфир H.264/AAC в отдельных файлах fMP4 с общей нумерацией сегментов. Он выбирает один небольшой вариант, ограничивает буфер, последовательно запрашивает дорожки и один раз повторяет запрос недостающего фрагмента при HTTP 404. При уходе с частоты незавершённые запросы отменяются. Форматы с DRM, шифрованием или диапазонами байтов этим модулем не поддерживаются.
- В режиме Media Source для HLS с MPEG-TS модуль [WorkshopTransport](../Assets/Plugins/WebGL/WorkshopTransport.jslib) переупаковывает сжатые данные в памяти в fMP4 для Media Source. Это ограниченный вариант для одной программы с H.264, одним кадром на пакет PES, звуком AAC-LC в ADTS и разрешением, указанным в основном плейлисте. Сегменты от 8 МиБ не принимаются. Видео не перекодируется.
- На сервере игры раздавайте всю папку `StreamingAssets` вместе с WebGL. Для локальных программ используйте MP4 с H.264, AAC и метаданными в начале файла. Для внешнего эфира необходимы HTTPS, доступ к соответствующим медиафайлам из браузера и [CORS](https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Attributes/crossorigin). Если сайт задаёт CSP, проверьте `media-src` для локальных файлов, источника и `blob:`, а также `connect-src` для CDN. Географические ограничения и недоступность источника ведут к подмене.
- В [редакторе и на ПК](../Assets/_Project/Scripts/Opening/TV/PlayerPlayback.cs) за декодирование отвечает Unity VideoPlayer, за звук — пространственный AudioSource у телевизора. Поддержка адресов зависит от системных кодеков. Все семь текущих каналов используют локальные MP4.

## Channel setup

Open [Settings/Television](../Assets/_Project/Settings/Television) to edit a slot. To add one, create a **The Last Minute → TV Channel** asset and append it to **At the counter → Electron 51 → TV Controller → Channels**. The first index is zero. Save, then restart Play Mode or rebuild the player.

Use a direct public HTTPS media URL with permission for your use and browser CORS access. **Browser Only** selects local playback on desktop. **Prefer Media Source** selects one low-bandwidth H.264/AAC rendition of clear live HLS. The adapter handles CMAF and can repackage one programme of AVC and ADTS AAC-LC from MPEG-TS in memory. Leave the switch off for ordinary MP4 or to prefer native HLS where available. Enter the fallback path relative to `Assets/StreamingAssets`. A blank URL always works with a local programme. Leaving both sources empty produces snow.

On the first launch, the receiver starts on Gangster Petersburg (channel 03). The initial channel advances on subsequent sessions. All seven channels play the supplied local recordings. Playback positions are saved between sessions. At the end, static plays for 0.9 seconds and the receiver advances to the next channel. Returning to a completed recording starts it from the beginning. During Play Mode, select the receiver to see **Receiver diagnostics**. See [the build guide](../README.en.md) for running WebGL locally.
