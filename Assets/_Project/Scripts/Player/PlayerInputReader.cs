// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using UnityEngine.InputSystem;

namespace Vaultlight.Player
{
    /// <summary>
    /// Input System actions for keyboard + mouse and gamepad (GDD 3 controls table), built in code so there is
    /// no generated class to keep in sync. Tests and bots drive the player through <see cref="Bot"/>.
    /// Keyboard: WASD move · Ctrl sneak · C crouch toggle · Shift run · E interact · LMB aim/throw · G EMP.
    /// Gamepad: left stick · B sneak · L3 crouch · LT run · A interact · right stick aim + RT throw · Y EMP.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // read input before anything that uses it this frame (lockpick, interactor)
    public class PlayerInputReader : MonoBehaviour
    {
        public class BotInput
        {
            public Vector2 move;
            public bool sneak, run, interact, throwHeld, emp, crouchToggle;
            public Vector3? aimWorld;
        }

        /// <summary>When set, real devices are ignored and these values are used (tests, demo bot).</summary>
        public BotInput Bot { get; set; }

        InputAction _move, _sneak, _run, _crouch, _interact, _throw, _aim, _emp;
        bool _botInteractPrev, _botThrowPrev, _botEmpPrev, _botCrouchPrev;
        bool _interactDown, _throwDown, _throwUp, _empDown, _crouchDown;
        bool _interactHeld, _throwHeld, _prevThrowHeld;

        public Vector2 Move { get; private set; }
        public bool Sneak { get; private set; }
        public bool Run { get; private set; }
        public bool CrouchPressed => _crouchDown;
        public bool InteractPressed => _interactDown;
        public bool InteractHeld => _interactHeld;
        public bool ThrowHeld => _throwHeld;
        public bool ThrowReleased => _throwUp;
        public bool EmpPressed => _empDown;
        /// <summary>Right stick aim (gamepad); zero when not used.</summary>
        public Vector2 AimStick { get; private set; }
        public bool UsingGamepad { get; private set; }
        public Vector3? BotAim => Bot?.aimWorld;

        void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _sneak = Button("Sneak", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            _run = Button("Run", "<Keyboard>/leftShift", "<Gamepad>/leftTrigger");
            _crouch = Button("Crouch", "<Keyboard>/c", "<Gamepad>/leftStickPress");
            _interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            _throw = Button("Throw", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            _emp = Button("EMP", "<Keyboard>/g", "<Gamepad>/buttonNorth");
            _aim = new InputAction("Aim", InputActionType.Value, "<Gamepad>/rightStick");
        }

        static InputAction Button(string name, params string[] paths)
        {
            var a = new InputAction(name, InputActionType.Button);
            foreach (var p in paths) a.AddBinding(p);
            return a;
        }

        void OnEnable() { foreach (var a in All()) a.Enable(); }
        void OnDisable() { foreach (var a in All()) a.Disable(); }
        void OnDestroy() { foreach (var a in All()) a.Dispose(); }
        InputAction[] All() => new[] { _move, _sneak, _run, _crouch, _interact, _throw, _aim, _emp };

        void Update()
        {
            if (Bot != null)
            {
                Move = Vector2.ClampMagnitude(Bot.move, 1f);
                Sneak = Bot.sneak; Run = Bot.run && !Bot.sneak;
                _interactDown = Bot.interact && !_botInteractPrev; _interactHeld = Bot.interact; _botInteractPrev = Bot.interact;
                _throwDown = Bot.throwHeld && !_botThrowPrev; _throwUp = !Bot.throwHeld && _botThrowPrev; _throwHeld = Bot.throwHeld; _botThrowPrev = Bot.throwHeld;
                _empDown = Bot.emp && !_botEmpPrev; _botEmpPrev = Bot.emp;
                _crouchDown = Bot.crouchToggle && !_botCrouchPrev; _botCrouchPrev = Bot.crouchToggle;
                AimStick = Vector2.zero;
                UsingGamepad = false;
                return;
            }

            Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            Sneak = _sneak.IsPressed();
            Run = _run.IsPressed() && !Sneak;
            _crouchDown = _crouch.WasPressedThisFrame();
            _interactDown = _interact.WasPressedThisFrame();
            _interactHeld = _interact.IsPressed();
            _empDown = _emp.WasPressedThisFrame();
            AimStick = _aim.ReadValue<Vector2>();

            var pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame && (pad.leftStick.ReadValue().sqrMagnitude > 0.04f || AimStick.sqrMagnitude > 0.04f)) UsingGamepad = true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 1f || mouse.leftButton.isPressed)) UsingGamepad = false;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.isPressed) UsingGamepad = false;

            // Gamepad: the right stick shows the aim, RT throws. Mouse: hold LMB to aim, release to throw.
            bool held = _throw.IsPressed();
            _throwHeld = held;
            _throwUp = UsingGamepad ? _throw.WasPressedThisFrame() : (_prevThrowHeld && !held);
            _throwDown = _throw.WasPressedThisFrame();
            _prevThrowHeld = held;
        }
    }
}
