using System.Globalization;
using System.Text.RegularExpressions;

namespace CincoVertice.MyTools.Ui.RegexTester.Services;

/// <summary>
///     Reads a pattern .NET has accepted into its parts, by .NET's own rules: which { is a count, which group a \10 is,
///     what's text inside [ ]. It's for telling them in words, and, through <see cref="Tokens"/>, for checking them
///     against another program's rules (<see cref="VsCodeRegexChecker"/>); <see cref="RegexRunner"/> runs the pattern.
/// </summary>
internal sealed class RegexPatternParser
{
    // Far past any pattern a person reads, and well before the stack ends
    private const int MaxDepth = 200;

    private readonly string _pattern;
    private readonly Regex _regex;
    private readonly HashSet<string> _groups;
    private readonly HashSet<RegexToken> _tokens = [];

    // The longest text each group can match, for the references to it
    private readonly Dictionary<string, long?> _groupLengths = [];

    private int _at;
    private int _depth;
    private int _unnamed;

    public RegexPatternParser(string pattern, Regex regex)
    {
        _pattern = pattern;
        _regex = regex;

        // A named group can be referred to by its number too
        _groups = [.. regex.GetGroupNames(), .. regex.GetGroupNumbers().Select(number => number.ToString(CultureInfo.InvariantCulture))];
    }

    /// <summary>What was read, as written, in order; a group is before what's in it.</summary>
    public IEnumerable<RegexToken> Tokens => _tokens.OrderBy(token => token.Start).ThenByDescending(token => token.End);

    private bool IsAtEnd => _at >= _pattern.Length;

    /// <summary>The alternatives of the whole pattern, one when it has no | of its own.</summary>
    /// <exception cref="FormatException">The parts are inside one another too deep.</exception>
    public IReadOnlyList<IReadOnlyList<RegexExplanationNode>> Parse(RegexOptions options) => ReadAlternatives(options);

    /// <summary>The alternatives as lines: each on its own, what's in it inside when it's several parts.</summary>
    public static IReadOnlyList<RegexExplanationNode> LinesOf(
        IReadOnlyList<IReadOnlyList<RegexExplanationNode>> alternatives,
        int start)
    {
        if (alternatives.Count == 1)
        {
            return alternatives[0];
        }

        List<RegexExplanationNode> lines = [];
        int at = start;

        foreach (IReadOnlyList<RegexExplanationNode> parts in alternatives)
        {
            int end = parts.Count > 0 ? parts[^1].End : at;

            lines.Add(parts.Count == 1
                ? parts[0]
                : new RegexExplanationNode
                {
                    Start = parts.Count > 0 ? parts[0].Start : at,
                    End = end,
                    Lead = parts.Count > 0 ? "these, in order" : "nothing",
                    Children = parts,
                });

            // Past the |
            at = end + 1;
        }

        return lines;
    }

    // Up to the end or the ) that closes them, which is left
    private List<IReadOnlyList<RegexExplanationNode>> ReadAlternatives(RegexOptions options)
    {
        if (++_depth > MaxDepth)
        {
            throw new FormatException("The pattern has too many groups inside one another to tell in words.");
        }

        List<IReadOnlyList<RegexExplanationNode>> alternatives = [];
        List<RegexExplanationNode> parts = [];

        while (true)
        {
            if (options.HasFlag(RegexOptions.IgnorePatternWhitespace))
            {
                SkipSpaces();
            }

            if (IsAtEnd || _pattern[_at] == ')')
            {
                break;
            }

            if (_pattern[_at] == '|')
            {
                _at++;
                alternatives.Add(parts);
                parts = [];
                continue;
            }

            if (ReadComment() is RegexExplanationNode comment)
            {
                parts.Add(comment);
                continue;
            }

            if (ReadOptions(ref options) is RegexExplanationNode change)
            {
                parts.Add(change);
                continue;
            }

            RegexExplanationNode part = ReadPart(options);

            // Before its count is part of it
            int partEnd = _at;

            ReadCount(part, options);

            if (part.IsQuantified)
            {
                Note(RegexTokenKind.Counted, part.Start, partEnd);
            }

            Add(parts, part);
        }

        alternatives.Add(parts);
        _depth--;

        return alternatives;
    }

