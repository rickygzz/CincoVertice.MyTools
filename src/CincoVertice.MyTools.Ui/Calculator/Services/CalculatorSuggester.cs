using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CincoVertice.Common.Application.Calculator;
using CincoVertice.Common.Application.Calculator.Conversions;
using CincoVertice.Common.Application.Calculator.Models;
using CincoVertice.Common.Application.Calculator.TimeZones;
using CincoVertice.MyTools.Ui.Calculator.Models;

namespace CincoVertice.MyTools.Ui.Calculator.Services;

/// <summary>
///     What the calculator offers while an expression is typed, from what's before the caret at its end:
///     <list type="bullet">
///         <item>after a time (<c>10:30 </c>, <c>3 pm </c>, <c>now </c>), the places to convert it from, then after
///         <c>to</c> the places to convert it to;</item>
///         <item>after a number, the units, then after <c>to</c> the units of the same kind;</item>
///         <item>where a value starts (at the start, or after an operator, <c>(</c> or <c>,</c>), the functions and
///         constants, and the names given values, whose name starts with the letters typed; a function writes its
///         <c>(</c>.</item>
///     </list>
///     Choosing a first place or unit writes <c>to</c> after it, so the second ones follow. Only a single number shows
///     every unit as soon as a space follows it; after anything else, the units wait for a letter, so they don't pop up
///     at every space of a sum.
/// </summary>
public static partial class CalculatorSuggester
{
    private const string To = " to ";

    /// <summary>
    ///     How long a line can be and still get suggestions: one longer is pasted, such as base64topdf()'s base64,
    ///     which nothing is offered for, and reading it all would hold up every key.
    /// </summary>
    public const int MaxLength = 10_000;

    // What a date moves by
    private static readonly (string Symbol, string Name)[] _durations =
        [("d", "days"), ("wk", "weeks"), ("mo", "months"), ("yr", "years")];

    // What a time moves by
    private static readonly (string Symbol, string Name)[] _timeLengths =
        [("h", "hours"), ("min", "minutes"), ("s", "seconds"), ("d", "days")];

    /// <param name="expression">What's typed.</param>
    /// <param name="caret">Where the caret is; there are suggestions only at the end.</param>
    /// <param name="utcNow">The time now, for each place's UTC offset, which changes with daylight saving time.</param>
    /// <param name="names">
    ///     The names given values (<c>x = 5</c>) and the last answer, offered with the functions, each with its value.
    /// </param>
    /// <returns>Null when there's nothing to offer.</returns>
    public static CalculatorSuggestionsModel? Suggest(
        string expression,
        int caret,
        DateTime utcNow,
        IReadOnlyDictionary<string, CalculatorValue>? names = null)
    {
        if (caret != expression.Length || expression.Length > MaxLength)
        {
            return null;
        }

        Match time = TimeRegex().Match(expression);

        // After a time, places or nothing: a word there is never a unit. But a time calculated with, as
        // now + 90 min, has lengths of time after its numbers
        bool isConversion = time.Success && !OperatorAfterRegex().IsMatch(expression, time.Index + time.Length);

        return isConversion
            ? ForTime(expression, time, utcNow)
            : ForUnits(expression) ?? ForFunctions(expression, names ?? new Dictionary<string, CalculatorValue>());
    }

