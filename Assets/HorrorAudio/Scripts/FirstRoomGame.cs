using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HorrorAudio
{
    public sealed class FirstRoomGame : MonoBehaviour
    {
        public FirstRoomPlayer player;
        public Camera view;
        public DeviceBeacon device;
        public Transform door;
        public Light exitLight;
        public float interactionDistance = 2.2f;
        Vector3 closedDoor;
        bool completed;
        bool canInteract;
        float startedAt, completedAt;
        GUIStyle title, body, small, prompt;
        public bool Completed => completed;
        public bool TryActivate()
        {
            if (completed || device.Activated || !Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, interactionDistance) || hit.collider.GetComponentInParent<DeviceBeacon>() != device) return false;
            device.Activate();
            exitLight.color = new Color(0.15f, 0.9f, 0.6f);
            return true;
        }
        public void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        void Start() { closedDoor = door.position; startedAt = Time.time; }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                Restart();
                return;
            }
            canInteract = !completed && !device.Activated && Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, interactionDistance) && hit.collider.GetComponentInParent<DeviceBeacon>() == device;
            if (canInteract && keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                TryActivate();
            }
            if (device.Activated)
            {
                door.position = Vector3.MoveTowards(door.position, closedDoor + Vector3.up * 3.4f, Time.deltaTime * 1.5f);
                if (!completed && player.transform.position.z > 6.7f && Mathf.Abs(player.transform.position.x) < 1.3f)
                {
                    completed = true;
                    completedAt = Time.time - startedAt;
                    player.frozen = true;
                    player.Capture(false);
                    Debug.Log("HORROR_AUDIO_FIRST_ROOM_COMPLETE seconds=" + completedAt.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
        }
        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, wordWrap = true };
            body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
            small = new GUIStyle(body) { fontSize = 14 };
            prompt = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        }
        void OnGUI()
        {
            Styles();
            float scale = Mathf.Min(Screen.width / 1200f, Screen.height / 760f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            GUI.color = new Color(0.025f, 0.04f, 0.045f, 0.88f);
            GUI.DrawTexture(new Rect(22, 22, 500, 138), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(42, 34, 470, 40), "01 / RIATTIVA IL SEGNALE", title);
            GUI.Label(new Rect(42, 81, 455, 64), device.Activated ? "Alimentazione ripristinata. Raggiungi l'uscita illuminata in verde." : "Ascolta in cuffia. Cerca il dispositivo che emette il segnale e riattivalo.", body);
            GUI.Label(new Rect(30, height - 55, width - 60, 48), "WASD / frecce: muoviti   •   Mouse: guarda   •   E: interagisci   •   Esc: libera il mouse   •   R: ricomincia", small);
            if (!completed)
            {
                GUI.Label(new Rect(width / 2 - 15, height / 2 - 18, 30, 36), "+", prompt);
                if (canInteract) GUI.Label(new Rect(width / 2 - 220, height / 2 + 40, 440, 40), "[ E ]  RIATTIVA IL DISPOSITIVO", prompt);
                if (Cursor.lockState != CursorLockMode.Locked) GUI.Label(new Rect(width / 2 - 220, height - 110, 440, 40), "Clicca nella scena per riprendere", prompt);
            }
            if (!string.IsNullOrEmpty(device.AudioIssue))
            {
                GUI.color = new Color(1, 0.65f, 0.25f);
                GUI.Label(new Rect(30, 180, width - 60, 75), "Audio non disponibile: controllare evento e bank FMOD. Il test di localizzazione non è valido.", body);
                GUI.color = Color.white;
            }
            if (completed)
            {
                GUI.color = new Color(0.025f, 0.04f, 0.045f, 0.95f);
                GUI.DrawTexture(new Rect(width / 2 - 300, height / 2 - 100, 600, 200), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(width / 2 - 270, height / 2 - 75, 550, 45), "COLLEGAMENTO RIPRISTINATO", title);
                GUI.Label(new Rect(width / 2 - 270, height / 2 - 15, 540, 95), "Prima stanza completata in " + completedAt.ToString("F1") + " s.\nPremi R per riprovare.\nPrototipo: audio e aspetto visivo provvisori.", body);
            }
        }
    }
}