    // Letters one after the other are one text
    private static void Add(List<RegexExplanationNode> parts, RegexExplanationNode part)
    {
        if (parts.Count > 0
            && parts[^1] is { Literal: string before, IsQuantified: false } last
            && part is { Literal: string text, IsQuantified: false }
            && last.End == part.Start
            && last.IgnoresCase == part.IgnoresCase)
        {
            parts[^1] = LiteralOf(before + text, last.Start, part.End, last.IgnoresCase);
        }
        else
        {
            parts.Add(part);
        }
    }

    private static RegexExplanationNode LiteralOf(string text, int start, int end, bool ignoresCase) => new()
    {
        Start = start,
        End = end,
        Lead = RegexWords.OfText(text) + (ignoresCase && text.Any(char.IsLetter) ? ", in either case" : string.Empty),

        // One that can't be seen has a line of its own
        Literal = text.Any(character => character != ' ' && character != '"' && RegexWords.NameOf(character) is not null)
            ? null
            : text,
        IgnoresCase = ignoresCase,
        MaxLength = text.Length,
        IsSimple = true,
    };

    // One with a plural is a character; one without is a place, or matches nothing
    private RegexExplanationNode Simple(int start, string lead, string? plural = null) =>
        new()
        {
            Start = start,
            End = _at,
            Lead = lead,
            Plural = plural,
            MaxLength = plural is null ? 0 : 1,
            IsSimple = true,
        };

    private void Note(RegexTokenKind kind, int start, int end, long? maxLength = 0) =>
        _tokens.Add(new RegexToken(kind, start, end, maxLength));

    // The longest of the alternatives, each as long as its parts together; null when there's no limit
    private static long? LongestOf(IReadOnlyList<IReadOnlyList<RegexExplanationNode>> alternatives)
    {
        long longest = 0;

        foreach (IReadOnlyList<RegexExplanationNode> parts in alternatives)
        {
            long length = 0;

            foreach (RegexExplanationNode part in parts)
            {
                if (part.MaxLength is not long partLength)
                {
                    return null;
                }

                length = Math.Min(length + partLength, int.MaxValue);
            }

            longest = Math.Max(longest, length);
        }

        return longest;
    }

    // Spaces and # comments, which (?x) lets a pattern have
    private void SkipSpaces()
    {
        while (!IsAtEnd)
        {
            // Those .NET skips: not every Unicode space
            if (_pattern[_at] is ' ' or '\t' or '\n' or '\r' or '\f' or '\v')
            {
                _at++;
            }
            else if (_pattern[_at] == '#')
            {
                int end = _pattern.IndexOf('\n', _at);

                _at = end < 0 ? _pattern.Length : end;
            }
            else
            {
                return;
            }
        }
    }

    private bool IsNext(string text) => string.CompareOrdinal(_pattern, _at, text, 0, text.Length) == 0;

    // (?#...)
    private RegexExplanationNode? ReadComment()
    {
        if (!IsNext("(?#"))
        {
            return null;
        }

        int start = _at;

        _at = _pattern.IndexOf(')', _at) + 1;
        Note(RegexTokenKind.Comment, start, _at);

        return Simple(start, "a comment, which matches nothing");
    }

    // (?i) and the like, which last until the group they're in ends
    private RegexExplanationNode? ReadOptions(ref RegexOptions options)
    {
        int start = _at;

        if (!IsNext("(?"))
        {
            return null;
        }

        _at += 2;
        RegexOptions changed = options;
        string words = ReadOptionLetters(ref changed);

        if (IsAtEnd || _pattern[_at] != ')')
        {
            _at = start;

            return null;
        }

        _at++;
        options = changed;
        Note(RegexTokenKind.Options, start, _at);

        return Simple(start, words.Length > 0 ? "from here on, " + words : "nothing");
    }

    private string ReadOptionLetters(ref RegexOptions options)
    {
        List<string> words = [];
        bool isOn = true;

        for (; !IsAtEnd; _at++)
        {
            if (_pattern[_at] is '-' or '+')
            {
                isOn = _pattern[_at] == '+';
                continue;
            }

            (RegexOptions option, string on, string off) = char.ToLowerInvariant(_pattern[_at]) switch
            {
                'i' => (RegexOptions.IgnoreCase, "letters match in either case", "letters match only in their own case"),
                'm' => (RegexOptions.Multiline, "^ and $ match at each line", "^ and $ match only at the text's ends"),
                's' => (RegexOptions.Singleline, ". matches line breaks too", ". doesn't match line breaks"),
                'n' => (RegexOptions.ExplicitCapture, "groups without a name aren't kept", "every ( ) is kept"),
                'x' => (
                    RegexOptions.IgnorePatternWhitespace,
                    "spaces and # comments in the pattern are skipped",
                    "spaces in the pattern count"),
                _ => (RegexOptions.None, string.Empty, string.Empty),
            };

            if (option == RegexOptions.None)
            {
                break;
            }

            options = isOn ? options | option : options & ~option;
            words.Add(isOn ? on : off);
        }

        return words.Count < 2
            ? string.Concat(words)
            : string.Join(", ", words.SkipLast(1)) + " and " + words[^1];
    }