    private static CalculatorSuggestionsModel? ForFunctions(
        string expression,
        IReadOnlyDictionary<string, CalculatorValue> names)
    {
        Match word = FunctionNameRegex().Match(expression);

        if (!word.Success)
        {
            return null;
        }

        string typed = word.Groups["query"].Value;

        IEnumerable<(string Name, CalculatorSuggestionModel Item)> functions = CalculatorFunctionHelp.Functions
            .Where(function => StartsWith(function.Key, typed))
            .Select(function => (function.Key, FunctionItem(function.Key, function.Value)));
        IEnumerable<(string Name, CalculatorSuggestionModel Item)> values = CalculatorFunctionHelp.Values
            .Where(value => StartsWith(value.Name, typed))
            .Select(value => (value.Name, ValueItem(value.Name, value.Meaning, names)));
        // Only as the whole line: anywhere else it would be a name
        IEnumerable<(string Name, CalculatorSuggestionModel Item)> commands = CalculatorFunctionHelp.Commands
            .Where(command => expression.Trim() == typed && typed.Length > 0 && StartsWith(command.Name, typed))
            .Select(command => (command.Name, new CalculatorSuggestionModel(
                $"{command.Name}: {command.Meaning}",
                command.Name)));
        // Only as the line's start, once both letters are typed: one would crowd e and exp with en: and es:
        IEnumerable<(string Name, CalculatorSuggestionModel Item)> translations = CalculatorTranslation.Prefixes
            .Where(prefix => prefix.Meaning is not null && expression.Trim() == typed
                             && prefix.Prefix.Equals(typed, StringComparison.OrdinalIgnoreCase))
            .Select(prefix => (prefix.Prefix, new CalculatorSuggestionModel(
                $"{prefix.Prefix}: {prefix.Meaning}",
                prefix.Prefix + ": ")));
        IEnumerable<(string Name, CalculatorSuggestionModel Item)> given = names
            .Where(name => !name.Key.Equals(ExpressionCalculator.LastAnswerName, StringComparison.OrdinalIgnoreCase)
                           && StartsWith(name.Key, typed))
            .Select(name => (name.Key, new CalculatorSuggestionModel($"{name.Key}: {Shown(name.Value)}", name.Key)));

        return Result(
            word.Groups["query"],
            functions
                .Concat(values)
                .Concat(commands)
                .Concat(translations)
                .Concat(given)
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(item => item.Item));
    }

    /// <summary>A constant, or the last answer with its value once there's one: "ans: the last answer, 42".</summary>
    private static CalculatorSuggestionModel ValueItem(
        string name,
        string meaning,
        IReadOnlyDictionary<string, CalculatorValue> names) =>
        new(
            names.TryGetValue(name, out CalculatorValue? value)
                ? $"{name}: {meaning}, {Shown(value)}"
                : $"{name}: {meaning}",
            name);

    /// <summary>A value as the calculator shows it, cut short when it's long, as a text can be.</summary>
    private static string Shown(CalculatorValue value)
    {
        const int Longest = 40;
        string text = value.ToText(groupThousands: true);

        return text.Length <= Longest ? text : text[..(Longest - 3)] + "...";
    }

    /// <summary>A function writes its name and (, or both parentheses when it takes nothing, as ipconfig().</summary>
    private static CalculatorSuggestionModel FunctionItem(string name, (string Usage, string Meaning) help) =>
        new(
            $"{help.Usage}: {help.Meaning}",
            help.Usage.EndsWith("()", StringComparison.Ordinal) ? help.Usage : name + "(");

    private static CalculatorSuggestionsModel? ForTime(string expression, Match time, DateTime utcNow)
    {
        Match destination = DestinationRegex().Match(expression, time.Length);

        if (destination.Success)
        {
            Group query = destination.Groups["query"];

            return Result(query, Places(query.Value, string.Empty, utcNow));
        }

        Match source = SourceRegex().Match(expression, time.Length);

        if (!source.Success)
        {
            return null;
        }

        Group typed = source.Groups["query"];
        List<CalculatorSuggestionModel> items = [];

        // "10:30 p" may be the start of pm, more likely than of Paris
        if (!time.Groups["ampm"].Success && time.Groups["hour"].Success && typed.Value.Length > 0)
        {
            int hour = int.Parse(time.Groups["hour"].Value, CultureInfo.InvariantCulture);

            items.AddRange(new[] { "am", "pm" }
                .Where(word => hour is >= 1 and <= 12 && StartsWith(word, typed.Value))
                .Select(word => new CalculatorSuggestionModel(word, word + " ")));
        }

        items.AddRange(Places(typed.Value, To, utcNow));

        return Result(typed, items);
    }

