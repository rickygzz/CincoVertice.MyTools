# Calculator

Press **Ctrl+Alt+C**. A small bar opens, centered on the screen where your mouse is, with the text box ready. The box shows the hint "Enter expression (e.g. 2+2*3)".

![The calculator, with arithmetic, distance, temperature and data-size conversions in its history](images/calculator.png)

## Using it

| Key or action | Effect |
|---|---|
| **Enter** | Calculates. Your text stays as typed and the result appears below it. |
| **Esc** | Hides the calculator |
| **Ctrl+H** | Shows or hides the history; so does the arrow at the right of the result, which points down while the history is hidden and up while it shows |
| **Ctrl+C** | With nothing selected in your text, copies the result, as shown; "Copied" appears for a moment. With text selected, copies that, as usual. |
| **Up** / **Down** | Brings back the lines you entered before, the newest first; Down past the newest brings back what you were typing |
| **Ctrl+Arrow** | Moves the window 10 pixels (with Shift, 120 pixels) |
| Drag with the left mouse button | Moves the window |

The calculator also hides when it loses focus. The calculator has no title-bar buttons, and Alt+F4 also hides it rather than closing it.

**Suggestions.** While you type, a list under the box offers the functions and what can come next in a conversion:

![The calculator offering functions while s is typed, each with what it gives](images/calculator-functions.png)

- Where a value starts (at the start of the line, or after an operator, `(`, `,` or `=`), the letters you type offer the functions and constants whose name starts with them, each with what it gives: `sq` offers `sqrt(x): square root`, and `s` the hashes `sha1` and `sha256` too. Choosing a function writes its name and `(`, so you go on with its values; `ipconfig()` comes whole. `pi`, `e`, `ans` and `today` are offered too, and the names you gave values (`rate = 1500`), each with its value: `rate: 1,500`, `ans: the last answer, 42`.

- After a time and a space (`10:30 `, `3 pm `, `now `), the places, each with its UTC offset today: `Mexico City (UTC-6)`. Type the start of a place to narrow them; any of its names works, in any case and without accents (`sao`, `cdmx`). After a 12-hour time, `a` or `p` also offers `am` or `pm`.
- After a number and a space (`10 `), the units, each with its name and kind: `km (kilometer, length)`. Type the start of a symbol or a name (`kilo`) to narrow them. After anything other than a single number, such as `1 + 2 `, the units wait for a letter, so they don't pop up at every space of a sum.
- After a number in a line with a date (`today + 30 `), the lengths of time to move it by: `d (days)`, `wk (weeks)`, `mo (months)`, `yr (years)`.
- Choosing the first place or unit writes `to` after it, and the list goes on with the second: the places to convert to, or the units of the same kind. So `10:30 `, then Mexico City, then India writes `10:30 Mexico City to India`.

| Key | In the list |
|---|---|
| **Down** / **Up** | Goes through the list |
| **Tab** | Writes the one chosen, or else the first |
| **Enter** | Writes the one chosen; with none chosen, it calculates |
| **Esc** | Hides the list (pressed again, it hides the calculator) |

Clicking one writes it too. The list shows only while the caret is at the end of the text.

The calculator never touches your clipboard. To copy a result, select it with the mouse and press **Ctrl+C**.

**History.** Kept from one run of the app to the next, in `config\calculator.json`, up to 200 entries; the oldest are dropped. A result longer than 10,000 characters, as of `base64()` of a long text, is shown until you exit the app but not kept. Names you gave values (`x = 5`) and `ans` start empty at each run. It is shown as `operation = result` lines, and with "No operations yet" when empty. Only successful calculations are added.

**Clearing the history.** Type `clear` alone on the line and press **Enter**: the history is emptied, the one kept in `config\calculator.json` too, and the result line says "History cleared". The lines you typed stay, so **Up** still brings them back. `clear` is a command only alone on the line: `clear = 5` gives the name `clear` a value, as any other name.

**Bringing a line back.** **Up** puts the line you entered last back in the box, to change it or calculate it again; each Up goes one further back, through up to 200 lines. The lines are kept from one run to the next, in `config\calculator.json`, so after a restart Up still brings back what you calculated before. A line that gave an error comes back too, so you can fix it. A line of more than 10,000 characters, such as a pasted `base64topdf()`, comes back only until you exit the app. **Down** goes forward again, and past the newest line brings back what you were typing before you pressed Up. While the suggestion list is open, Up and Down go through it instead.

