using System;
using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Shared.Authoring
{
    /// <summary>
    /// İki skill ağacının tanımı. Sahnede TEK bir GameObject'te bulunmalı.
    ///
    /// Ağaç yapısı ayrı bir kenar listesiyle değil, her düğümün <see cref="Node.PrerequisiteId"/>
    /// alanıyla kuruluyor — tek ebeveynli bir ağaçta ikinci bir veri yapısı tutmak,
    /// senkron kalmayan iki kaynak yaratmaktan başka işe yaramaz.
    ///
    /// DİKKAT: Düğüm id'leri kalıcı kayda yazılıyor. Yayınlanmış bir id'yi DEĞİŞTİRME —
    /// oyuncunun açtığı skill başka bir şeye dönüşür. Yeni düğüm = yeni id.
    /// </summary>
    [DisallowMultipleComponent]
    public class SkillTreeAuthoring : MonoBehaviour
    {
        [Serializable]
        public class Node
        {
            [Tooltip("Benzersiz id. Kalıcı kayda yazılır — sonradan DEĞİŞTİRME.")]
            public int Id = 1;

            [Tooltip("Önce açılması gereken düğüm; 0 = kök (önkoşulsuz).")]
            public int PrerequisiteId = 0;

            public SkillTree Tree = SkillTree.Hero;
            public SkillEffect Effect = SkillEffect.HeroDamage;

            [Tooltip("Etkinin büyüklüğü. Çarpan etkilerinde ORAN (0.1 = %10).")]
            public float Value = 0.1f;

            [Min(0)] public int Cost = 1;

            [Tooltip("Sadece Inspector'da okunabilirlik için — koda hiç girmiyor.")]
            public string DisplayName = "";
        }

        [Tooltip("Hero ve kule ağaçlarının tüm düğümleri. Ağaç ayrımı Node.Tree ile.")]
        public Node[] Nodes = new Node[0];
    }

    public class SkillTreeBaker : Baker<SkillTreeAuthoring>
    {
        public override void Bake(SkillTreeAuthoring authoring)
        {
            Entity agac = GetEntity(TransformUsageFlags.None);

            AddComponent<SkillTreeTag>(agac);
            AddBuffer<SkillPurchaseRequest>(agac);

            var buffer = AddBuffer<SkillNodeDefinition>(agac);

            for (int i = 0; i < authoring.Nodes.Length; i++)
            {
                SkillTreeAuthoring.Node dugum = authoring.Nodes[i];

                if (dugum.Id == 0)
                {
                    // 0 "önkoşulsuz" anlamına geldiği için düğüm id'si olamaz.
                    Debug.LogWarning(
                        $"[{authoring.name}] Skill düğümü id'si 0 olamaz (0 = önkoşulsuz " +
                        $"anlamında rezerve), {i}. düğüm atlandı.", authoring);
                    continue;
                }

                buffer.Add(new SkillNodeDefinition
                {
                    Id = dugum.Id,
                    PrerequisiteId = dugum.PrerequisiteId,
                    Tree = dugum.Tree,
                    Effect = dugum.Effect,
                    Value = dugum.Value,
                    Cost = dugum.Cost,
                });
            }
        }
    }
}