    private static CalculatorSuggestionsModel? ForUnits(string expression)
    {
        // With a date, a number is days, weeks, months or years to move it by; with a time, hours, minutes or seconds
        bool hasTime = TimeValueRegex().IsMatch(expression);

        if ((hasTime || DateRegex().IsMatch(expression))
            && DurationRegex().Match(expression) is { Success: true } duration)
        {
            Group length = duration.Groups["query"];

            return Result(
                length,
                (hasTime ? _timeLengths : _durations)
                    .Where(unit => StartsWith(unit.Symbol, length.Value) || StartsWith(unit.Name, length.Value))
                    .Select(unit => new CalculatorSuggestionModel($"{unit.Symbol} ({unit.Name})", unit.Symbol)));
        }

        Match to = ToUnitRegex().Match(expression);

        if (to.Success)
        {
            UnitDefinition? from = FindUnit(to.Groups["from"].Value);
            Group query = to.Groups["query"];

            return Result(query, Units(query.Value, from, string.Empty));
        }

        Match unit = FromUnitRegex().Match(expression);

        if (!unit.Success)
        {
            return null;
        }

        Group typed = unit.Groups["query"];

        // Nothing typed yet: every unit only after a single number
        if (typed.Length == 0 && !SingleNumberRegex().IsMatch(expression))
        {
            return null;
        }

        return Result(typed, Units(typed.Value, null, To));
    }

    private static CalculatorSuggestionsModel? Result(Group typed, IEnumerable<CalculatorSuggestionModel> items)
    {
        List<CalculatorSuggestionModel> list = [.. items];

        return list.Count == 0 ? null : new CalculatorSuggestionsModel(typed.Index, typed.Length, list);
    }

    /// <summary>The places whose name, or another name, starts with what's typed; any case, without accents.</summary>
    private static IEnumerable<CalculatorSuggestionModel> Places(string typed, string after, DateTime utcNow)
    {
        string start = Simplified(typed);

        foreach (TimeZonePlace place in TimeZoneTable.Places)
        {
            string? other = Simplified(place.Name).StartsWith(start, StringComparison.Ordinal)
                ? null
                : place.OtherNames.FirstOrDefault(name => Simplified(name).StartsWith(start, StringComparison.Ordinal));

            if (other is null && !Simplified(place.Name).StartsWith(start, StringComparison.Ordinal))
            {
                continue;
            }

            string offset = OffsetOf(place.ZoneId, utcNow);
            string text = other is null ? $"{place.Name} ({offset})" : $"{place.Name} ({other}, {offset})";

            yield return new CalculatorSuggestionModel(text, place.Name + after);
        }

        if (TimeZoneTable.LocalName.StartsWith(start, StringComparison.Ordinal))
        {
            yield return new CalculatorSuggestionModel(
                $"{TimeZoneTable.LocalName} (this computer's time zone)",
                TimeZoneTable.LocalName + after);
        }

        if ("utc".StartsWith(start, StringComparison.Ordinal))
        {
            yield return new CalculatorSuggestionModel("UTC (or UTC-5, UTC+5:30)", "UTC" + after);
        }
    }

    /// <summary>
    ///     The units whose symbol starts with what's typed, then those with another name that does; of the kind of
    ///     the unit converted from, if there's one, but not that unit.
    /// </summary>
    private static IEnumerable<CalculatorSuggestionModel> Units(string typed, UnitDefinition? from, string after)
    {
        List<UnitDefinition> units =
        [
            .. UnitTable.Units.Where(unit => from is null || (unit.Group == from.Group && unit != from)),
        ];

        foreach (UnitDefinition unit in units.Where(unit => StartsWith(unit.Symbol, typed)))
        {
            string text = UnitText(unit, unit.Names.FirstOrDefault());

            yield return new CalculatorSuggestionModel(text, unit.Symbol + after);
        }

        foreach (UnitDefinition unit in units.Where(unit => !StartsWith(unit.Symbol, typed)))
        {
            if (unit.Names.FirstOrDefault(name => StartsWith(name, typed)) is string name)
            {
                yield return new CalculatorSuggestionModel(UnitText(unit, name), unit.Symbol + after);
            }
        }
    }