    private RegexExplanationNode ReadPart(RegexOptions options)
    {
        int start = _at;
        char character = _pattern[_at++];
        bool isEachLine = options.HasFlag(RegexOptions.Multiline);

        switch (character)
        {
            case '(':
                return ReadGroup(start, options);

            case '[':
                return ReadSet(start, options.HasFlag(RegexOptions.IgnoreCase));

            case '\\':
                return ReadEscape(start, options.HasFlag(RegexOptions.IgnoreCase));

            case '.':
                Note(RegexTokenKind.Sign, start, _at);

                return options.HasFlag(RegexOptions.Singleline)
                    ? Simple(start, "any character, even a line break", "characters of any kind, even line breaks")
                    : Simple(start, "any character but a line break", "characters of any kind but line breaks");

            case '^':
                Note(RegexTokenKind.Sign, start, _at);

                return Simple(start, isEachLine ? "the start of a line" : "the start of the text");

            case '$':
                Note(RegexTokenKind.Sign, start, _at);

                return Simple(
                    start,
                    isEachLine ? "the end of a line" : "the end of the text, or before a line break that ends it");

            default:
                Note(RegexTokenKind.Text, start, _at);

                return LiteralOf(character.ToString(), start, _at, options.HasFlag(RegexOptions.IgnoreCase));
        }
    }

    // *, +, ?, {n}, {n,}, {n,m}, and a ? after them for as few as possible
    private void ReadCount(RegexExplanationNode part, RegexOptions options)
    {
        int before = _at;

        SkipBetween(options);

        (int Min, int? Max)? count = IsAtEnd ? null : ReadCountAt();

        if (count is null)
        {
            // What was skipped is read again, as a comment is a line
            _at = before;

            return;
        }

        (int min, int? max) = count.Value;
        int end = _at;

        SkipBetween(options);

        bool isLazy = !IsAtEnd && _pattern[_at] == '?';

        _at = isLazy ? _at + 1 : end;
        part.End = _at;
        part.IsQuantified = true;
        part.MaxLength = max == 0 || part.MaxLength == 0 ? 0 : Math.Min(max * part.MaxLength ?? -1, int.MaxValue);
        part.MaxLength = part.MaxLength < 0 ? null : part.MaxLength;

        if (part.Plural is string plural && RegexWords.HowMany(min, max) is string howMany)
        {
            part.Lead = $"{howMany} {plural}";
        }
        else
        {
            part.Times = RegexWords.Times(min, max);
        }

        if (isLazy && min != max)
        {
            part.Times += ", as few as possible";
        }

        if (part.IsCapture && max is null or > 1)
        {
            part.Times += " (the last one is kept)";
        }
    }

    private void SkipBetween(RegexOptions options)
    {
        int before;

        do
        {
            before = _at;

            if (options.HasFlag(RegexOptions.IgnorePatternWhitespace))
            {
                SkipSpaces();
            }

            _ = ReadComment();
        }
        while (_at != before);
    }

    private (int Min, int? Max)? ReadCountAt()
    {
        switch (_pattern[_at])
        {
            case '*':
                _at++;
                return (0, null);

            case '+':
                _at++;
                return (1, null);

            case '?':
                _at++;
                return (0, 1);

            case '{':
                int start = _at++;
                int? min = ReadNumber();

                if (min is int least)
                {
                    int? max = min;

                    if (!IsAtEnd && _pattern[_at] == ',')
                    {
                        _at++;
                        max = ReadNumber();
                    }

                    if (!IsAtEnd && _pattern[_at] == '}')
                    {
                        _at++;

                        return (least, max);
                    }
                }

                // A { that's only text
                _at = start;

                return null;

            default:
                return null;
        }
    }

