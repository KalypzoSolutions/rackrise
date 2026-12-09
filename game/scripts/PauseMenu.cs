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
        box.AddChild(Ui.Button("Speichern", _save));
        _newGameButton = Ui.Button("Neues Spiel", OnNewGame);
        box.AddChild(_newGameButton);
        box.AddChild(Ui.Button("Speichern und beenden", _quit));
        box.AddChild(Ui.Label("Das Spiel speichert auch automatisch alle 30 Sekunden.", Ui.Muted));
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