    private static string UnitText(UnitDefinition unit, string? name)
    {
        string kind = unit.Group.ToString().ToLowerInvariant();

        return name is null ? $"{unit.Symbol} ({kind})" : $"{unit.Symbol} ({name}, {kind})";
    }

    private static bool StartsWith(string name, string typed) =>
        name.StartsWith(typed, StringComparison.OrdinalIgnoreCase);

    private static UnitDefinition? FindUnit(string name)
    {
        try
        {
            return UnitTable.Find(name, 0);
        }
        catch (ExpressionException)
        {
            // Unknown, or could be more than one: no kind to keep to
            return null;
        }
    }

    private static string OffsetOf(string zoneId, DateTime utcNow) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out TimeZoneInfo? zone)
            ? TimeZoneConverter.FormatOffset(zone.GetUtcOffset(utcNow))
            : zoneId;

    /// <summary>As the calculator reads a place: any case, '_' for a space, without accents (São is sao).</summary>
    private static string Simplified(string name)
    {
        var simple = new StringBuilder();

        foreach (char letter in name.Replace('_', ' ').ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
            {
                simple.Append(letter);
            }
        }

        return simple.ToString();
    }

    // A time the calculator converts, followed by a space: 10:30, 10:30 pm, 3 pm, now
    [GeneratedRegex(
        @"^\s*(?:now|(?<hour>\d{1,2}):\d{2}(?:\s*(?<ampm>[ap]m))?|(?<hour>\d{1,2})\s*(?<ampm>[ap]m))(?=\s)",
        RegexOptions.IgnoreCase)]
    private static partial Regex TimeRegex();

    // An operator after a time: it's calculated with, not converted to a place
    [GeneratedRegex(@"\G\s*[-+*/%^]")]
    private static partial Regex OperatorAfterRegex();

    // After the time: a place, or none, then to, then the place being typed
    [GeneratedRegex(@"\G\s+(?:\S.*?\s+)?to\s+(?<query>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex DestinationRegex();

    [GeneratedRegex(@"\G\s+(?<query>.*)$")]
    private static partial Regex SourceRegex();

    // A number or a closing parenthesis, a unit, to, and the unit being typed
    [GeneratedRegex(@"(?:\d|\))\s*(?<from>[A-Za-z][\w/^]*)\s+to\s+(?<query>(?:[A-Za-z][\w/^]*)?)$")]
    private static partial Regex ToUnitRegex();

    // A number or a closing parenthesis, and the unit being typed after it
    [GeneratedRegex(@"(?:\d|\))\s*(?<query>(?:[A-Za-z][\w/^]*)?)$")]
    private static partial Regex FromUnitRegex();

    // Letters where a value starts: at the start, or after an operator, an opening parenthesis or a comma
    [GeneratedRegex(@"(?:^|[-+*/^%(,=])\s*(?<query>[A-Za-z]\w*)$")]
    private static partial Regex FunctionNameRegex();

    [GeneratedRegex(@"^\s*(?:\d+(?:\.\d*)?|\.\d+)\s+$")]
    private static partial Regex SingleNumberRegex();

    // today, or a date as year-month-day
    [GeneratedRegex(@"\btoday\b|\d{4}-\d{1,2}-\d{1,2}", RegexOptions.IgnoreCase)]
    private static partial Regex DateRegex();

    // now, or a time as hours:minutes
    [GeneratedRegex(@"\bnow\b|\b\d{1,2}:\d{2}\b", RegexOptions.IgnoreCase)]
    private static partial Regex TimeValueRegex();

    // A number, then a space or the letters of what it is: "30 ", "30 d", "30d"
    [GeneratedRegex(@"\d(?:\s+(?<query>[A-Za-z]*)|(?<query>[A-Za-z]+))$")]
    private static partial Regex DurationRegex();
}
