using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Silah tutan el: animasyondan sonra bileği döndürüp silahın ucunu modelin eksenindeki istenen yöne çevirir.
    /// Koşu/duruşta 'kos' yönüne (kısmen, animasyon biraz sallasın), atışta 'atis' yönüne (tam) bakar.
    /// Böylece yumruk atan kol avuç aşağı dönse de asa yatmaz, kılıç ileri uzanır.
    /// </summary>
    public sealed class SilahKolu : MonoBehaviour
    {
        static readonly int BuyuHash = Animator.StringToHash("Buyu");

        [SerializeField] Transform hand, grip, tip;
        [SerializeField] Vector3 kos = new Vector3(0f, 1f, 0.2f);
        [SerializeField] Vector3 atis = new Vector3(0f, 0.8f, 0.6f);
        [SerializeField, Range(0f, 1f)] float kosAgirlik = 0.75f;

        Animator anim;
        float castW;

        public void Kur(Transform hand, Transform grip, Transform tip, Vector3 kos, Vector3 atis)
        {
            this.hand = hand; this.grip = grip; this.tip = tip; this.kos = kos; this.atis = atis;
        }

        void Awake() => anim = GetComponent<Animator>();

        void LateUpdate()
        {
            if (anim == null) return;
            bool c = anim.layerCount > 1 &&
                     (anim.GetCurrentAnimatorStateInfo(1).shortNameHash == BuyuHash || anim.GetNextAnimatorStateInfo(1).shortNameHash == BuyuHash);
            float dt = anim.updateMode == AnimatorUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            castW = Mathf.MoveTowards(castW, c ? 1f : 0f, dt * 8f);
            Uygula(castW);
        }

        /// <summary>Eli döndürür (castW: 0 = koşu yönü, 1 = atış yönü). Editör önizlemesi de bunu çağırır.</summary>
        public void Uygula(float castW)
        {
            if (hand == null || grip == null || tip == null) return;
            var now = tip.position - grip.position;
            if (now.sqrMagnitude < 1e-6f) return;
            var want = transform.TransformDirection(Vector3.Slerp(kos.normalized, atis.normalized, castW));
            var q = Quaternion.FromToRotation(now, want);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, q, Mathf.Lerp(kosAgirlik, 1f, castW)) * hand.rotation;
        }
    }
}
