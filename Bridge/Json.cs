using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CloverMod.Bridge
{
    /// <summary>
    /// A small JSON writer for the catalogs and results the plugin publishes. Unity's Mono profile has no
    /// System.Text.Json, and the menu side parses these with System.Text.Json.
    /// </summary>
    internal sealed class Json
    {
        private readonly StringBuilder text = new StringBuilder(256);
        private bool needComma;

        public Json BeginArray()
        {
            Separate();
            text.Append('[');
            needComma = false;
            return this;
        }

        public Json EndArray()
        {
            text.Append(']');
            needComma = true;
            return this;
        }

        public Json BeginObject()
        {
            Separate();
            text.Append('{');
            needComma = false;
            return this;
        }

        public Json EndObject()
        {
            text.Append('}');
            needComma = true;
            return this;
        }

        public Json Field(string name, string value)
        {
            Name(name);
            String(value);
            needComma = true;
            return this;
        }

        public Json Field(string name, bool value)
        {
            Name(name);
            text.Append(value ? "true" : "false");
            needComma = true;
            return this;
        }

        public Json Field(string name, long value)
        {
            Name(name);
            text.Append(value.ToString(CultureInfo.InvariantCulture));
            needComma = true;
            return this;
        }

        public override string ToString() => text.ToString();

        /// <summary>{"key":"value",...} from a dictionary, keys sorted for a stable text.</summary>
        public static string Object(IDictionary<string, string> values)
        {
            List<string> keys = new List<string>(values.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            Json json = new Json().BeginObject();
            foreach (string key in keys)
            {
                json.Field(key, values[key]);
            }

            return json.EndObject().ToString();
        }

        private void Name(string name)
        {
            Separate();
            String(name);
            text.Append(':');
            needComma = false;
        }

        private void Separate()
        {
            if (needComma)
            {
                text.Append(',');
            }
        }

        private void String(string value)
        {
            text.Append('"');
            foreach (char c in value ?? string.Empty)
            {
                switch (c)
                {
                    case '"': text.Append("\\\""); break;
                    case '\\': text.Append("\\\\"); break;
                    case '\n': text.Append("\\n"); break;
                    case '\r': text.Append("\\r"); break;
                    case '\t': text.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            text.Append(c);
                        }

                        break;
                }
            }

            text.Append('"');
        }
    }
}
