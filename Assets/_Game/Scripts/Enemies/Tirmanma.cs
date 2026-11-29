using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Düşmanın arazide dikey hareketi: yokuş yukarı yavaşlar, uçurum yüzü duvardır (yol <see cref="AkisAlani"/> ile bulunur),
    /// altındaki yer birden alçalınca yerçekimiyle düşer (oyuncunun peşinden uçurumdan atlar).
    /// </summary>
    public static class Tirmanma
    {
        public const float Yercekimi = PlayerController.Gravity;
        /// <summary>Yer bu kadar alçalınca düşme başlar (m); daha küçüğünde düşman zemine yapışır.</summary>
        public const float DusmeEsigi = 0.6f;
        /// <summary>Tırmanırken en yüksek dikey hız (m/s).</summary>
        public const float AzamiTirmanis = 2.2f;
        /// <summary>Yokuşta yavaşlama katsayısı: çarpan = 1 / (1 + Yokus·eğim).</summary>
        public const float Yokus = 1.2f;
        /// <summary>Bundan dik adım (yükselme / yatay) tırmanılmaz: uçurum yüzü.</summary>
        public const float TirmanmaSiniri = 1f;
        /// <summary>Yol bulmada yürünebilir eğim (metre başına yükselme, ≈38°).</summary>
        public const float YolEgimi = 0.78f;
        /// <summary>Saldırının değmesi için en çok dikey fark (m).</summary>
        public const float KatFarki = 2f;

        /// <summary>Yatay hız çarpanı. rise: bu adımdaki yükselme (m), run: yatay adım (m), speed: yatay hız (m/s).</summary>
        public static float HizCarpani(float rise, float run, float speed)
        {
            if (rise <= 0f || run <= 1e-5f) return 1f;
            float grade = rise / run;
            if (grade > TirmanmaSiniri) return 0f;
            float m = 1f / (1f + Yokus * grade);
            if (speed > 1e-4f) m = Mathf.Min(m, AzamiTirmanis / (speed * grade));
            return Mathf.Clamp(m, 0.02f, 1f);
        }

        /// <summary>
        /// Duvar ve yokuş denetiminde ileri bakış (m). Kare adımı (birkaç cm) yerine bu kadar ileriye bakılır: arazideki
        /// küçük kıvrımlar mobu durdurmaz (oyuncu da geçer), yol alanının yön seçimiyle aynı ölçek kullanılır.
        /// </summary>
        public const float IleriBakis = 0.25f;

        /// <summary>
        /// Bir karelik yatay hareket (mx, mz) arazide ne kadar yapılır: yokuş yukarı yavaşlar, uçurum yüzü duvardır,
        /// duvara çarpınca eksenlerden yürünebilir olanı boyunca kayar. p: mobun konumu (y = ayağı).
        /// Duvar: <see cref="IleriBakis"/> ilerisi 45°'den dik ya da bu karenin adımı basamaktan (<see cref="IleriBakis"/> m) yüksek.
        /// </summary>
        public static Vector2 Adim(System.Func<float, float, float> h, Vector3 p, float mx, float mz, float dt)
        {
            float step = Mathf.Sqrt(mx * mx + mz * mz);
            if (step < 1e-5f || dt <= 0f) return new Vector2(mx, mz);
            float ux = mx / step, uz = mz / step;
            float cm = Carpan(h, p, ux, uz, step, step / dt);
            if (cm > 0f) return new Vector2(mx * cm, mz * cm);
            float ax = Mathf.Abs(mx), az = Mathf.Abs(mz);
            float cx = ax > 1e-6f ? Carpan(h, p, Mathf.Sign(mx), 0f, ax, ax / dt) : 0f;
            float cz = az > 1e-6f ? Carpan(h, p, 0f, Mathf.Sign(mz), az, az / dt) : 0f;
            if (cx <= 0f && cz <= 0f) return Vector2.zero;
            return cx >= cz ? new Vector2(mx * cx, 0f) : new Vector2(0f, mz * cz);
        }

        /// <summary>(ux, uz) birim yönünde hız çarpanı; 0 ise duvar (ileri bakış dik ya da adım basamaktan yüksek).</summary>
        static float Carpan(System.Func<float, float, float> h, Vector3 p, float ux, float uz, float adim, float hiz)
        {
            if (h(p.x + ux * adim, p.z + uz * adim) - p.y > IleriBakis * TirmanmaSiniri) return 0f;
            return HizCarpani(h(p.x + ux * IleriBakis, p.z + uz * IleriBakis) - p.y, IleriBakis, hiz);
        }

        /// <summary>Yeni yükseklik: havadaysa düşer, yere değince durur; yer yukarıdaysa ya da az alçaldıysa zemine oturur.</summary>
        public static float Yukseklik(float y, ref float vy, float ground, float dt)
        {
            if (vy == 0f && y <= ground + DusmeEsigi) return ground;
            vy -= Yercekimi * dt;
            y += vy * dt;
            if (y <= ground) { vy = 0f; return ground; }
            return y;
        }

        /// <summary>Mermi alçalma eğimi (metre başına): uçurumdan çıkan mermi yüze yapışmaz, bu eğimle süzülür.</summary>
        public const float MermiInis = 0.5f;
        /// <summary>Otomatik hedefte izin verilen ek yükseklik farkı (yatay metre başına).</summary>
        public const float HedefEgimi = 0.3f;

        /// <summary>
        /// Zemine göre uçan merminin yeni yüksekliği. y: şimdiki, zemin: altındaki yer, h: zeminden istenen yükseklik,
        /// yatay: bu karede alınan yatay yol. Yokuş yukarı en çok 45° tırmanır, dik duvara çarparsa <paramref name="carpti"/>;
        /// aşağı en çok <see cref="MermiInis"/> eğimle iner.
        /// </summary>
        public static float MermiYuksekligi(float y, float zemin, float h, float yatay, out bool carpti)
        {
            carpti = false;
            float hedef = zemin + h;
            if (hedef >= y)
            {
                float tirman = yatay * TirmanmaSiniri;
                if (hedef - y <= tirman) return hedef;
                float yeni = y + tirman;
                if (zemin > yeni - 0.3f) carpti = true;
                return yeni;
            }
            return Mathf.Max(hedef, y - MermiInis * yatay);
        }

        /// <summary>Otomatik hedef: atanın zemini ile düşman arasındaki yükseklik farkı, yatay mesafeye göre makul mü (uçurum altı/üstü değil).</summary>
        public static bool Hedeflenir(float atanZemin, float dusmanY, float yatay)
            => Mathf.Abs(dusmanY - atanZemin) <= KatFarki + HedefEgimi * yatay;

        /// <summary>Mermi bu yükseklikte, ayağı dusmanY'de olan düşmana değer mi.</summary>
        public static bool Vurur(float mermiY, float dusmanY) => Mathf.Abs(dusmanY + 1f - mermiY) <= 2.5f;

        /// <summary>Düşman ile oyuncu aynı katta mı (temas hasarı için).</summary>
        public static bool AyniKatta(float enemyY, float playerY) => Mathf.Abs(enemyY - playerY) <= KatFarki;
    }
}
