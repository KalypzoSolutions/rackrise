namespace RackRise.Client.Desktop;

public partial class GaragixDesktop
{
    /// <summary>
    /// Daumentasten (D-024): im Browser und in „Dateien“ zurück/vor. Gibt false zurück, wenn das aktive Fenster nichts damit anfängt;
    /// dann verlässt Maus 4 den Desktop.
    /// </summary>
    public bool Navigate(bool back)
    {
        var active = Windows.LastOrDefault(w => w.Visible && !w.PoppedOut);
        return active?.Content switch
        {
            BrowserApp browser => browser.Navigate(back) || true, // im Browser nie aus Versehen aufstehen
            FilesApp files => !back || files.NavigateBack() || true,
            _ => false,
        };
    }
}
