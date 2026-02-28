# Advertisement v1.0.0

Плагин для вывода рекламы на сервере CS2. Поддерживает вывод в чат, центр экрана и HTML-центр, приветственные сообщения, гибкую настройку через JSON-конфиг.

## Возможности

- Вывод рекламы в **чат**, **центр экрана** и **HTML-центр**
- **Приветственное сообщение** при подключении игрока
- Несколько независимых блоков рекламы с разными интервалами
- Сообщения внутри блока **чередуются по очереди**
- Совмещение нескольких типов вывода в одном сообщении
- Динамические теги — карта, время, онлайн, название сервера и др.
- Цветовые теги для чата
- Красивые названия карт вместо технических
- Перезагрузка конфига без рестарта сервера

---

## Установка

**1. Скачай** последний релиз или собери самостоятельно:
```
dotnet build -c Release
```

**2. Скопируй** `Advertisement.dll` на сервер:
```
game/csgo/addons/counterstrikesharp/plugins/Advertisement/Advertisement.dll
```

**3. Запусти** сервер — конфиг создастся автоматически:
```
game/csgo/addons/counterstrikesharp/configs/plugins/Advertisement/Advertisement.json
```

**4. Настрой** конфиг под себя и перезапусти сервер или выполни `css_advert_reload`.

---

## Команды

| Команда | Права | Описание |
|---------|-------|----------|
| `css_advert_reload` | `@css/root` | Перезагрузить конфиг без рестарта сервера |

---

## Конфигурация

### Полная структура конфига

```json
{
  "PrintToCenterHtml": false,
  "HtmlCenterDuration": 5,
  "ShowHtmlWhenDead": null,
  "WelcomeMessage": {
    "MessageType": 0,
    "Message": "{LIGHTGREEN}Добро пожаловать, {GREEN}{PLAYERNAME}{DEFAULT}!",
    "DisplayDelay": 3
  },
  "Ads": [
    {
      "Interval": 40,
      "Messages": [
        { "Chat": "{LIGHTBLUE}[ADS] {DEFAULT}Сайт: {OLIVE}example.com" },
        { "Chat": "{LIGHTBLUE}[ADS] {DEFAULT}Карта: {OLIVE}{MAP}" },
        {
          "Chat":   "{LIGHTBLUE}[ADS] {DEFAULT}Онлайн: {OLIVE}{PLAYERS}/{MAXPLAYERS}",
          "Center": "Онлайн: {PLAYERS} / {MAXPLAYERS}"
        }
      ]
    }
  ],
  "MapsName": {
    "de_mirage":  "Mirage",
    "de_dust2":   "Dust II",
    "de_inferno": "Inferno"
  }
}
```

---

### Параметры верхнего уровня

| Параметр | Тип | Описание |
|----------|-----|----------|
| `PrintToCenterHtml` | `bool` | `true` — CENTER-сообщения рендерятся как HTML |
| `HtmlCenterDuration` | `float` | Сколько секунд держать HTML на экране (по умолчанию `5`) |
| `ShowHtmlWhenDead` | `bool?` | `null` — всем, `false` — только живым, `true` — только мёртвым |
| `MapsName` | `object` | Красивые названия карт для тега `{MAP}` |

---

### Приветственное сообщение `WelcomeMessage`

Показывается игроку спустя `DisplayDelay` секунд после подключения.

| Параметр | Тип | Описание |
|----------|-----|----------|
| `MessageType` | `int` | `0` — Chat, `1` — Center, `2` — Center HTML |
| `Message` | `string` | Текст. Поддерживает `{PLAYERNAME}` и цветовые теги |
| `DisplayDelay` | `float` | Задержка перед показом в секундах |

> Если приветствие не нужно — удали секцию `WelcomeMessage` из конфига.

**Примеры:**

```json
// В чат
"WelcomeMessage": {
  "MessageType": 0,
  "Message": "{LIGHTBLUE}[SERVER] {DEFAULT}Привет, {GREEN}{PLAYERNAME}{DEFAULT}!",
  "DisplayDelay": 3
}

// По центру экрана HTML
"WelcomeMessage": {
  "MessageType": 2,
  "Message": "<font color='#00ff00'>Добро пожаловать, <b>{PLAYERNAME}</b>!</font>",
  "DisplayDelay": 3
}
```

---

### Блоки рекламы `Ads`

Каждый блок — независимый таймер. Сообщения внутри блока **показываются по одному** при каждом срабатывании.

| Параметр | Тип | Описание |
|----------|-----|----------|
| `Interval` | `float` | Интервал в секундах между показами |
| `Messages` | `array` | Список сообщений, которые чередуются по очереди |

---

### Типы вывода сообщений

#### `Chat` — сообщение в чат
```json
{ "Chat": "{LIGHTBLUE}[ADS] {LIGHTRED}► {DEFAULT}Сайт: {OLIVE}example.com" }
```

#### `Center` — текст по центру экрана
```json
{ "Center": "Онлайн: {PLAYERS}/{MAXPLAYERS}" }
```
> Если `PrintToCenterHtml: true` — рендерится как HTML.

