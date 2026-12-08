using Godot;

namespace RackRise.Client;

/// <summary>Ego-Steuerung: WASD laufen, Maus umsehen, E benutzen.</summary>
public partial class Player : CharacterBody3D
{
    private const float WalkSpeed = 2.5f;
    private const float MouseSensitivity = 0.0025f;
    private const float EyeHeight = 1.7f;
    private const float Gravity = 9.8f;
    private const float InteractRange = 2.2f;

    private Camera3D _camera = null!;
    private RayCast3D _ray = null!;

    /// <summary>Wenn false, ignoriert der Spieler Eingaben (ein Fenster ist offen).</summary>
    public bool ControlsEnabled { get; set; } = true;

    /// <summary>Kennung des Objekts, auf das der Spieler gerade schaut (Meta "interact"), sonst null.</summary>
    public string? FocusedInteractable { get; private set; }

    public override void _Ready()
    {
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.8f },
            Position = new Vector3(0, 0.9f, 0),
        });

        _camera = new Camera3D { Position = new Vector3(0, EyeHeight, 0), Current = true, Fov = 75 };
        AddChild(_camera);

        _ray = new RayCast3D { TargetPosition = new Vector3(0, 0, -InteractRange), CollideWithBodies = true };
        _ray.AddException(this);
        _camera.AddChild(_ray);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!ControlsEnabled) return;
        if (@event is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            RotateY(-motion.Relative.X * MouseSensitivity);
            var pitch = Mathf.Clamp(_camera.Rotation.X - motion.Relative.Y * MouseSensitivity, -1.4f, 1.4f);
            _camera.Rotation = new Vector3(pitch, 0, 0);
        }
        else if (@event is InputEventMouseButton { Pressed: true } && Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var input = Vector2.Zero;
        if (ControlsEnabled)
        {
            if (Input.IsKeyPressed(Key.W)) input.Y -= 1;
            if (Input.IsKeyPressed(Key.S)) input.Y += 1;
            if (Input.IsKeyPressed(Key.A)) input.X -= 1;
            if (Input.IsKeyPressed(Key.D)) input.X += 1;
        }

        var direction = (Transform.Basis * new Vector3(input.X, 0, input.Y)).Normalized();
        var velocity = Velocity;
        velocity.X = direction.X * WalkSpeed;
        velocity.Z = direction.Z * WalkSpeed;
        velocity.Y = IsOnFloor() ? 0 : velocity.Y - Gravity * (float)delta;
        Velocity = velocity;
        MoveAndSlide();

        FocusedInteractable = _ray.IsColliding() && _ray.GetCollider() is Node node && node.HasMeta("interact")
            ? node.GetMeta("interact").AsString()
            : null;
    }

    /// <summary>Blick auf einen Punkt richten (für Screenshots und Tests).</summary>
    public void LookAtPoint(Vector3 target)
    {
        var eye = GlobalPosition + new Vector3(0, EyeHeight, 0);
        var flat = new Vector3(target.X - eye.X, 0, target.Z - eye.Z);
        Rotation = new Vector3(0, Mathf.Atan2(-flat.X, -flat.Z), 0);
        _camera.Rotation = new Vector3(Mathf.Atan2(target.Y - eye.Y, flat.Length()), 0, 0);
    }
}