    private int? ReadNumber()
    {
        int start = _at;

        while (!IsAtEnd && char.IsAsciiDigit(_pattern[_at]))
        {
            _at++;
        }

        return int.TryParse(_pattern.AsSpan(start, _at - start), NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number
            : null;
    }

    private RegexExplanationNode ReadGroup(int start, RegexOptions options)
    {
        if (IsAtEnd || _pattern[_at] != '?')
        {
            if (options.HasFlag(RegexOptions.ExplicitCapture))
            {
                return ReadInside(start, "this part", options);
            }

            string number = (++_unnamed).ToString(CultureInfo.InvariantCulture);
            RegexExplanationNode group = ReadInside(start, Kept(number), options, isCapture: true);

            _groupLengths[number] = group.MaxLength;

            return group;
        }

        _at++;

        foreach ((string sign, string lead) in new[]
        {
            (":", "this part"),
            ("=", "only if what comes next is"),
            ("!", "only if what comes next is not"),
            (">", "this part, never tried another way once it matched"),
            ("<=", "only if what comes just before is"),
            ("<!", "only if what comes just before is not"),
        })
        {
            if (IsNext(sign))
            {
                _at += sign.Length;

                return ReadInside(start, lead, options);
            }
        }

        if (_pattern[_at] == '(')
        {
            return ReadCondition(start, options);
        }

        if (_pattern[_at] is '<' or '\'')
        {
            int end = _pattern.IndexOf(_pattern[_at] == '<' ? '>' : '\'', _at + 1);
            string[] names = _pattern[(_at + 1)..end].Split('-');

            _at = end + 1;

            // (?<a-b>...) takes back what b kept, and keeps in a what's between
            string takesBack = names.Length > 1 ? $"what group {NameOf(names[1])} kept last is dropped" : string.Empty;

            if (names[0].Length == 0)
            {
                return ReadInside(start, "this part, after which " + takesBack, options);
            }

            RegexExplanationNode named = ReadInside(
                start,
                Kept(names[0]) + (takesBack.Length > 0 ? $", after which {takesBack}" : string.Empty),
                options,
                isCapture: true);

            _groupLengths[names[0]] = named.MaxLength;

            return named;
        }

        string words = ReadOptionLetters(ref options);

        // Past the :
        _at++;

        return ReadInside(start, words.Length > 0 ? $"this part, where {words}" : "this part", options);
    }

    // (?(1)yes|no), (?(name)yes|no), or with a pattern that's looked for ahead
    private RegexExplanationNode ReadCondition(int start, RegexOptions options)
    {
        int open = _at++;
        int close = _pattern.IndexOf(')', open);
        string name = _pattern[(open + 1)..close];
        string condition;
        RegexExplanationNode? test = null;

        if (_groups.Contains(name))
        {
            _at = close + 1;
            condition = $"if group {NameOf(name)} matched, the first of these; if not, the second";
        }
        else
        {
            // (?(?=x)...) is the look ahead itself, and (?(x)...) means the same
            if (_pattern[open + 1] == '?')
            {
                _at = open + 1;
                test = ReadGroup(open, options);
            }
            else
            {
                test = ReadInside(open, "only if what comes next is", options);
            }

            condition = "if the check on the next line holds, the first part after it; if not, the second";
        }

        int inside = _at;
        IReadOnlyList<IReadOnlyList<RegexExplanationNode>> alternatives = ReadAlternatives(options);

        _at++;
        Note(RegexTokenKind.Group, start, _at, LongestOf(alternatives));

        IReadOnlyList<RegexExplanationNode> lines = alternatives.Count > 1
            ? LinesOf(alternatives, inside)
            : LinesOf([alternatives[0], []], inside);

        return new RegexExplanationNode
        {
            Start = start,
            End = _at,
            Lead = condition,
            MaxLength = LongestOf(alternatives),
            Children = test is null ? lines : [test, .. lines],
        };
    }

    // Up to the ) that closes it
    private RegexExplanationNode ReadInside(int start, string lead, RegexOptions options, bool isCapture = false)
    {
        int inside = _at;
        List<IReadOnlyList<RegexExplanationNode>> alternatives = ReadAlternatives(options);

        _at++;

        long? longest = LongestOf(alternatives);
        bool isLook = _pattern[start..inside] is "(?=" or "(?!" or "(?<=" or "(?<!";

        Note(RegexTokenKind.Group, start, _at, longest);

        string? inline = null;

        if (alternatives is [[]])
        {
            inline = "nothing";
        }
        else if (alternatives is [[{ IsSimple: true } only]])
        {
            inline = only.Meaning;
        }
        else if (alternatives.All(parts => parts is [{ Literal: not null, IsQuantified: false }]))
        {
            // Words to choose from read better on one line
            inline = RegexWords.Or([.. alternatives.Select(parts => $"\"{parts[0].Literal}\"")])
                + (alternatives.Any(parts => parts[0].IgnoresCase && parts[0].Literal!.Any(char.IsLetter))
                    ? ", in either case"
                    : string.Empty);
        }

        return new RegexExplanationNode
        {
            Start = start,
            End = _at,
            Lead = lead,
            Inline = inline,
            Tail = inline is null && alternatives.Count > 1 ? ", one of these" : string.Empty,
            IsCapture = isCapture,

            // A look ahead or behind takes no text of its own
            MaxLength = isLook ? 0 : longest,
            Children = inline is null ? LinesOf(alternatives, inside) : [],
        };
    }

    private static string Kept(string name) =>
        char.IsAsciiDigit(name[0]) ? $"group {name}, kept as ${name}" : $"group {NameOf(name)}, kept as ${{{name}}}";

    private static string NameOf(string name) => char.IsAsciiDigit(name[0]) ? name : $"\"{name}\"";

    // After the \, outside [ ]
    private RegexExplanationNode ReadEscape(int start, bool ignoresCase)
    {
        char letter = _pattern[_at];

        string? place = letter switch
        {
            'b' => "the edge of a word",
            'B' => "anywhere but the edge of a word",
            'A' => "the start of the text",
            'Z' => "the end of the text, or before a line break that ends it",
            'z' => "the very end of the text",
            'G' => "where the match before ended",
            _ => null,
        };

        if (place is not null)
        {
            _at++;
            Note(RegexTokenKind.Escape, start, _at);

            return Simple(start, place);
        }

        if (ReadClass() is (string One, string Many) words)
        {
            Note(RegexTokenKind.Escape, start, _at);

            return Simple(start, words.One, words.Many);
        }

        if (ReadReference() is string name)
        {
            Note(RegexTokenKind.Reference, start, _at);

            RegexExplanationNode reference = Simple(start, $"the same text as group {NameOf(name)} matched");

            reference.MaxLength = _groupLengths.GetValueOrDefault(
                char.IsAsciiDigit(name[0])
                    ? _regex.GroupNameFromNumber(int.Parse(name, NumberStyles.None, CultureInfo.InvariantCulture))
                    : name);

            return reference;
        }

        char character = ReadEscapedCharacter();

        Note(RegexTokenKind.Escape, start, _at);

        return LiteralOf(character.ToString(), start, _at, ignoresCase);
    }

    // \d, \w, \s, \p{..} and their opposites, after the \; null, having read nothing, for anything else
    private (string One, string Many)? ReadClass()
    {
        char letter = _pattern[_at];

        if (RegexWords.OfClass(letter) is (string, string) words)
        {
            _at++;

            return words;
        }

        if (letter is not ('p' or 'P'))
        {
            return null;
        }

        int end = _pattern.IndexOf('}', _at);
        string name = _pattern[(_at + 2)..end];

        _at = end + 1;

        return RegexWords.OfCategory(name, letter == 'p');
    }

    // \1, \k<name>, \k'name', and the older \<name> and \'name'; null, having read nothing, for anything else
    private string? ReadReference()
    {
        int start = _at;

        if (_pattern[_at] is >= '1' and <= '9')
        {
            _ = ReadNumber();
            string number = _pattern[start.._at];

            if (_groups.Contains(number))
            {
                return number;
            }

            _at = start;

            return null;
        }

        int open = _pattern[_at] == 'k' ? _at + 1 : _at;

        if (open < _pattern.Length && _pattern[open] is '<' or '\'')
        {
            int end = _pattern.IndexOf(_pattern[open] == '<' ? '>' : '\'', open + 1);

            if (end > 0 && _groups.Contains(_pattern[(open + 1)..end]))
            {
                _at = end + 1;

                return _pattern[(open + 1)..end];
            }
        }

        return null;
    }

    // One character, after the \: \t, \x41, \u0041, \cA, \101 (octal), or a sign as it is
    private char ReadEscapedCharacter()
    {
        char letter = _pattern[_at];

        if (letter is >= '0' and <= '7')
        {
            int value = 0;

            for (int i = 0; i < 3 && !IsAtEnd && _pattern[_at] is >= '0' and <= '7'; i++)
            {
                value = (value * 8) + _pattern[_at++] - '0';
            }

            return (char)(value & 0xFF);
        }

        _at++;

        switch (letter)
        {
            case 'x':
                return ReadHex(2);

            case 'u':
                return ReadHex(4);

            case 'c':
                return (char)(char.ToUpperInvariant(_pattern[_at++]) - '@');

            default:
                return letter switch
                {
                    'a' => '\a',
                    'b' => '\b',
                    'e' => '\u001B',
                    'f' => '\f',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    'v' => '\v',
                    _ => letter,
                };
        }
    }

    private char ReadHex(int digits)
    {
        int start = _at;

        _at += digits;

        return (char)int.Parse(_pattern.AsSpan(start, digits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    // After the [
    private RegexExplanationNode ReadSet(int start, bool ignoresCase)
    {
        (string items, bool isNot) = ReadSetItems(ignoresCase);

        Note(RegexTokenKind.Set, start, _at);

        return isNot
            ? Simple(start, $"any character but {items}", $"characters, none of them {items}")
            : Simple(start, items, $"characters, each {items}");
    }

    private (string Items, bool IsNot) ReadSetItems(bool ignoresCase)
    {
        List<string> items = [];
        bool hasLetters = false;
        string except = string.Empty;
        bool isNot = _pattern[_at] == '^';

        if (isNot)
        {
            _at++;
        }

        if (_pattern[_at] == ']')
        {
            Note(RegexTokenKind.SetText, _at, _at + 1);
        }

        // A ] right after the [ is only text
        for (bool isFirst = true; isFirst || _pattern[_at] != ']'; isFirst = false)
        {
            // -[...] at the end takes those out
            if (!isFirst && IsNext("-["))
            {
                Note(RegexTokenKind.SetSubtraction, _at, _at + 2);
                _at += 2;
                except = Except(ReadSetItems(ignoresCase));

                break;
            }

            if (_pattern[_at] == '\\')
            {
                int slash = _at++;
                char letter = _pattern[_at];

                if (ReadClass() is (string One, string Many) words)
                {
                    Note(RegexTokenKind.SetEscape, slash, _at);

                    if (IsNext("-") && _pattern[_at + 1] is not (']' or '['))
                    {
                        Note(RegexTokenKind.SetText, _at, _at + 1);
                    }

                    // One by one, so they read as one list with the rest
                    items.AddRange(letter switch
                    {
                        'w' => ["a letter", "a digit", "\"_\""],
                        's' => ["a space", "a tab", "a line break"],
                        _ => [words.One],
                    });
                    continue;
                }

                _at--;
            }

            char from = ReadSetCharacter();

            // A - before the ] is only text
            if (IsNext("-") && _pattern[_at + 1] != ']')
            {
                _at++;

                if (_pattern[_at] == '[')
                {
                    Note(RegexTokenKind.SetSubtraction, _at - 1, _at + 1);
                    _at++;
                    items.Add(RegexWords.Of(from));
                    hasLetters |= char.IsLetter(from);
                    except = Except(ReadSetItems(ignoresCase));

                    break;
                }

                char to = ReadSetCharacter();

                items.Add($"{RangeEnd(from)} to {RangeEnd(to)}");
                hasLetters |= char.IsLetter(from) || char.IsLetter(to);
            }
            else
            {
                items.Add(RegexWords.Of(from));
                hasLetters |= char.IsLetter(from);
            }
        }

        // Past the ]
        _at++;

        return (
            RegexWords.Or([.. items.Distinct()])
                + (ignoresCase && hasLetters ? " (in either case)" : string.Empty)
                + except,
            isNot);
    }

    private static string Except((string Items, bool IsNot) set) =>
        set.IsNot ? $", and also {set.Items}" : $", except {set.Items}";

    private static string RangeEnd(char character) =>
        char.IsAsciiLetterOrDigit(character) ? character.ToString() : RegexWords.Of(character);

    private char ReadSetCharacter()
    {
        if (_pattern[_at] != '\\')
        {
            return _pattern[_at++];
        }

        int start = _at++;
        char character = ReadEscapedCharacter();

        Note(RegexTokenKind.SetEscape, start, _at);

        return character;
    }
}