## What you can type

![The calculator history with pasted numbers, hexadecimal and binary, a name given a value, the last answer and a name used again](images/calculator-values.png)

- **Numbers:** `123`, `1.5`, `.5`, with a decimal point. Numbers also work as you paste them:
  - **Thousands** with commas: `1,000`, `3,332,000.00`. A comma groups thousands only when exactly 3 digits follow it and the number has 1 to 3 digits before its first comma, not starting with 0 (so `min(0,100)` is `0`). Otherwise it separates a function's values, so `max(1,000, 2)` is `1,000`, and `max(1, 234)` is `234`. Write a space after a comma between values: `max(1,234)` is the one number `1234`.
  - **A `$`** before a number, with or without a space: `$3,332,000.00`, `$ 45.10`, `-$5`.
  - **An exponent:** `1e3` is `1,000`, `2.5E-2` is `0.025`.
  - **Hexadecimal and binary:** `0xFF` is `255`, `0b101` is `5`.
- **Operators:** `+ - * / % ^` and parentheses.
  - `^` is right-associative and binds tighter than a leading minus: `-2^2` is `-4`, `2^3^2` is `512`.
  - `%` with a value right after it is the remainder, with the sign of the first number: `-7 % 3` is `-1`. With nothing after it, or an operator, it's a percentage (see [Percentages](#percentages)): `16%` is `0.16`. So `7 % -3` is `7%` minus 3; write `7 % (-3)` for the remainder.
- **Constants:** `pi`, `e` (any letter case).
- **The last answer:** `ans` is the result of the last calculation that worked: after `2+3`, `ans * 2` is `10`. A time in another place has no number, so `ans` stays as it was.
- **Names:** `x = 5` keeps 5 as `x`, and shows 5; then `x * 2` is `10`. A name keeps whatever its line gives: `rate = 5 km to m` keeps 5000, and `christmas = 2026-12-25` a date. Names are any letter case, kept until you exit the app, and can be given a new value at any time. A constant, a function, `ans`, `today`, `now` and `to` can't be given a value. A line that gives an error leaves the names as they were.
- **Functions** (any letter case):

| Function | Meaning |
|---|---|
| `abs(x)`, `sqrt(x)` | absolute value, square root |
| `round(x)` or `round(x, decimals)` | rounds (decimals 0 to 28; halves round away from zero) |
| `floor(x)`, `ceil(x)` | round down, round up |
| `min(a, ...)`, `max(a, ...)` | smallest, largest (one or more values) |
| `sin(x)`, `cos(x)`, `tan(x)` | trigonometry, in radians |
| `ln(x)`, `log(x)`, `exp(x)` | natural log, base-10 log, e to the power x |
| `len("text")` | length of a text |
| `find("part", "text")` or `find("part", "text", start)` | position of the part in the text, counting from 1, case-sensitive |
| `ipconfig()` | this computer's IP address and gateway, as a text: `192.168.1.23, gateway 192.168.1.1 (Wi-Fi)` |
| `guid()` | a new GUID, as a text: `0f8fad5b-d9cb-469f-a165-70867728950e` |
| `md5("text")`, `sha1("text")`, `sha256("text")` | the hash of the text, in lowercase hexadecimal: `md5("abc")` is `900150983cd24fb0d6963f7d28e17f72` |
| `base64("text")`, `base64decode("base64")` | the text in base64 (`aGVsbG8=` for `hello`), and back |
| `hex(x)`, `bin(x)` | a whole number in hexadecimal or binary: `hex(255)` is `0xFF`, `bin(5)` is `0b101`; given a text, back to a number: `hex("FF")` is `255` |
| `unix(seconds)` | a Unix time to its date and time, in UTC and here; given a date, back to the number; `unix()` is now's |
| `cron("expression")` | what a cron expression does, in words, and the next 3 times it runs |
| `base64topdf("base64")` | saves the PDF the base64 stands for, where you choose |
| `workdays(from, to)` | the Mondays to Fridays from one date to the other, both counted, as Excel's NETWORKDAYS: `workdays(today, 2026-12-25)`. Negative when the second date is earlier. Holidays aren't known, so they count. |

