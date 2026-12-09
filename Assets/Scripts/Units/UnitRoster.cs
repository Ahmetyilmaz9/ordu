using UnityEngine;

// Oyundaki birim tipleri. Bölük ağda sadece bu listedeki indeksini taşır; istatistikler her iki tarafta da
// aynı asset'ten okunur. M6'da ordu kurma ekranı da bu listeden seçecek.
[CreateAssetMenu(menuName = "Ordu/Unit Roster")]
public class UnitRoster : ScriptableObject
{
    public UnitDefinition[] units;
    public FactionDefinition[] factions; // ordu kurmada seçilir; boşsa bütün birimler tek millet

    public int FactionCount => factions != null && factions.Length > 0 ? factions.Length : 1;
    public UnitDefinition[] UnitsOf(int faction) => factions != null && factions.Length > 0 ? factions[faction].units : units;
    public string FactionName(int faction) => factions != null && factions.Length > 0 ? factions[faction].displayName : "Ordu";

    // Milletin kendi listesindeki sayıları düz listeye (ağ indeksi) çevir.
    public byte[] ToGlobal(int faction, byte[] counts)
    {
        var own = UnitsOf(faction);
        var global = new byte[units.Length];
        for (int i = 0; i < own.Length; i++) global[System.Array.IndexOf(units, own[i])] += counts[i];
        return global;
    }
    public Material smokeMaterial; // barut dumanı (bölük başına tek bulut)
    public Material flagMaterial, poleMaterial; // bölük bayrağı (Ordu/Flag), takım renginde
}
