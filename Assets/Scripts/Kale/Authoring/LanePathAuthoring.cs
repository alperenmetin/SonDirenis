using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Düşmanların yürüdüğü kolidor. Sahnede TEK bir GameObject'te bulunmalı.
    ///
    /// Ara noktaları çocuk Transform'lardan alıyor: Scene view'da sürükleyerek yol
    /// çizmek, Inspector'a elle koordinat girmekten çok daha hızlı. Çocuk yoksa
    /// <see cref="ManualPoints"/> listesine düşer.
    /// </summary>
    [DisallowMultipleComponent]
    public class LanePathAuthoring : MonoBehaviour
    {
        [Tooltip("Çocuk Transform yoksa kullanılacak elle girilmiş noktalar (yerel uzay).")]
        public Vector3[] ManualPoints = new Vector3[0];

        /// <summary>Scene view'da yolu çizer — yolun nereden geçtiği görünsün.</summary>
        private void OnDrawGizmos()
        {
            Vector3[] noktalar = NoktalariTopla();
            if (noktalar.Length < 2)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            for (int i = 0; i < noktalar.Length - 1; i++)
            {
                Gizmos.DrawLine(noktalar[i], noktalar[i + 1]);
                Gizmos.DrawWireSphere(noktalar[i], 0.3f);
            }

            Gizmos.DrawWireSphere(noktalar[noktalar.Length - 1], 0.3f);
        }

        internal Vector3[] NoktalariTopla()
        {
            if (transform.childCount > 0)
            {
                var sonuc = new Vector3[transform.childCount];
                for (int i = 0; i < transform.childCount; i++)
                {
                    sonuc[i] = transform.GetChild(i).position;
                }

                return sonuc;
            }

            var elle = new Vector3[ManualPoints.Length];
            for (int i = 0; i < ManualPoints.Length; i++)
            {
                elle[i] = transform.TransformPoint(ManualPoints[i]);
            }

            return elle;
        }
    }

    public class LanePathBaker : Baker<LanePathAuthoring>
    {
        public override void Bake(LanePathAuthoring authoring)
        {
            Entity yol = GetEntity(TransformUsageFlags.None);

            AddComponent<LanePathTag>(yol);
            var buffer = AddBuffer<LaneWaypoint>(yol);

            Vector3[] noktalar = authoring.NoktalariTopla();
            for (int i = 0; i < noktalar.Length; i++)
            {
                buffer.Add(new LaneWaypoint { Position = (float3)noktalar[i] });
            }

            if (noktalar.Length == 0)
            {
                Debug.LogWarning(
                    $"[{authoring.name}] Kolidorda hiç ara nokta yok; düşmanlar doğrudan " +
                    "Ana Kule'ye yürüyecek.", authoring);
            }
        }
    }
}
