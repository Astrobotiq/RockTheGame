using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Kol şeklinin saf matematiği: eğri noktaları, kavis, süzülen el hedefleri, uzanma ilerlemesi.
    /// </summary>
    public static class ArmShapeMath
    {
        /// <summary>Kuadratik Bezier.</summary>
        public static Vector2 Bezier(Vector2 a, Vector2 control, Vector2 b, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * control + t * t * b;
        }

        /// <summary>Kol uzadıkça kavis azalır: idleBow × clamp01(idleReach / length).</summary>
        public static float BowForLength(float length, float idleReach, float idleBow)
        {
            if (length <= 0f) return idleBow;
            return idleBow * Mathf.Clamp01(idleReach / length);
        }

        // --- Süzülen eller (docs/ucan-eller-plani.md). Hedefler gövde merkezine göre ve yerçekimi uzayında
        // (+y yerçekiminin tersi); side kolun tarafı (−1/+1). Dünyaya FromBody çevirir. ---

        /// <summary>Durma: yanda, hafif salınır; iki el ayrı fazda.</summary>
        public static Vector2 IdleFlyTarget(float side, Vector2 position, float time, float bobSpeed, float bobAmount)
        {
            return new Vector2(side * position.x, position.y + Mathf.Sin(time * bobSpeed + side) * bobAmount);
        }

        /// <summary>Koşu: φ ile ileri geri (sin φ) ve yukarı aşağı (sin 2φ).</summary>
        public static Vector2 RunFlyTarget(float side, Vector2 position, float phase, float swingX, float bobY)
        {
            return new Vector2(side * (position.x + swingX * Mathf.Sin(phase)),
                position.y + bobY * Mathf.Sin(2f * phase + side));
        }

        /// <summary>Koşu fazı gidilen yatay yoldan ilerler: cycleDistance birimde bir tur.</summary>
        public static float RunPhaseStep(float phase, float dx, float cycleDistance)
        {
            if (cycleDistance <= 0f) return phase;
            return Mathf.Repeat(phase + Mathf.Abs(dx) / cycleDistance * 2f * Mathf.PI, 2f * Mathf.PI);
        }

        /// <summary>Havada: yerçekimine karşı gidiyorsa yükselme, değilse düşme yeri.</summary>
        public static Vector2 AirFlyTarget(float side, Vector2 rise, Vector2 fall, float upSpeed)
        {
            Vector2 position = upSpeed > 0f ? rise : fall;
            return new Vector2(side * position.x, position.y);
        }

        /// <summary>Nişan: gövde merkezinin biraz üstünden nişan yönüne.</summary>
        public static Vector2 AimFlyTarget(Vector2 aim, float centerY, float distance)
        {
            return new Vector2(0f, centerY) + aim.normalized * distance;
        }

        /// <summary>Duvar: el duvar tarafında; yükseklik tırmanma ya da kayma kuralından.</summary>
        public static Vector2 WallFlyTarget(int wallDirection, float x, float y)
        {
            return new Vector2(wallDirection * x, y);
        }

        /// <summary>Yerçekimi uzayındaki gövde ofsetini dünya noktasına çevirir (ters yerçekiminde aynalanır).</summary>
        public static Vector2 FromBody(Vector2 body, Vector2 offset, float gravitySign)
        {
            return new Vector2(body.x + offset.x, body.y + offset.y * gravitySign);
        }

        private const float GripPortion = 0.7f;

        /// <summary>
        /// Duvarda elin gövdeye göre yüksekliği. Faz 0..0.7 tutma (el yukarıdan aşağı iner, dünyada sabit kalır),
        /// 0.7..1 hızlıca yukarı uzanma.
        /// </summary>
        public static float WallHandOffsetY(float phase, float low, float high)
        {
            float t = Mathf.Repeat(phase, 1f);
            if (t < GripPortion) return high - (high - low) * (t / GripPortion);
            return low + (high - low) * ((t - GripPortion) / (1f - GripPortion));
        }

        public static bool IsWallGrip(float phase)
        {
            return Mathf.Repeat(phase, 1f) < GripPortion;
        }

        /// <summary>Gövde dy kadar yükselince fazı ilerletir; tutan el dünyada sabit kalır. Aşağı inerken faz geriler.</summary>
        public static float WallPhaseStep(float phase, float dy, float low, float high)
        {
            float range = high - low;
            if (range <= 1e-4f) return phase;
            return phase + dy / range * GripPortion;
        }

        /// <summary>Ease-out kübik: 1 − (1 − p)³.</summary>
        public static float ExtendProgress(float elapsed, float duration)
        {
            if (duration <= 0f) return 1f;
            float p = Mathf.Clamp01(elapsed / duration);
            float q = 1f - p;
            return 1f - q * q * q;
        }

        /// <summary>
        /// Uzanma yalnızca yeni bir tutunmada başlar: anchor yoktan var olunca, node değişince
        /// ya da node'suz noktanın kendisi değişince. Hareketli node'da anchor her adım değişse de yeniden başlamaz.
        /// </summary>
        public static bool IsNewGrab(bool wasActive, Transform prevNode, Transform node, Vector2? prevAnchor, Vector2 anchor)
        {
            return !wasActive || node != prevNode || (node == null && prevAnchor != anchor);
        }

        /// <summary>Açık elin avuç içi yatay civarında titremesin diye bu kadar yukarı/aşağı bakınca değişir.</summary>
        public const float PalmDeadzone = 0.2f;

        /// <summary>
        /// Açık el yukarı bakıyorsa avuç içi, aşağı bakıyorsa dışı görünür. up: el yönünün yerçekimine göre
        /// yukarı bileşeni (−1..1). Yatay civarında (±PalmDeadzone) önceki görünüm korunur.
        /// </summary>
        public static bool ShowPalm(bool wasPalm, float up)
        {
            if (up > PalmDeadzone) return true;
            if (up < -PalmDeadzone) return false;
            return wasPalm;
        }

        // --- Tutunan kolun şekli (docs/kol-gorseli-plani.md). Yalnızca çizim; fizikten sadece okur. ---

        /// <summary>
        /// Tek kancada kolun gerginliği (0..1): ipteki yük v⊥²/L + g·cos, g·reference'a bölünür.
        /// gravity pozitif büyüklük, gravitySign yerçekimi yönü.
        /// </summary>
        public static float SwingTension01(Vector2 body, Vector2 anchor, Vector2 velocity, float gravity,
            float gravitySign, float reference)
        {
            Vector2 rel = body - anchor;
            float length = rel.magnitude;
            if (length < 1e-4f || gravity <= 0f || reference <= 0f) return 1f;
            Vector2 radial = rel / length;
            float radialSpeed = Vector2.Dot(velocity, radial);
            float perpSq = Mathf.Max(0f, velocity.sqrMagnitude - radialSpeed * radialSpeed);
            float load = perpSq / length + gravity * GravityAlong(radial, gravitySign);
            return Mathf.Clamp01(load / (gravity * reference));
        }

        /// <summary>Yerçekimi yönünün verilen birim yöndeki payı (-1..1).</summary>
        public static float GravityAlong(Vector2 direction, float gravitySign) => -gravitySign * direction.y;

        /// <summary>Gevşek kolun ortasının yerçekimine doğru sarkma hedefi (normal boyunca, işaretli).</summary>
        public static float SagTarget(float tension01, float length, float gravityAlongNormal, float perLength, float max)
        {
            return (1f - tension01) * Mathf.Min(perLength * length, max) * gravityAlongNormal;
        }

        /// <summary>Yan kayma zarfı: omuzda (s = 0) ve elde (s = 1) sıfır.</summary>
        public static float Envelope(float s) => Mathf.Sin(Mathf.PI * s);

        /// <summary>Hızlı geçişte kol ortasının geride kalması; uzun kolda refLength / length ile küçülür.</summary>
        public static float DragBowTarget(Vector2 velocity, Vector2 normal, float length, float perSpeed, float max,
            float refLength)
        {
            float bow = Mathf.Clamp(-Vector2.Dot(velocity, normal) * perSpeed, -max, max);
            return length > refLength ? bow * refLength / length : bow;
        }

        /// <summary>Çift kancada ipin boşta kalan payı.</summary>
        public static float Slack(float ropeLength, float distance) => Mathf.Max(0f, ropeLength - distance);

        /// <summary>Çift kancada gerginlik: yayın uzaması × sertlik, g·reference'a bölünür.</summary>
        public static float DualTension01(float ropeLength, float distance, float stiffness, float gravity, float reference)
        {
            if (gravity <= 0f || reference <= 0f) return 1f;
            return Mathf.Clamp01((distance - ropeLength) * stiffness / (gravity * reference));
        }

        /// <summary>Çift kancada gevşek kolun sarkma hedefi; max sert tavandır.</summary>
        public static float SlackSagTarget(float slack, float tension01, float length, float gravityAlongNormal,
            float slackSag, float loosePerLength, float max)
        {
            float sag = Mathf.Sqrt(slack * length) * slackSag + (1f - tension01) * loosePerLength * length;
            return Mathf.Min(sag, max) * gravityAlongNormal;
        }

        /// <summary>
        /// Gevşekten gerilmeye geçiş: gevşeklik armAbove'u aşınca kurulur, fireBelow'un altına inince bir kez true.
        /// </summary>
        public static bool SlackSnapped(ref bool armed, float slack, float armAbove, float fireBelow)
        {
            if (slack > armAbove) armed = true;
            if (!armed || slack >= fireBelow) return false;
            armed = false;
            return true;
        }

        /// <summary>Dalga tepesinin kol üstündeki yeri: omuzdan ele (0 → 1) ya da tersine; süreyi aşınca koldan çıkar.</summary>
        public static float WaveFront(float age, float travel, bool toShoulder)
        {
            float p = travel > 0f ? age / travel : 1f;
            return toShoulder ? 1f - p : p;
        }

        /// <summary>Kamçı dalgasının s noktasındaki yan kayması: sönen, koşan bir S; iki uçta sıfır.</summary>
        public static float WhipOffset(float s, float age, bool toShoulder, float amplitude, float decay, float travel,
            float life, float cycles, float width)
        {
            if (age < 0f || age >= life) return 0f;
            float d = s - WaveFront(age, travel, toShoulder);
            float g = d / width;
            return amplitude * Mathf.Exp(-age / decay) * Mathf.Sin(2f * Mathf.PI * cycles * d) * Mathf.Exp(-g * g) * Envelope(s);
        }

        /// <summary>Kolun içinden geçen yumrunun s noktasında genişliğe eklediği pay.</summary>
        public static float BulgeWidth(float s, float age, bool toShoulder, float amount, float travel, float life, float width)
        {
            if (age < 0f || age >= life) return 0f;
            float g = (s - WaveFront(age, travel, toShoulder)) / width;
            return amount * Mathf.Exp(-g * g);
        }

        /// <summary>Gövdenin anchor çevresindeki açısal hızı (rad/sn, işaretsiz): |v⊥| / L.</summary>
        public static float AngularSpeed(Vector2 body, Vector2 anchor, Vector2 velocity)
        {
            Vector2 rel = body - anchor;
            float sq = rel.sqrMagnitude;
            if (sq < 1e-8f) return 0f;
            return Mathf.Abs(rel.x * velocity.y - rel.y * velocity.x) / sq;
        }

        /// <summary>Süpürme izinin gücü (0..1): min altında 0, full ve üstünde 1.</summary>
        public static float SmearStrength(float angularSpeed, float min, float full)
        {
            if (full <= min) return angularSpeed > min ? 1f : 0f;
            return Mathf.Clamp01((angularSpeed - min) / (full - min));
        }

        /// <summary>Gövde ışınlanınca el ekranı boydan boya katetmesin: mesafe idleReach × 4'ü aşarsa snap.</summary>
        public static bool ShouldSnap(Vector2 hand, Vector2 shoulder, float idleReach)
        {
            return (hand - shoulder).sqrMagnitude > (idleReach * 4f) * (idleReach * 4f);
        }
    }
}
