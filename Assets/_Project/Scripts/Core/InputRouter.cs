using UnityEngine;
using UnityEngine.InputSystem;

namespace VelocityX.Core
{
    /// <summary>
    /// Unified input layer: Keyboard/Mouse, Gamepad (Input System), multi-touch UI,
    /// and optional phone gyro/tilt steering. Touch values are overwritten every frame by
    /// TouchControls; analog sources are combined deterministically.
    /// </summary>
    public struct InputState
    {
        public float Throttle;
        public float Brake;
        public float Steer;
        public float Handbrake;
        public float Nitro;
        public float LookX;
        public float LookY;
        public bool Horn;
        public bool Rewind;
        public bool Reset;
        public bool Photo;
        public bool CameraCycle;
        public bool QuickSwitch;
    }

    public sealed class InputRouter : IService, ServiceLocator.ITickable
    {
        private InputAction _steerLeft, _steerRight, _steerStick;
        private InputAction _throttleKey, _throttleTrigger;
        private InputAction _brakeKey, _brakeTrigger;
        private InputAction _handbrake, _nitro, _rewind, _reset, _camera, _pause, _photo, _horn, _look, _quickSwitch;
        private readonly InputState _state = new InputState();

        // Touch axes supplied by TouchControls.
        public float TouchSteer { get; set; }
        public float TouchThrottle { get; set; }
        public float TouchBrake { get; set; }
        public bool TouchHandbrake { get; set; }
        public bool TouchNitro { get; set; }
        public bool TouchRewind { get; set; }
        public bool TouchReset { get; set; }

        private bool _pausePressed;
        private bool _tiltEnabled;
        private bool _invertTilt;
        private float _steerSensitivity = 1f;
        private float _tiltCalibration;
        private float _tiltSteer;
        private bool _gyroReady;

        public int Priority => -70;
        public InputState State => _state;
        public bool TiltEnabled { get => _tiltEnabled; set => SetTilt(value); }

