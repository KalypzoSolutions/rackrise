using Godot;

namespace RackRise.Client;

/// <summary>Spielstand-Datei im Godot-Benutzerordner (user://). Schreibt atomar, damit ein Absturz nichts zerstört.</summary>
public static class SaveSystem
{
    public static string SavePath => ProjectSettings.GlobalizePath("user://savegame.json");
    private static string BrokenPath => ProjectSettings.GlobalizePath("user://savegame.kaputt.json");

    /// <summary>Lädt den Spielstand oder startet neu. <paramref name="notice"/> erklärt, was passiert ist.</summary>
    public static Sim.Game LoadOrNew(out string notice)
    {
        if (!File.Exists(SavePath))
        {
            notice = "Neues Spiel. Viel Erfolg in der Garage!";
            return Sim.Game.NewGame();
        }

        try
        {
            var game = Sim.Game.FromSaveJson(File.ReadAllText(SavePath));
            notice = "Spielstand geladen.";
            return game;
        }
        catch (Exception e) when (e is InvalidDataException or IOException)
        {
            File.Copy(SavePath, BrokenPath, overwrite: true);
            GD.PushWarning($"Spielstand konnte nicht geladen werden: {e.Message}");
            notice = $"Spielstand kaputt ({e.Message}). Gesichert als savegame.kaputt.json, neues Spiel gestartet.";
            return Sim.Game.NewGame();
        }
    }

    public static void Save(Sim.Game game)
    {
        var temp = SavePath + ".tmp";
        File.WriteAllText(temp, game.ToSaveJson());
        File.Move(temp, SavePath, overwrite: true);
    }

    public static void Delete()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
    }
}
