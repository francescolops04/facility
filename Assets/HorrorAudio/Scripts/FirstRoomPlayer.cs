using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorAudio
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstRoomPlayer : MonoBehaviour
    {
        public Transform view;
        public float speed = 2.4f;
        public float sensitivity = 0.085f;
        public bool frozen;
        internal bool menuManaged;
        internal bool ViewBob => bob;
        internal void SetPreferences(float value, bool oscillation)
        {
            sensitivity=Mathf.Clamp(value,.035f,.22f);bob=oscillation;
            PlayerPrefs.SetFloat("MouseSensitivity",sensitivity);PlayerPrefs.SetInt("ViewBob",bob?1:0);
        }
        float pitch, verticalSpeed;
        internal event System.Action<float> Walked;
        CharacterController controller;
        public bool Running { get; private set; }
        internal bool Crouching { get; private set; }
        internal float FootstepVolume => Crouching ? .28f : 1f;
        float standingHeight;
        Vector3 standingCenter;
        float LowHeight => Mathf.Max(controller.radius*2f,standingHeight*.62f);
        float travelSpeed, stride;
        Vector3 eye;
        bool bob, runSelected, spaceHeld;
        void Awake() { controller = GetComponent<CharacterController>(); standingHeight = controller.height; standingCenter = controller.center; eye = view ? view.localPosition : Vector3.zero; sensitivity = PlayerPrefs.GetFloat("MouseSensitivity", sensitivity); bob = PlayerPrefs.GetInt("ViewBob", 0) == 1; }
        void Start() { if(!menuManaged) Capture(true); }
        public void Capture(bool capture)
        {
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { if(!menuManaged) Capture(false); return; }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !frozen && !(Cursor.lockState != CursorLockMode.Locked && mouse.position.ReadValue().x > Screen.width - 280 && mouse.position.ReadValue().y > Screen.height - 122)) Capture(true);
            if (frozen || Cursor.lockState != CursorLockMode.Locked) return;
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * sensitivity;
                transform.Rotate(0, delta.x, 0);
                pitch = Mathf.Clamp(pitch - delta.y, -75, 75);
                view.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            Vector2 input = Vector2.zero;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            }
            SetCrouch(menuManaged && !PumpStudy.Active && keyboard != null &&
                (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed));
            ReadRunInput(keyboard, input, PumpStudy.Active);

            Advance(input, Time.deltaTime);
        }
        internal void ReadRunInput(Keyboard keyboard, Vector2 input, bool studyActive)
        {
            bool pressed = keyboard != null && keyboard.spaceKey.isPressed;
            if (studyActive) runSelected = false;
            else if (pressed && !spaceHeld) runSelected = !runSelected;
            spaceHeld = pressed;
            Running = !studyActive && !Crouching && input.sqrMagnitude > 0 && (runSelected || (keyboard != null && keyboard.shiftKey.isPressed));
        }
        internal void SetCrouch(bool active)
        {
            if (active == Crouching) return;
            if (!active && !CanStand()) return;
            Crouching = active;
            if (active) Running = false;
            float height = active ? LowHeight : standingHeight;
            controller.height = height;
            controller.center = standingCenter + Vector3.up*((height-standingHeight)*.5f);
        }

        bool CanStand()
        {
            float radius = Mathf.Max(.025f,controller.radius - controller.skinWidth*.3f);
            var head = transform.TransformPoint(standingCenter + Vector3.up*(standingHeight*.5f-controller.radius));
            var lowHead = head - transform.up*(standingHeight-LowHeight);
            foreach (var hit in Physics.OverlapCapsule(lowHead,head,radius,~0,QueryTriggerInteraction.Ignore))
                if (hit != controller && !hit.transform.IsChildOf(transform)) return false;
            return true;
        }

        internal void Respawn(Vector3 position,Quaternion orientation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position,orientation);
            controller.enabled = true;
            pitch = 0;
            view.localRotation = Quaternion.identity;
        }

        internal void Advance(Vector2 input, float seconds)
        {
            input = Vector2.ClampMagnitude(input, 1);
            verticalSpeed = controller.isGrounded ? -2 : verticalSpeed + Physics.gravity.y * seconds;
            travelSpeed = input.sqrMagnitude == 0 ? 0 : Mathf.MoveTowards(travelSpeed, speed * (Crouching ? .54f : Running ? 1.75f : 1f), 24 * seconds);
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * travelSpeed;
            move.y = verticalSpeed;
            Vector3 before = transform.position;
            var flags = controller.Move(move * seconds);
            Vector3 delta = transform.position - before;
            if ((flags & CollisionFlags.Below) != 0 && input.sqrMagnitude > 0)
                {
                float traveled = new Vector2(delta.x, delta.z).magnitude;
                Walked?.Invoke(traveled);
                stride += traveled * 4.8f;
            }
            float offset = bob && !PumpStudy.Active && input.sqrMagnitude > 0 ? Mathf.Sin(stride) * .023f : 0;
            float drop = Crouching ? standingHeight-LowHeight : 0f;
            var targetEye = eye + Vector3.up * (offset-drop);
            float eyeSpeed = Mathf.Abs(view.localPosition.y-targetEye.y) > .052f ? 3.1f : .4f;
            view.localPosition = Vector3.MoveTowards(view.localPosition,targetEye,seconds*eyeSpeed);
        }
        void OnGUI()
        {
            if (menuManaged || PumpStudy.Active || frozen || Cursor.lockState == CursorLockMode.Locked) return;
            GUILayout.BeginArea(new Rect(Screen.width - 274, 18, 250, 100), GUI.skin.box);
            GUILayout.Label("Sensibilità mouse");
            var newSensitivity = GUILayout.HorizontalSlider(sensitivity, .035f, .22f);
            bool newBob = GUILayout.Toggle(bob, "Oscillazione della visuale");
            if (newSensitivity != sensitivity || newBob != bob)
            {
                sensitivity = newSensitivity; bob = newBob;
                PlayerPrefs.SetFloat("MouseSensitivity", sensitivity); PlayerPrefs.SetInt("ViewBob", bob ? 1 : 0);
            }
            GUILayout.EndArea();
        }
        void OnDisable() { Capture(false); }
    }
}
