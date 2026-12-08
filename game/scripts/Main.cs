using Godot;
using RackRise.Sim;

namespace RackRise.Game;

/// <summary>
/// Greybox-Garage. Die Szene wird komplett per Code aufgebaut (siehe CLAUDE.md).
/// </summary>
public partial class Main : Node3D
{
    private static readonly Vector3 GarageSize = new(6f, 2.6f, 6f);

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.08f, 0.09f, 0.11f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.6f, 0.6f, 0.65f),
            },
        });

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0f), ShadowEnabled = true });

        AddBox("Boden", new Vector3(GarageSize.X, 0.1f, GarageSize.Z), new Vector3(0f, -0.05f, 0f), new Color(0.35f, 0.35f, 0.35f));
        AddBox("Rückwand", new Vector3(GarageSize.X, GarageSize.Y, 0.1f), new Vector3(0f, GarageSize.Y / 2f, -GarageSize.Z / 2f), new Color(0.5f, 0.5f, 0.52f));
        AddBox("Werkbank", new Vector3(1.8f, 0.9f, 0.7f), new Vector3(-1.5f, 0.45f, -2.5f), new Color(0.55f, 0.4f, 0.25f));
        AddBox("Regal", new Vector3(1.0f, 1.8f, 0.5f), new Vector3(1.8f, 0.9f, -2.6f), new Color(0.3f, 0.3f, 0.32f));
        AddBox("Admin-PC", new Vector3(0.5f, 0.4f, 0.1f), new Vector3(-1.5f, 1.1f, -2.7f), new Color(0.1f, 0.1f, 0.1f));

        AddChild(new Camera3D { Position = new Vector3(0f, 1.7f, 2.5f), RotationDegrees = new Vector3(-12f, 0f, 0f), Current = true });

        var hud = new CanvasLayer();
        hud.AddChild(new Label
        {
            Text = $"{GameInfo.Title} · Kasse: {GameInfo.StartingCashEuro} €",
            Position = new Vector2(16f, 12f),
        });
        AddChild(hud);

        GD.Print($"{GameInfo.Title}: Garage geladen.");
    }

    private void AddBox(string name, Vector3 size, Vector3 position, Color color)
    {
        AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = new BoxMesh { Size = size },
            Position = position,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color },
        });
    }
}
