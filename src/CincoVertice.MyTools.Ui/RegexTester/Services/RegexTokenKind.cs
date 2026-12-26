namespace CincoVertice.MyTools.Ui.RegexTester.Services;

internal enum RegexTokenKind
{
    /// <summary>A character that's only text, as { with no count in it.</summary>
    Text,

    /// <summary>. ^ or $.</summary>
    Sign,

    /// <summary>A \ and what goes with it, outside [ ].</summary>
    Escape,

    /// <summary>\1, \k&lt;name&gt; and the like.</summary>
    Reference,

    /// <summary>( to its ), whatever its kind.</summary>
    Group,

    /// <summary>(?i) and the like, on their own.</summary>
    Options,

    /// <summary>(?#...).</summary>
    Comment,

    /// <summary>A part that has a count after it, without the count.</summary>
    Counted,

    /// <summary>[ to its ].</summary>
    Set,

    /// <summary>A \ and what goes with it, inside [ ].</summary>
    SetEscape,

    /// <summary>A ] or - that's only text where it is in [ ].</summary>
    SetText,

    /// <summary>The -[ that takes characters out of a [ ].</summary>
    SetSubtraction,
}
