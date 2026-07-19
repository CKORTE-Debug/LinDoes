namespace LinDoes.MigrationAssistant.Core;

public sealed class VdfObject
{
    public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, VdfObject> Objects { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class FocusedValveDataParser
{
    public static VdfObject Parse(string text)
    {
        VdfTokenizer tokenizer = new(text);
        VdfObject root = new();
        ParseInto(root, tokenizer, stopAtBrace: false);
        return root;
    }

    private static void ParseInto(VdfObject target, VdfTokenizer tokenizer, bool stopAtBrace)
    {
        while (tokenizer.TryRead(out string? readToken))
        {
            string token = readToken!;
            if (token == "}")
            {
                if (stopAtBrace)
                {
                    return;
                }

                throw new FormatException("Unexpected closing brace in Valve metadata.");
            }

            if (!tokenizer.TryRead(out string? readNext))
            {
                throw new FormatException("Missing value or object after Valve metadata key.");
            }

            string next = readNext!;
            if (next == "{")
            {
                VdfObject child = new();
                ParseInto(child, tokenizer, stopAtBrace: true);
                target.Objects[token] = child;
            }
            else if (next == "}")
            {
                throw new FormatException("Missing value before closing brace in Valve metadata.");
            }
            else
            {
                target.Values[token] = next;
            }
        }

        if (stopAtBrace)
        {
            throw new FormatException("Unclosed object in Valve metadata.");
        }
    }

    private sealed class VdfTokenizer(string text)
    {
        private int position;

        public bool TryRead(out string? token)
        {
            SkipWhitespaceAndComments();
            if (position >= text.Length)
            {
                token = null;
                return false;
            }

            char current = text[position];
            if (current is '{' or '}')
            {
                position++;
                token = current.ToString();
                return true;
            }

            if (current == '"')
            {
                token = ReadQuoted();
                return true;
            }

            int start = position;
            while (position < text.Length && !char.IsWhiteSpace(text[position]) && text[position] is not '{' and not '}')
            {
                position++;
            }

            token = text[start..position];
            return true;
        }

        private string ReadQuoted()
        {
            position++;
            System.Text.StringBuilder builder = new();
            while (position < text.Length)
            {
                char current = text[position++];
                if (current == '"')
                {
                    return builder.ToString();
                }

                if (current == '\\' && position < text.Length)
                {
                    builder.Append(text[position++]);
                }
                else
                {
                    builder.Append(current);
                }
            }

            throw new FormatException("Unclosed quoted string in Valve metadata.");
        }

        private void SkipWhitespaceAndComments()
        {
            while (position < text.Length)
            {
                if (char.IsWhiteSpace(text[position]))
                {
                    position++;
                    continue;
                }

                if (position + 1 < text.Length && text[position] == '/' && text[position + 1] == '/')
                {
                    position += 2;
                    while (position < text.Length && text[position] != '\n')
                    {
                        position++;
                    }
                    continue;
                }

                break;
            }
        }
    }
}