        public void Initialize()
        {
            var settings = ServiceLocator.Get<VelocityX.Save.SaveManager>()?.Settings;
            if (settings != null)
            {
                _steerSensitivity = Mathf.Clamp(settings.SteeringSensitivity, 0.4f, 2f);
                _invertTilt = settings.InvertTilt;
                _tiltEnabled = settings.TiltSteering;
            }

            _steerLeft = Button("SteerLeft", "<Keyboard>/a", "<Keyboard>/left", "<Gamepad>/dpad/left");
            _steerRight = Button("SteerRight", "<Keyboard>/d", "<Keyboard>/right", "<Gamepad>/dpad/right");
            _steerStick = Axis("SteerStick", "<Gamepad>/leftStick/x");
            _throttleKey = Button("Throttle", "<Keyboard>/w", "<Keyboard>/up");
            _throttleTrigger = Axis("ThrottleTrigger", "<Gamepad>/rightTrigger");
            _brakeKey = Button("Brake", "<Keyboard>/s", "<Keyboard>/down");
            _brakeTrigger = Axis("BrakeTrigger", "<Gamepad>/leftTrigger");
            _handbrake = Button("Handbrake", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            _nitro = Button("Nitro", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/buttonWest");
            _rewind = Button("Rewind", "<Keyboard>/r", "<Gamepad>/select");
            _reset = Button("Reset", "<Keyboard>/backspace", "<Gamepad>/start");
            _camera = Button("Camera", "<Keyboard>/c", "<Gamepad>/rightShoulder");
            _pause = Button("Pause", "<Keyboard>/escape", "<Keyboard>/p", "<Gamepad>/start");
            _photo = Button("Photo", "<Keyboard>/f2");
            _horn = Button("Horn", "<Keyboard>/h", "<Gamepad>/buttonNorth");
            _quickSwitch = Button("QuickSwitch", "<Keyboard>/v", "<Gamepad>/buttonEast");
            _look = Axis2D("Look", "<Mouse>/delta", "<Gamepad>/rightStick");
            _pause.performed += OnPausePerformed;
        }

        private static InputAction Button(string name, params string[] bindings)
        {
            var a = new InputAction(name, InputActionType.Button);
            for (int i = 0; i < bindings.Length; i++) a.AddBinding(bindings[i]);
            a.Enable();
            return a;
        }

        private static InputAction Axis(string name, string binding)
        {
            var a = new InputAction(name, InputActionType.Value, binding);
            a.Enable();
            return a;
        }

        private static InputAction Axis2D(string name, string binding1, string binding2)
        {
            var a = new InputAction(name, InputActionType.Value);
            a.AddBinding(binding1);
            a.AddBinding(binding2);
            a.Enable();
            return a;
        }

        private void OnPausePerformed(InputAction.CallbackContext ctx) => _pausePressed = true;
        public bool ConsumePausePressed()
        {
            bool v = _pausePressed;
            _pausePressed = false;
            return v;
        }

        private void SetTilt(bool enabled)
        {
            _tiltEnabled = enabled;
            if (enabled && Input.gyro != null)
            {
                Input.gyro.enabled = true;
                _gyroReady = true;
                CalibrateTilt();
            }
            else _tiltSteer = 0f;
        }

        public void CalibrateTilt()
        {
            if (Input.gyro != null)
            {
                Input.gyro.enabled = true;
                Vector3 e = Input.gyro.eulerAngles;
                _tiltCalibration = e.z;
                _gyroReady = true;
            }
        }

        public void SetSettings(float sensitivity, bool tilt, bool invertTilt)
        {
            _steerSensitivity = Mathf.Clamp(sensitivity, 0.4f, 2f);
            _invertTilt = invertTilt;
            TiltEnabled = tilt;
        }

        public void Shutdown()
        {
            if (_pause != null) _pause.performed -= OnPausePerformed;
            InputAction[] all = { _steerLeft, _steerRight, _steerStick, _throttleKey, _throttleTrigger,
                _brakeKey, _brakeTrigger, _handbrake, _nitro, _rewind, _reset, _camera, _pause, _photo, _horn, _look, _quickSwitch };
            for (int i = 0; i < all.Length; i++) all[i]?.Disable();
        }

        public void OnTick(float dt)
        {
            float steer = (_steerRight?.IsPressed() == true ? 1f : 0f)
                        - (_steerLeft?.IsPressed() == true ? 1f : 0f)
                        + (_steerStick?.ReadValue<float>() ?? 0f)
                        + TouchSteer;

            if (_tiltEnabled && _gyroReady && Input.gyro != null)
            {
                float roll = MathUtil.WrapAngle(Input.gyro.eulerAngles.z - _tiltCalibration);
                float tilt = Mathf.Clamp(roll / 28f, -1f, 1f);
                if (_invertTilt) tilt = -tilt;
                _tiltSteer = Mathf.Lerp(_tiltSteer, tilt, Mathf.Clamp01(dt * 8f));
                steer += _tiltSteer;
            }

            _state.Steer = Mathf.Clamp(steer * _steerSensitivity, -1f, 1f);
            _state.Throttle = Mathf.Clamp01(Mathf.Max(
                _throttleKey?.IsPressed() == true ? 1f : 0f,
                Mathf.Max(_throttleTrigger?.ReadValue<float>() ?? 0f, TouchThrottle)));
            _state.Brake = Mathf.Clamp01(Mathf.Max(
                _brakeKey?.IsPressed() == true ? 1f : 0f,
                Mathf.Max(_brakeTrigger?.ReadValue<float>() ?? 0f, TouchBrake)));
            _state.Handbrake = (_handbrake?.IsPressed() == true || TouchHandbrake) ? 1f : 0f;
            _state.Nitro = (_nitro?.IsPressed() == true || TouchNitro) ? 1f : 0f;
            _state.Rewind = (_rewind?.IsPressed() == true || TouchRewind);
            _state.Reset = (_reset?.IsPressed() == true || TouchReset);
            _state.CameraCycle = _camera?.WasPressedThisFrame() == true;
            _state.Photo = _photo?.WasPressedThisFrame() == true;
            _state.QuickSwitch = _quickSwitch?.WasPressedThisFrame() == true;
            _state.Horn = _horn?.IsPressed() == true;
            Vector2 look = _look?.ReadValue<Vector2>() ?? Vector2.zero;
            _state.LookX = look.x;
            _state.LookY = look.y;
        }
    }
}
