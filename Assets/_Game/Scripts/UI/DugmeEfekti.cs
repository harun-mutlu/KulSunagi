using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Düğmenin üstüne gelince hafifçe büyür, basınca küçülür (oyun duraklıyken de çalışır).</summary>
    public sealed class DugmeEfekti : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        const float Ust = 1.045f, Bas = 0.97f, Hiz = 14f;
        bool ustte, basili;
        Selectable sec;

        void Awake() => sec = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData e) => ustte = true;
        public void OnPointerExit(PointerEventData e) { ustte = false; basili = false; }
        public void OnPointerDown(PointerEventData e) => basili = true;
        public void OnPointerUp(PointerEventData e) => basili = false;

        void OnDisable() { ustte = basili = false; transform.localScale = Vector3.one; }

        void Update()
        {
            bool acik = sec == null || sec.interactable;
            float hedef = !acik ? 1f : basili ? Bas : ustte ? Ust : 1f;
            float s = transform.localScale.x;
            if (Mathf.Abs(s - hedef) < 0.001f) return;
            s = Mathf.Lerp(s, hedef, 1f - Mathf.Exp(-Hiz * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
