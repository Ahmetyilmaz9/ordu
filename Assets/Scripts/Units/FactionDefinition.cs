using UnityEngine;

// Millet: hangi birimleri kurabildiği. Birimler UnitRoster.units düz listesindeki tanımlara referanstır; ağda
// bölük yine o listedeki indeksini taşır. Ortak birimler (komutan, topçu) birden çok millette olabilir.
[CreateAssetMenu(menuName = "Ordu/Faction")]
public class FactionDefinition : ScriptableObject
{
    public string factionId = "osmanli";
    public string displayName = "Osmanlı";
    public UnitDefinition[] units;
    public Texture2D flagEmblem; // bölük bayrağı: beyaz zemin takım rengini alır, amblem kendi renginde (Art/Flags/<Millet>.png)
}
