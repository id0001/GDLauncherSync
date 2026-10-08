using System.Text;
using System.Globalization;

namespace GDLauncherSync.Logging;

public sealed class LogCapture : IDisposable
{
    private readonly TextWriter _originalOut;
    private readonly TextWriter _originalError;
    private readonly StreamWriter _logWriter;
    private readonly object _writeLock = new();

    private LogCapture(string path)
    {
        _originalOut = Console.Out;
        _originalError = Console.Error;
        _logWriter = new StreamWriter(
            new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
            new UTF8Encoding(false))
        {
            AutoFlush = true
        };
        var plainTextLogWriter = new PlainTextWriter(_logWriter);

        Console.SetOut(new TeeTextWriter(_originalOut, plainTextLogWriter, _writeLock));
        Console.SetError(new TeeTextWriter(_originalError, plainTextLogWriter, _writeLock));
    }

    public static LogCapture Start()
    {
        var directory = Path.Combine(Path.GetTempPath(), "gdsync");
        Directory.CreateDirectory(directory);

        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff", CultureInfo.InvariantCulture);
        return new LogCapture(Path.Combine(directory, $"{timestamp}.log"));
    }

    public void Dispose()
    {
        Console.SetOut(_originalOut);
        Console.SetError(_originalError);
        _logWriter.Dispose();
    }

    private sealed class PlainTextWriter(TextWriter writer) : TextWriter
    {
        private AnsiState _state;
        private bool _carriageReturn;

        public override Encoding Encoding => writer.Encoding;

        public override void Flush() => writer.Flush();

        public override void Write(char value)
        {
            Span<char> character = stackalloc char[1];
            character[0] = value;
            Write(character);
        }

        public override void Write(char[] buffer, int index, int count) =>
            Write(buffer.AsSpan(index, count));

        public override void Write(ReadOnlySpan<char> buffer)
        {
            var plainText = new StringBuilder(buffer.Length);
            foreach (var character in buffer)
                Process(character, plainText);

            if (plainText.Length > 0)
                writer.Write(plainText.ToString());
        }

        public override void Write(string? value)
        {
            if (value is not null)
                Write(value.AsSpan());
        }

        public override void WriteLine() => Write(Environment.NewLine);

        public override void WriteLine(string? value)
        {
            Write(value);
            Write(Environment.NewLine);
        }

        private void Process(char character, StringBuilder plainText)
        {
            switch (_state)
            {
                case AnsiState.Escape:
                    _state = character switch
                    {
                        '[' => AnsiState.Csi,
                        ']' or 'P' or 'X' or '^' or '_' => AnsiState.String,
                        _ => AnsiState.Text
                    };
                    return;
                case AnsiState.Csi:
                    if (character is >= '\x40' and <= '\x7e')
                        _state = AnsiState.Text;
                    return;
                case AnsiState.String:
                    if (character is '\x07' or '\x9c')
                        _state = AnsiState.Text;
                    else if (character == '\x1b')
                        _state = AnsiState.StringEscape;
                    return;
                case AnsiState.StringEscape:
                    if (character == '\\')
                        _state = AnsiState.Text;
                    else if (character != '\x1b')
                        _state = AnsiState.String;
                    return;
            }

            if (_carriageReturn)
            {
                _carriageReturn = false;
                if (character == '\n')
                    return;
            }

            if (character == '\x1b')
            {
                _state = AnsiState.Escape;
                return;
            }

            if (character == '\x9b')
            {
                _state = AnsiState.Csi;
                return;
            }

            if (character is '\x9d' or '\x90' or '\x98' or '\x9e' or '\x9f')
            {
                _state = AnsiState.String;
                return;
            }

            if (character == '\r')
            {
                plainText.Append(Environment.NewLine);
                _carriageReturn = true;
                return;
            }

            if (char.IsControl(character) && character is not '\n' and not '\t')
                return;

            plainText.Append(character);
        }

        private enum AnsiState
        {
            Text,
            Escape,
            Csi,
            String,
            StringEscape
        }
    }

    private sealed class TeeTextWriter(TextWriter consoleWriter, TextWriter logWriter, object writeLock)
        : TextWriter
    {
        public override Encoding Encoding => consoleWriter.Encoding;

        public override void Flush()
        {
            lock (writeLock)
            {
                consoleWriter.Flush();
                logWriter.Flush();
            }
        }

        public override void Write(char value)
        {
            lock (writeLock)
            {
                consoleWriter.Write(value);
                logWriter.Write(value);
            }
        }

        public override void Write(string? value)
        {
            lock (writeLock)
            {
                consoleWriter.Write(value);
                logWriter.Write(value);
            }
        }

        public override void WriteLine()
        {
            lock (writeLock)
            {
                consoleWriter.WriteLine();
                logWriter.WriteLine();
            }
        }

        public override void WriteLine(string? value)
        {
            lock (writeLock)
            {
                consoleWriter.WriteLine(value);
                logWriter.WriteLine(value);
            }
        }
    }
}
