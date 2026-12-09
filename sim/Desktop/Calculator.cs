using System.Globalization;

namespace RackRise.Sim.Desktop;

/// <summary>
/// Rechner-App am Admin-PC (docs/features/admin-desktop/design.md Regel 8): verhält sich wie ein gewöhnlicher Taschenrechner.
/// Ziffern, Komma, + − × ÷, = (nochmal = wiederholt die letzte Rechnung), %, ±, Rücktaste, CE (Eingabe), C (alles).
/// </summary>
public sealed class Calculator
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private decimal? _left;
    private char? _op;
    private decimal _lastRight;
    private char? _lastOp;
    private string _entry = "0";
    private bool _fresh = true; // nächste Ziffer beginnt eine neue Zahl
    private bool _pending; // Eingabe (auch ein %-Ergebnis) wartet noch auf die offene Rechnung

    /// <summary>Anzeige, z. B. "1.234,5" oder eine Fehlermeldung.</summary>
    public string Display { get; private set; } = "0";

    /// <summary>Kleine Zeile darüber, z. B. "12 +".</summary>
    public string Expression { get; private set; } = "";

    public bool HasError { get; private set; }

    /// <summary>Eine Taste: "0"–"9", ",", "+", "-", "*", "/", "=", "%", "±", "⌫", "CE", "C".</summary>
    public void Press(string key)
    {
        if (HasError && key != "C" && key != "CE") return;
        switch (key)
        {
            case "C": Reset(); return;
            case "CE": _entry = "0"; _fresh = true; _pending = true; HasError = false; Show(); return;
            case "⌫":
                if (_fresh) return;
                _entry = _entry.Length > 1 ? _entry[..^1] : "0";
                if (_entry == "-") _entry = "0";
                break;
            case ",":
                if (_fresh) { _entry = "0"; _fresh = false; }
                if (!_entry.Contains(',')) _entry += ",";
                _pending = true;
                break;
            case "±":
                if (_entry != "0") _entry = _entry.StartsWith('-') ? _entry[1..] : "-" + _entry;
                _pending = true;
                break;
            case "%":
                // Wie üblich: Prozent vom linken Wert (50 + 10 % = 55), ohne linken Wert geteilt durch 100.
                var percent = _left is { } l && _op is '+' or '-' ? Compute(l, '*', Entry / 100) : Entry / 100;
                if (percent is null) return;
                Set(percent.Value);
                _pending = true;
                return;
            case "+" or "-" or "*" or "/":
                if (_op is not null && _pending) Apply();
                else if (_op is null) _left = Entry;
                if (HasError) return;
                _op = key[0];
                _fresh = true;
                _pending = false;
                Expression = $"{Format(_left ?? 0)} {Symbol(_op.Value)}";
                return;
            case "=":
                if (_op is not null)
                {
                    _lastRight = Entry;
                    _lastOp = _op;
                    var left = _left ?? 0;
                    Apply();
                    if (!HasError) Expression = $"{Format(left)} {Symbol(_lastOp.Value)} {Format(_lastRight)} =";
                }
                else if (_lastOp is { } op)
                {
                    // nochmal „=“: letzte Rechnung mit dem Ergebnis wiederholen
                    var left = Entry;
                    var r = Compute(left, op, _lastRight);
                    if (r is null) return;
                    Expression = $"{Format(left)} {Symbol(op)} {Format(_lastRight)} =";
                    Set(r.Value);
                }
                _op = null;
                _left = null;
                _fresh = true;
                _pending = false;
                return;
            default:
                if (key.Length != 1 || !char.IsAsciiDigit(key[0])) return;
                if (_fresh) { _entry = "0"; _fresh = false; }
                if (_entry.Replace("-", "").Replace(",", "").Length >= 16) return;
                _entry = _entry == "0" ? key : _entry == "-0" ? "-" + key : _entry + key;
                _pending = true;
                break;
        }
        Show();
    }

    private decimal Entry => decimal.Parse(_entry, German);

    private void Apply()
    {
        var r = Compute(_left ?? 0, _op!.Value, Entry);
        if (r is null) return;
        _left = r;
        Set(r.Value);
        _fresh = true;
    }

    private decimal? Compute(decimal a, char op, decimal b)
    {
        try
        {
            return op switch
            {
                '+' => a + b,
                '-' => a - b,
                '*' => a * b,
                _ when b == 0 => Error("Nicht durch null teilbar. Auch nicht in der Garage."),
                _ => a / b,
            };
        }
        catch (OverflowException)
        {
            return Error("Überlauf. So viel Geld verdienst du nie.");
        }
    }

    private decimal? Error(string text)
    {
        HasError = true;
        Display = text;
        Expression = "";
        _op = null;
        _left = null;
        _lastOp = null;
        _entry = "0";
        _fresh = true;
        return null;
    }

    private void Set(decimal value)
    {
        _entry = Math.Round(value, 10).ToString("0.##########", German);
        _fresh = true;
        Show();
    }

    private void Show()
    {
        var negative = _entry.StartsWith('-');
        var parts = _entry.TrimStart('-').Split(',');
        var whole = long.TryParse(parts[0], out var w) ? w.ToString("#,0", German) : parts[0];
        Display = (negative ? "-" : "") + whole + (parts.Length > 1 ? "," + parts[1] : "");
    }

    private void Reset()
    {
        _left = null;
        _op = null;
        _lastOp = null;
        _entry = "0";
        _fresh = true;
        _pending = false;
        HasError = false;
        Expression = "";
        Display = "0";
    }

    private static string Format(decimal v) => Math.Round(v, 10).ToString("#,0.##########", German);

    private static string Symbol(char op) => op switch { '*' => "×", '/' => "÷", '-' => "−", _ => "+" };
}