Text goes in double quotes (`""` inside means a quote) and is allowed only as a function argument.

**Hashes and encodings.** `md5`, `sha1` and `sha256` hash the text's UTF-8 bytes, so `sha256("ñ")` is what any other tool gives for that text in UTF-8. `base64decode` also reads base64 without its `=` at the end, with spaces and line breaks, in the URL-safe alphabet (`-` and `_`) and after a `data:...;base64,` prefix; what it stands for must be text, or it says it may be a file. `hex` and `bin` show a negative number with a `-` (`hex(-26)` is `-0x1A`), and read their text with or without `0x` or `0b`. Their results are texts, which can be kept in a name; `hex("FF")` and `bin("101")` are numbers, to calculate with: `hex("ff") + 1` is `256`.

**`unix()`** reads the numbers logs write:

- `unix(1700000000)` is `2023-11-14 22:13:20 UTC, 2023-11-14 16:13:20 local (Tuesday)`. A number of 13 digits or more is milliseconds, as JavaScript and many logs write them: `unix(1700000000123)` shows `.123` and says it was read as milliseconds.
- `unix("2023-11-14 22:13:20")` is `1700000000`: a date and time in quotes, in UTC unless it says otherwise (`2023-11-14T16:13:20-06:00`, or `Z`). `unix(2023-11-14)` is midnight UTC that day. `unix()` is the time now.

**`cron()`** explains a schedule, in either kind of cron:

