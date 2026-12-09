using Godot;

namespace RackRise.Client;

/// <summary>Ego-Steuerung: WASD laufen, Maus umsehen, E benutzen. Dazu Ego-Arme und Kamerafahrten.</summary>
public partial class Player : CharacterBody3D
{
    private const float WalkSpeed = 2.5f;
    private const float MouseSensitivity = 0.0025f;
    private const float EyeHeight = 1.7f;
    private const float Gravity = 9.8f;
    private const float InteractRange = 2.2f;

    private Camera3D _camera = null!;
    private RayCast3D _ray = null!;

    private Node3D? _arms;
    private AnimationPlayer? _armsAnim;
    private Tween? _cameraTween;
    private bool _cameraAway;
    private float _savedPitch;

    public Camera3D Camera => _camera;

    /// <summary>Trägt der Spieler einen Server? Dann geht er langsamer (docs/features/server-assembly/design.md, Regel 12).</summary>
    public bool Carrying { get; set; }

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

        // Ego-Arme (MODELLE.md: fp_arms mit idle_loop, grab, hold_loop, insert, pull, type_loop, drink, shield_eyes)
        _arms = Models.Spawn("player/fp_arms.glb");
        if (_arms is not null)
        {
            _arms.Position = new Vector3(0, -0.02f, 0);
            _camera.AddChild(_arms);
            _armsAnim = _arms.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            PlayArms("idle_loop");
        }
    }

    /// <summary>Animation der Ego-Arme abspielen; Einmal-Animationen gehen danach in die passende Schleife zurück.</summary>
    public void PlayArms(string animation)
    {
        if (_armsAnim is null || !_armsAnim.HasAnimation(animation)) return;
        _armsAnim.Play(animation);
        if (!animation.EndsWith("_loop"))
            _armsAnim.Queue(Carrying && _armsAnim.HasAnimation("hold_loop") ? "hold_loop" : "idle_loop");
    }

    /// <summary>Getragenes Modell in die rechte Hand (Knoten grip_r) oder vor die Kamera.</summary>
    public void Hold(Node3D? model)
    {
        foreach (var child in GetTree().GetNodesInGroup("held")) child.QueueFree();
        Carrying = model is not null;
        if (model is null)
        {
            PlayArms("idle_loop");
            return;
        }
        model.AddToGroup("held");
        if (_arms is not null && Models.Find(_arms, "grip_r") is { } grip)
        {
            grip.AddChild(model);
            model.Position = new Vector3(-0.15f, 0, -0.1f);
        }
        else
        {
            _camera.AddChild(model);
            model.Position = new Vector3(0, -0.45f, -0.6f);
        }
        PlayArms("hold_loop");
    }

    /// <summary>Kamera in <paramref name="seconds"/> zu einer Ansicht fahren (Monitor, Werkbank-Nahansicht).</summary>
    public void MoveCameraTo(Transform3D target, float seconds = 0.6f)
    {
        _cameraTween?.Kill();
        if (!_cameraAway) _savedPitch = _camera.Rotation.X;
        _cameraAway = true;
        if (_arms is not null) _arms.Visible = false;
        _cameraTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _cameraTween.TweenProperty(_camera, "global_transform", target, seconds);
    }

    /// <summary>Kamera zurück in den Kopf.</summary>
    public void RestoreCamera(float seconds = 0.4f)
    {
        if (!_cameraAway) return;
        _cameraAway = false;
        _cameraTween?.Kill();
        var home = GlobalTransform * new Transform3D(new Basis(Vector3.Right, _savedPitch), new Vector3(0, EyeHeight, 0));
        _cameraTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _cameraTween.TweenProperty(_camera, "global_transform", home, seconds);
        _cameraTween.TweenCallback(Callable.From(() =>
        {
            _camera.Position = new Vector3(0, EyeHeight, 0);
            _camera.Rotation = new Vector3(_savedPitch, 0, 0);
            if (_arms is not null) _arms.Visible = true;
        }));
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
        var speed = WalkSpeed * (Carrying ? (float)Sim.Tuning.CarrySpeedFactor : 1f);
        velocity.X = direction.X * speed;
        velocity.Z = direction.Z * speed;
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