#### `CenterHtml` — HTML по центру экрана
Всегда рендерится как HTML, независимо от `PrintToCenterHtml`.
```json
{ "CenterHtml": "<font color='#ff4444'><b>Сайт:</b> example.com</font>" }
```

#### Совмещение нескольких типов
В одном сообщении можно одновременно вывести и в чат, и по центру:
```json
{
  "Chat":   "{LIGHTBLUE}[ADS] {DEFAULT}Карта: {OLIVE}{MAP}",
  "Center": "Карта: {MAP}"
}
```

---

### Многострочные сообщения в чате

Используй `\n` для переноса строки:

```json
{
  "Chat": "{PURPLE}★★★★★ {LIGHTRED}[КОМАНДЫ] {PURPLE}★★★★★\n{LIGHTRED}► {OLIVE}!skin {DEFAULT}- Выбор скина\n{LIGHTRED}► {OLIVE}!knife {DEFAULT}- Выбор ножа\n{PURPLE}★★★★★★★★★★★★★★★★"
}
```

---

## Теги

### Динамические теги

| Тег | Описание |
|-----|----------|
| `{PLAYERNAME}` | Ник игрока *(только в WelcomeMessage)* |
| `{MAP}` | Название текущей карты |
| `{TIME}` | Текущее время `HH:mm:ss` |
| `{DATE}` | Текущая дата `dd.MM.yyyy` |
| `{SERVERNAME}` | Название сервера |
| `{IP}` | IP-адрес сервера |
| `{PORT}` | Порт сервера |
| `{PLAYERS}` | Количество игроков онлайн |
| `{MAXPLAYERS}` | Максимальное количество слотов |

### Цветовые теги (для Chat и Center)

| Тег | Цвет |
|-----|------|
| `{DEFAULT}` | Белый (стандартный) |
| `{WHITE}` | Белый |
| `{RED}` | Красный |
| `{LIGHTRED}` | Светло-красный |
| `{GREEN}` | Зелёный |
| `{LIGHTGREEN}` | Светло-зелёный |
| `{BLUE}` | Синий |
| `{LIGHTBLUE}` | Голубой |
| `{PURPLE}` | Фиолетовый |
| `{ORANGE}` | Оранжевый |
| `{YELLOW}` | Жёлтый |
| `{GRAY}` | Серый |
| `{OLIVE}` | Оливковый |

> Для **CenterHtml** используй HTML: `<font color="#ff0000">текст</font>`, `<b>жирный</b>`, `<i>курсив</i>`

---

## Пример полного конфига

```json
{
  "PrintToCenterHtml": false,
  "HtmlCenterDuration": 5,
  "ShowHtmlWhenDead": null,

  "WelcomeMessage": {
    "MessageType": 0,
    "Message": "{LIGHTBLUE}[SERVER] {DEFAULT}Добро пожаловать, {GREEN}{PLAYERNAME}{DEFAULT}! Приятной игры.",
    "DisplayDelay": 3
  },

  "Ads": [
    {
      "Interval": 40,
      "Messages": [
        {
          "Chat": "{LIGHTBLUE}[ADS] {LIGHTRED}► {DEFAULT}Сайт: {OLIVE}example.com"
        },
        {
          "Chat": "{LIGHTBLUE}[ADS] {LIGHTRED}► {DEFAULT}Купить привилегию: {OLIVE}example.com/vip"
        },
        {
          "Chat":   "{LIGHTBLUE}[ADS] {LIGHTRED}► {DEFAULT}Карта: {OLIVE}{MAP} {DEFAULT}| Онлайн: {OLIVE}{PLAYERS}/{MAXPLAYERS}",
          "Center": "Карта: {MAP}  |  {PLAYERS} / {MAXPLAYERS}"
        },
        {
          "Chat": "{PURPLE}★ {LIGHTRED}[КОМАНДЫ] {PURPLE}★\n{LIGHTRED}► {OLIVE}!skin {DEFAULT}- Скины на оружие\n{LIGHTRED}► {OLIVE}!knife {DEFAULT}- Выбор ножа\n{LIGHTRED}► {OLIVE}!gloves {DEFAULT}- Перчатки\n{PURPLE}★★★★★★★★★★"
        }
      ]
    },
    {
      "Interval": 120,
      "Messages": [
        { "CenterHtml": "<font color='#00aaff'>Сервер: <b>{SERVERNAME}</b></font>" },
        { "CenterHtml": "<font color='#ffaa00'>Время: <b>{TIME}</b></font>" }
      ]
    }
  ],

  "MapsName": {
    "de_mirage":  "Mirage",
    "de_dust2":   "Dust II",
    "de_inferno": "Inferno",
    "de_nuke":    "Nuke",
    "de_ancient": "Ancient",
    "de_anubis":  "Anubis",
    "de_vertigo": "Vertigo"
  }
}
```

---

## Сборка из исходников

Требования: [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

```bash
cd Advertisement
dotnet build -c Release
```

Готовый файл: `bin/Release/net8.0/Advertisement.dll`

---

## Лицензия

MIT License
#   A d v e r t i s m e n t  
 