- **5 fields**, `minute hour day month weekday`, as Unix's cron and most schedulers write them: `cron("0 9 * * MON-FRI")` is `At 09:00, on Monday through Friday. Next: Fri 2026-01-16 09:00, ...` in local time.
- **6 fields**, the second first, as Azure Functions' timer triggers (NCRONTAB) write them: `cron("0 */15 * * * *")` is `Every 15 minutes. Next: ...` in UTC, as Azure runs them unless the app sets another time zone.
- Fields take `*`, `?`, numbers, ranges (`1-5`), steps (`*/15`, `10-30/5`), lists (`1,15`), and the names of months and weekdays (`JAN`, `MON`); `0` and `7` are Sunday. `@yearly`, `@monthly`, `@weekly`, `@daily`, `@hourly` and `@reboot` work too.
- When a schedule gives both a day of the month and a weekday, Unix's cron runs on days matching either (`0 0 13 * 5`: every 13th and every Friday), and Azure's only on days matching both (`0 0 0 13 * 5`: Friday the 13th); the explanation says which.
- A wrong field says what's wrong with it: `In the hour field, '25' isn't from 0 to 23`.

**`base64topdf()`** turns a PDF sent as base64, as in a JSON reply or an email's source, back into the file. Paste the base64 in quotes, alone on the line: `base64topdf("JVBERi0xLjQK...")`. A box asks where to save it, and the result says where it went: `A PDF of 34.5 KB, saved to C:\Users\you\Documents\document.pdf`. A `data:application/pdf;base64,` prefix is fine. If what it stands for doesn't start as every PDF does, nothing is saved: `That base64 isn't a PDF's`. A line this long shows in the history shortened, and offers no suggestions while you type.

**`ipconfig()`** shows the address of each network adapter that is connected, with its gateway and the adapter's name, separated by `;` when there are several. Only the adapters with a gateway are shown when there are any, which leaves out virtual ones such as WSL's or VirtualBox's; with none, it shows the others, or `No network connection`. It's read again each time. Its result is a text: select it with the mouse to copy it, or keep it in a name (`net = ipconfig()`), but it can't be calculated with.

**`guid()`** gives a new GUID each time you press Enter, in lowercase with hyphens, as .NET's `Guid.NewGuid()` writes it. Press **Ctrl+C** to copy it. Like `ipconfig()`'s, it's a text: kept in a name (`id = guid()`), the name stays the same GUID.

## Dates

![The calculator history with a date moved by 30 days, the days between two dates, a month added to January 31, lengths of time added and the workdays in June](images/calculator-dates.png)

- **A date** is year-month-day: `2026-12-25` (`2026-1-5` works too). `today` is today's date. A result that is a date shows its day of the week: `2026-12-25 (Friday)`.
- **Moving a date:** add or subtract a number of days, or a length of time: `today + 30`, `today + 30 d`, `today - 2 wk`, `2026-01-31 + 1 month` (`2026-02-28 (Saturday)`: the month's last day when the day doesn't exist), `today + 1 yr`. The units are `d` (`day`, `days`), `wk` (`w`, `week`, `weeks`), `mo` (`month`, `months`) and `yr` (`y`, `year`, `years`). A date moves by whole days and months only.
- **Between two dates:** subtract them: `2026-12-25 - today` gives the days between, such as `42 days`; negative when the first is earlier.
- **Lengths of time** add up and multiply: `2 wk + 3 d` is `17 days`, `1 yr + 2 mo` is `14 months`, `2 * 1 wk` is `14 days`. A month isn't a fixed number of days, so months and days are kept apart: `1 month, 3 days`.
- **Conversions are as before:** before `to`, a unit of time is converted: `1 yr to d` is `365.25 d`. And `2026 - 12 - 25`, with spaces, is still a subtraction.

## Times and hours

![The calculator history with the hours between two times, two lengths added, a time moved past midnight and hours converted to minutes](images/calculator-times.png)

- **A time** is `17:30` or `5 pm`, and `now` is the time now, to the minute. Followed by a place or `to`, a time converts between places as before (see [Time zones](#time-zones)); otherwise it's a time to calculate with.
- **Between two times:** subtract them: `17:30 - 9:15` is `8 h 15 min (8:15)`, and `5 pm - 9 am` is `8 h (8:00)`. Negative when the first is earlier, so a shift past midnight (`2:00 - 22:00`) is `-20 h`: write `2:00 + 24 h - 22:00`, or add the hours instead.
- **Adding times** adds them as lengths: `1:30 + 2:45` is `4 h 15 min (4:15)`, as when you add up hours worked. `2 * 1:30` is `3 h (3:00)`.
- **Moving a time:** add or subtract hours, minutes or seconds: `now + 90 min`, `9:15 + 8 h` is `17:15`. Past midnight, the result says so: `22:00 + 3 h` is `1:00, next day`, and `9:00 + 2 d` is `9:00, 2 days later`.
- **Lengths of a day** are `h` (`hr`, `hour`, `hours`), `min` (`minute`, `minutes`) and `s` (`sec`, `second`, `seconds`), and add up with each other and with days: `2 h + 30 min` is `2 h 30 min (2:30)`, `1 d + 2 h` is `1 day, 2 h`. The result also shows it as a clock writes it, in brackets.
- **To one unit:** a length of time, followed by `to` and a unit of time, with no unit before `to`: `2 h + 30 min to min` is `150 min`, `(17:30 - 9:15) to min` is `495 min`. A length with months can't be converted, since a month has no fixed length.
- A date moves by whole days, so `today + 2 h` is refused, and a time doesn't move by months.

## Percentages

A `%` with nothing after it, or an operator, makes a percentage:

![The calculator history with a tax added, a discount, a percentage of a number, a percentage alone and what part one number is of another](images/calculator-percentages.png)

| You type | You get | |
|---|---|---|
| `200 + 16%` | `232` | adding a tax: 200 and 16% of 200 |
| `200 - 15%` | `170` | a discount: 200 less 15% of 200 |
| `15% of 200` | `30` | |
| `200 * 16%` | `32` | a percentage alone is its hundredth: `16%` is `0.16` |
| `30 is what % of 120` | `25%` | what part one number is of another; a name keeps it as `25` |

`200 + 15% of 50` is `207.5`: `15% of 50` is a number, added as one. With a value right after it, `%` is still the remainder: `7 % 3` is `1`.

## Number format

Results use `.` as the decimal separator and `,` for thousands. They show up to 28 decimals, with trailing zeros removed and never an exponent. Arithmetic is exact decimal arithmetic, so `0.1+0.2` is `0.3` and `1/3` is `0.3333333333333333333333333333`. Functions such as `ln`, `log`, `exp`, `sin`, `cos`, `tan` and fractional powers have about 15 digits of precision.

![The calculator history: 0.1 + 0.2 is 0.3, one third with many decimals, large results with thousands separators, and a number with an exponent](images/calculator-numbers.png)

## Unit conversion

Write `<expression> <unit> to <unit>`. The conversion must be at the very end of the whole expression, with one unit before `to`. A unit can be a name, `name/name` (for example `km/h`) or `name^number` (for example `m^2`).

![The calculator offering units after 10 k: kilometer, kilogram, kelvin, square kilometer, kilometers per hour and knot, each with its kind](images/calculator-units.png)

Examples that work: `(2 + 30) min to s` gives `1,920 s`, and `5 * 2 km to m` gives `10,000 m`. A sum of values in different units works only for lengths of time, written with no unit before `to`: `2 h + 30 min to min` gives `150 min` (see [Times and hours](#times-and-hours)). `2 km + 300 m to m` doesn't work.

Conversion results are rounded to 10 significant digits and followed by the unit symbol.

**Unit matching.** An exact (case-sensitive) name or symbol is tried first. Otherwise any letter case works if only one unit fits. `MB` means megabytes and `Mb` means megabits. `mb` is ambiguous and gives an error.

| Kind | Units (symbol first, then some alternate names) |
|---|---|
| Length | nm, um, mm, cm, m, km, in, ft, yd, mi, nmi |
| Mass | mg, g, kg, t (metric tonne), oz, lb, st, ton (US short ton) |
| Temperature | K, C, F |
| Area | mm2, cm2, m2, km2, ha, in2, ft2, yd2, ac, mi2 (the `m^2` forms are accepted) |
| Volume | mL, cm3 (cc), L, m3, in3, ft3, tsp, tbsp, floz, cup, pt, qt, gal (US), ukgal |
| Time | ms, s, min, h, d, wk, yr (365.25 days) |
| Speed | km/h (kmh, kph), m/s, mph (mi/h), ft/s, knot (kn, knots) |
| Data, bits (1000-based) | b, kb (Kb, kbit), Mb, Gb, Tb |
| Data, bytes (1000-based) | B, kB (KB, kilobyte, kilobytes), MB, GB, TB, PB |
| Data, bytes (1024-based) | KiB, MiB, GiB, TiB, PiB |

Long names and plurals such as `meters`, `pounds`, `fahrenheit` and `miles` are accepted. Results print the canonical symbol: `10 m^2 to ft^2` prints `107.6391042 ft2`. You cannot convert between groups, for example `km` to `kg`.

## Time zones

Write `<time> <place> to <place>`, for example `10:30 Mexico to India` or `3 pm Miami to Sao Paulo`. The result is the time there, the place and its UTC offset: `22:00 India (UTC+5:30)`. When the day changes, the result ends with `, next day` or `, previous day`.

![The calculator offering Los Angeles, Lima and London as places to convert 10:30 Mexico City time to, each with its UTC offset](images/calculator-suggestions.png)

- **The time:** 24-hour (`9:00`, `21:30`), or 12-hour with `am` or `pm` (`9 pm`, `9:30 pm`). With am or pm, the answer uses am or pm too. Minutes always have two digits. `now` is the time now.
- **Without a first place**, the time is your computer's time: `10:00 to China`, `now to India`. `local` also means your computer's time zone: `9:00 Miami to local`.
- **Today's date** is used, because daylight saving time changes the difference. In winter `10:00 Mexico to Miami` gives `11:00 Miami (UTC-5)`, and in summer `12:00 Miami (UTC-4)`. A time that is skipped when the clocks move forward is refused. A time that happens twice, when the clocks move back, is taken as the first one, in standard time.
- **A number without am or pm is a number**, so `3 h to min` still converts hours. Write `15:00` or `3 pm` for a time.

Places can be written in any letter case, with spaces or `_` between words, and without accents:

| Region | Places (other names) |
|---|---|
| Mexico | Mexico City (Mexico, CDMX, Ciudad de Mexico), Guadalajara, Monterrey, Tijuana, Cancun |
| US and Canada | Miami, New York (NYC), Chicago, Denver, Los Angeles, Toronto |
| South America | Bogotá (Bogota, Colombia), Cali, Medellín (Medellin), Lima (Peru), Santiago (Chile), Buenos Aires (Argentina), São Paulo (Sao Paulo, SaoPaulo, Brazil, Brasil), Rio de Janeiro (Rio) |
| Europe | London, Madrid (Spain, Espana), Paris (France), Berlin (Germany) |
| Asia and Oceania | India (Delhi, New Delhi, Mumbai, Kolkata, Bangalore, Bengaluru), China (Beijing, Shanghai, Shenzhen), Hong Kong, Tokyo (Japan), Singapore, Dubai, Sydney |

For other places, use `UTC` or `GMT`, alone or with an offset (`UTC-5`, `UTC+5:30`), or a time zone name such as `America/Lima` or `Europe/Rome`. Abbreviations like `CST` or `IST` are not accepted, because each one means more than one time zone.

## Translating

Start the line with a language and a colon, then the text, and press **Enter**. The text's own language is found for you.

![The calculator's history with three translated lines: Spanish to Portuguese with br:, Portuguese to English with en:, and English to Spanish with sp:](images/calculator-translate.png)

| Start | Translates to | Example | Result |
|---|---|---|---|
| `br:` | Portuguese (Brazil) | `br: ¿Dónde está la estación?` | `Onde fica a estação?` |
| `en:` | English (US) | `en: Bom dia, tudo bem?` | `Good morning, everything is fine?` |
| `sp:` | Spanish | `sp: Good morning, see you tomorrow.` | `Buenos días, nos vemos mañana.` |

Upper or lower case is the same (`BR:` works), and `pt:` and `es:` work as `br:` and `sp:`. Typing `br`, `en` or `sp` at the start of the line offers them. While it waits, the result line says "Translating…"; the translation then shows there and goes to the history, and **Ctrl+C** copies it.

Translating needs the internet: the text after the colon is sent to Google Translate, only when you press **Enter**, never while you type. It uses the address Google's own web pages use, not a paid service, so it needs no account; but Google may refuse for a while after many translations in a short time, or change it. The calculator then says so in the result line, for example "Google Translate refused: too many translations in a short time. Try again later". Don't translate anything private this way.

## Verified examples

![The calculator history with examples from the table: a square root, a rounding, a maximum, a speed and a data-size conversion, and the length of a text](images/calculator-examples.png)

| You type | You get |
|---|---|
| `2+2*3` | `8` |
| `15 % 4` | `3` |
| `-7 % 3` | `-1` |
| `2^10` | `1,024` |
| `-2^2` | `-4` |
| `2^3^2` | `512` |
| `sqrt(2)` | `1.4142135623730950488016887242` |
| `round(3.14159, 2)` | `3.14` |
| `max(1, 5, 3)` | `5` |
| `100 C to F` | `212 F` |
| `32 F to C` | `0 C` |
| `0 C to K` | `273.15 K` |
| `5 km/h to mph` | `3.106855961 mph` |
| `10 km to mi` | `6.213711922 mi` |
| `1000 g to lb` | `2.204622622 lb` |
| `1 MB to Mb` | `8 Mb` |
| `1 MB to KiB` | `976.5625 KiB` |
| `1 GiB to MB` | `1,073.741824 MB` |
| `1 KB to B` | `1,000 B` |
| `1 kb to B` | `125 B` |
| `60 min to h` | `1 h` |
| `1 yr to d` | `365.25 d` |
| `1 gal to floz` | `128 floz` |
| `10 m^2 to ft^2` | `107.6391042 ft2` |
| `10:00 Mexico to India` | `21:30 India (UTC+5:30)` |
| `10:00 Mexico to China` | `0:00 China (UTC+8), next day` |
| `3 pm Mexico to Miami` | `4:00 pm Miami (UTC-5)` in winter |
| `10:00 Mexico to Sao Paulo` | `13:00 São Paulo (UTC-3)` |
| `10:00 Mexico to utc-3` | `13:00 UTC-3` |
| `sin(pi)` | `0` |
| `ln(e)` | `1` |
| `find("l", "hello")` | `3` |
| `len("hello")` | `5` |
| `1 mb to MB` | error: `Unit 'mb' could be Mb or MB at position 3` |
| `1,000 + 1` | `1,001` |
| `$3,332,000.00 / 12` | `277,666.66666666666666666666667` |
| `200 + 16%` | `232` |
| `17:30 - 9:15` | `8 h 15 min (8:15)` |

## Errors

When an expression is wrong, the message appears in a highlighted line and the offending character is selected in the input box. Every message ends with `at position N`, counting from 1. Empty input is ignored.

![The calculator showing the error "Unit 'mb' could be Mb or MB at position 10", with the unit selected in the box](images/calculator-error.png)

Messages you may see (each is followed by ` at position N`):

- `Invalid character '<c>'`
- `Invalid number format: multiple decimal points`
- `Invalid number format '.'`
- `Number is too large '<n>'` and `Number is too large`
- `Text is missing its closing quote`
- `Empty expression`
- `Unexpected '<t>'` and `Unexpected end of expression`
- `Expected ')'`, `Expected ',' or ')'`
- `Expected a unit before 'to'`, `Expected 'to' after '<unit>'`, `Expected a unit after 'to'`
- `Unknown name '<n>'`, `Unknown function '<n>'`
- Names: `There's no last answer yet`, `Expected a value after '='`, `'<name>' is a constant` (or `a function`, `the last answer`, `today's date`, `a word the calculator uses`) `, so it can't be given a value`, `A time in another place can't be kept in a name`
- Dates: `There's no such date as <date>`, `A date moves by whole days and whole months`, `The date is out of range`, `A date can't be negative`, `Can't <add | subtract | multiply | divide> a <date | number | length of time> and a <...>`, `Expected a number, not a date` and `Expected a number, not a length of time`
- `Function '<f>' expects <1 argument | N arguments | A to B arguments | at least N arguments>`
- `Division by zero`
- `Text can only be used as a function argument`
- `Unknown unit '<u>'`
- `Unit '<u>' could be A or B` (more than two names can be listed, joined with "or")
- `Can't convert <a> to <b>`
- `Square root of a negative number`
- `Result is not a real number`
- `Logarithm of zero or a negative number`
- `Expected a number` and `Expected text`
- `ipconfig()` and `guid()`: `Function 'ipconfig' expects no arguments`, `Expected a number, not a text`, `A text can't be negative`, `Can't add a text and a number` (and the like)
- Hashes and encodings: `Expected a text, in quotes: "abc"`, `hex() needs a whole number`, `'FG' isn't a hexadecimal number`, `'102' isn't a binary number`, `'<text>' is too large`, `That isn't base64`, `That base64 isn't text: it may be a file, such as a PDF for base64topdf()`
- `unix()`: `'<text>' isn't a date and time, such as 2023-11-14 22:13:20`, `That's too far from 1970 to be a date`, `Expected a number of seconds, a date or a text with a date`
- `cron()`: `A cron expression has 5 fields, minute hour day month weekday, or 6 for Azure Functions, the second first; this has <n>`, `In the <field> field, '<value>' isn't from <min> to <max>`, `In the <field> field, the step of '<part>' isn't a whole number above 0`, `In the <field> field, '<part>' goes backwards`, `In the <field> field, '<part>' isn't a value, a range or a step`
- `base64topdf()`: `That base64 isn't a PDF's: a PDF starts with %PDF-`, `base64topdf() goes alone on its line: it gives a PDF to save, not a value`
- `Start must be a whole number from 1 to <N>`
- `Text not found`
- `Decimal places must be a whole number from 0 to 28`
- Time zones: `Expected minutes after ':'`, `Expected a time zone or 'to' after the time`, `Expected a time zone after 'to'`, `The hour must be from 0 to 23`, `With am or pm, the hour must be from 1 to 12`, `The minutes must be two digits, from 00 to 59`, `Write a time as 10:30 or 10:30 pm`, `Unknown time zone '<name>'`, `A UTC offset must be from UTC-14 to UTC+14`, `<time> doesn't exist in <place> today: the clocks move forward`

---

← Previous: [Hotkeys and hotkeys.cfg](02-hotkeys.md) | [Contents](README.md) | Next: [Snipping and the Snip Editor](04-snipping.md) →
