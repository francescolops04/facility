using UnityEngine;

namespace HorrorAudio
{
    public sealed class PowerGate : MonoBehaviour
    {
        public Transform panel;
        public Light statusLight;
        public bool initiallyOpen;
        public string openingAudio;
        public bool IsOpen { get; private set; }
        public bool FullyOpen => panel != null && panel.localPosition.y >= closed.y + 3.35f;
        Vector3 closed;
        public bool Ajar { get; private set; }
        public void Crack()
        {
            if (IsOpen || Ajar) return;
            Ajar = true;
            if (!string.IsNullOrEmpty(openingAudio) && FacilitySoundscape.Current)
                FacilitySoundscape.Current.PlayGate(transform.position + Vector3.up * 1.4f, openingAudio);
        }
        void Awake()
        {
            closed = panel.localPosition;
            if (initiallyOpen) { Open(false); panel.localPosition = closed + Vector3.up * 3.4f; }
        }
        public void Open(bool playSound=true)
        {
            if (IsOpen) return;
            IsOpen = true;
            if (playSound && !string.IsNullOrEmpty(openingAudio) && FacilitySoundscape.Current != null)
                FacilitySoundscape.Current.PlayGate(transform.position+Vector3.up*1.4f,openingAudio);
            if (statusLight != null) statusLight.color = new Color(.15f, .85f, .55f);
        }
        void Update()
        {
            if (IsOpen || Ajar) panel.localPosition = Vector3.MoveTowards(panel.localPosition, closed + Vector3.up * (IsOpen ? 3.4f : 1.67f), 1.5f * Time.deltaTime);
        }
    }
}
