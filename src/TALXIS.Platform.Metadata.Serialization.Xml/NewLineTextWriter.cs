using System.Text;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// Writes every LF it receives as the given line break and passes everything else through unchanged.
/// </summary>
internal sealed class NewLineTextWriter : TextWriter
{
    private readonly TextWriter _inner;
    private readonly string _newLine;

    public NewLineTextWriter(TextWriter inner, string newLine)
        : base(inner.FormatProvider)
    {
        _inner = inner;
        _newLine = newLine;
    }

    public override Encoding Encoding => _inner.Encoding;

    public override void Write(char value)
    {
        if (value == '\n') _inner.Write(_newLine);
        else _inner.Write(value);
    }

    public override void Write(char[] buffer, int index, int count)
    {
        var start = index;
        var end = index + count;
        for (var i = index; i < end; i++)
        {
            if (buffer[i] != '\n') continue;
            _inner.Write(buffer, start, i - start);
            _inner.Write(_newLine);
            start = i + 1;
        }

        _inner.Write(buffer, start, end - start);
    }

    public override void Write(string? value)
    {
        if (value != null) _inner.Write(value.Replace("\n", _newLine));
    }

    public override void Flush() => _inner.Flush();
}
