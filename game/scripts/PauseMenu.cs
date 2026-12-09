using Godot;

namespace RackRise.Client;

/// <summary>Esc-Menü: Weiter, Speichern, Neues Spiel, Beenden. Solange es offen ist, steht die Zeit still.</summary>
public partial class PauseMenu : Control
{
    private readonly Action _resume;
    private readonly Action _save;
    private readonly Action _newGame;
    private readonly Action _quit;
    private Button _newGameButton = null!;
    private bool _confirmNewGame;

    public PauseMenu(Action resume, Action save, Action newGame, Action quit)
    {
        (_resume, _save, _newGame, _quit) = (resume, save, newGame, quit);
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.55f), AnchorRight = 1, AnchorBottom = 1 });

        Theme = Ui.Theme;
        var (root, box) = Ui.Dialog("Pause", 360);
        AddChild(root);
        box.AddChild(Ui.Button("Weiter", _resume));
        box.AddChild(Ui.Button("Speichern", _save, icon: "hud/save"));
        _newGameButton = Ui.Button("Neues Spiel", OnNewGame);
        box.AddChild(_newGameButton);
        box.AddChild(Ui.Button("Speichern und beenden", _quit, icon: "os/shutdown"));
        box.AddChild(new HSeparator());
        box.AddChild(Ui.IconLabel("settings/graphics", "Grafik"));
        box.AddChild(Choice("Kantenglättung", GraphicsSettings.MsaaNames, GraphicsSettings.Msaa, i => GraphicsSettings.Msaa = i));
        box.AddChild(Choice("Schatten", GraphicsSettings.ShadowNames, GraphicsSettings.Shadows, i => GraphicsSettings.Shadows = i));
        box.AddChild(Choice("Licht & Spiegelungen", GraphicsSettings.QualityNames, GraphicsSettings.Quality, i => GraphicsSettings.Quality = i));
        var full = new CheckButton { Text = "Vollbild", ButtonPressed = GraphicsSettings.Fullscreen };
        full.Toggled += on => Change(() => GraphicsSettings.Fullscreen = on);
        box.AddChild(full);
        box.AddChild(Ui.Button("Grafik niedrig (schwacher Rechner)", () =>
        {
            Change(GraphicsSettings.Low);
            Ui.Clear(this);
            _confirmNewGame = false; // Rückfrage für „Neues Spiel“ gilt nach dem Neuaufbau wieder
            _Ready(); // Auswahl neu anzeigen
        }));
        box.AddChild(Ui.Label("Das Spiel speichert auch automatisch alle 30 Sekunden.", Ui.Muted));
    }

    private void Change(Action set)
    {
        set();
        GraphicsSettings.Apply(GetViewport());
        GraphicsSettings.Save();
    }

    private Control Choice(string label, string[] names, int selected, Action<int> set)
    {
        var row = new HBoxContainer();
        row.AddChild(Ui.Label(label, wrap: false));
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var options = new OptionButton();
        foreach (var name in names) options.AddItem(name);
        options.Selected = selected;
        options.ItemSelected += i => Change(() => set((int)i));
        row.AddChild(options);
        return row;
    }

    private void OnNewGame()
    {
        if (!_confirmNewGame)
        {
            _confirmNewGame = true;
            _newGameButton.Text = "Wirklich? Der Spielstand ist dann weg!";
            _newGameButton.Modulate = Ui.Bad;
            return;
        }
        _newGame();
    }
}
