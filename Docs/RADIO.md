# Радио на верстаке

![Красный приёмник у лампы. Слева громкость и питание, справа настройка станции.](Images/radio.png)

Левая ручка включает и выключает радио, колёсико над ней меняет громкость. Правая ручка переключает станцию щелчком или колёсиком. Приёмник работает у окошка и на общем плане верстака. После перезапуска он выключен. На календаре декабрь 2003 года, по радио идёт текущий эфир.

| Станция | Прямой поток MP3 | Как определён источник |
| --- | --- | --- |
| [Lav Radio](https://www.lavradio.am/) | [256 кбит/с](https://eu.stream4cast.com/proxy/lavradio/stream) | Плеер на сайте станции |
| [Общественное радио Армении](https://en.armradio.am/how-to-listen/) | [128 кбит/с](https://eu1.stream4cast.com/proxy/publicra/stream) | Адрес из [Radio Browser](https://www.radio-browser.info/). В заголовках потока указаны Public Radio of Armenia и armradio.am |
| [Radio Marshall](https://www.radiomarshall.am/) | [128 кбит/с](https://eu.stream4cast.com/proxy/marshallfm/stream) | Плеер на сайте станции |

Плеер подключается прямо к серверу выбранной станции. Записей передач в сборке нет. Доступность зависит от сети и региона. Если приём пропал, выберите другую станцию или выключите радио и включите снова. Игра продолжится и без интернета.

## Настройки

В префабе [Walnut Desk](../Assets/_Project/Prefabs/Environment/Walnut%20Desk.prefab) выберите **Transistor radio → Radio Controller → Stations**. Задайте название и прямую HTTPS-ссылку на стереопоток MPEG-1 Layer III, 44,1 кГц, без CRC, от 128 кбит/с. Для браузера нужен CORS. При использовании CSP разрешите в `media-src` домены выбранных станций. Значения для полной повторной генерации проекта задаёт `BuildTransistor` в [BenchProps.cs](../Assets/_Project/Editor/Art/BenchProps.cs).

[Браузер](../Assets/Plugins/WebGL/WorkshopRadio.jslib) направляет звук в AudioContext Unity через фильтры динамика. [Плеер Windows](../Assets/_Project/Scripts/Radio/DesktopRadio.cs) передаёт короткие блоки эфира штатному декодеру Unity через один временный файл. После декодирования файл удаляется. Воспроизведение идёт из ограниченного буфера в памяти.
