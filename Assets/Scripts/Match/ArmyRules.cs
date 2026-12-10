using UnityEngine;

// Ordu kurma ve yerleştirme kuralları: saf, menüden test edilir.
public static class ArmyRules
{
    public const int Slots = 10;
    public const float DeployFront = 150f;  // yerleştirme bölgesi ortadan en az bu kadar uzakta (ordular 300 m arayla: görüş 60–90 m, birbirini görmez)
    public const float RowGap = 18f; // başlangıç sıraları 158, 176, 194 m; bölge haritanın kenarına (395) kadar
    public const float MaxRowWidth = 190f; // başlangıç sırası en fazla bu genişlikte (harita büyüse de diziliş aynı kalsın)
    public const float BattalionGap = 4f;

    // Güven sınırı: istemciden gelen ordu. Tip sayısı tutmalı, toplam 1..Slots, tip başına min–max aralığında.
    public static bool IsValid(byte[] counts, int[] maxSlots, int[] minSlots = null)
    {
        if (counts == null || counts.Length != maxSlots.Length) return false;
        if (minSlots != null && minSlots.Length != maxSlots.Length) return false;
        int total = 0;
        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i] > maxSlots[i]) return false;
            if (minSlots != null && counts[i] < minSlots[i]) return false;
            total += counts[i];
        }
        return total > 0 && total <= Slots;
    }

    // Süre biterse ya da bot için: önce zorunlular, sonra limitlere uyarak tipleri sırayla birer birer ekle.
    public static byte[] Default(int[] maxSlots, int[] minSlots = null)
    {
        var counts = new byte[maxSlots.Length];
        int total = 0;
        if (minSlots != null)
            for (int i = 0; i < counts.Length; i++)
            {
                counts[i] = (byte)Mathf.Min(minSlots[i], maxSlots[i]);
                total += counts[i];
            }
        bool added = true;
        while (total < Slots && added)
        {
            added = false;
            for (int i = 0; i < counts.Length && total < Slots; i++)
            {
                if (counts[i] >= maxSlots[i]) continue;
                counts[i]++;
                total++;
                added = true;
            }
        }
        return counts;
    }

    // Takımın yerleştirme bölgesine kırp. Takım 0 güney (−z), takım 1 kuzey (+z).
    public static Vector3 ClampToZone(byte team, Vector3 p)
    {
        float edge = Battalion.MapHalfSize - 5f;
        float x = Mathf.Clamp(p.x, -edge, edge);
        float z = Mathf.Clamp(p.z, -edge, edge);
        z = team == 0 ? Mathf.Min(z, -DeployFront) : Mathf.Max(z, DeployFront);
        return new Vector3(x, 0f, z);
    }

    // Varsayılan diziliş: genişliklere göre soldan sağa, sıra dolunca bir sıra geriye. (x, sıra no)
    // Başlangıç dizilişindeki sıra (soldan sağa, önden arkaya): piyade, yay/arbalet, tüfek, süvari, kargı,
    // komutan, topçu. Komutan ve topçu ayrı arka sırada (BackRole); yoksa genişliğe göre bazı milletlerde ikinci
    // sıraya düşüp erken ölüyor, bazılarında üçüncü sırada korunuyordu (denge testinde 0–40'a varan fark).
    public const int BackRole = 5;
    public static int RoleOrder(UnitDefinition d)
    {
        if (d.fixedFormation) return 6;
        if (d.auraRadius > 0f) return 5;
        if (d.antiChargeFront > 0f) return 4;
        if (d.mounted) return 3;
        if (d.range > 0f) return d.firearmMoraleMultiplier > 1f ? 2 : 1;
        return 0;
    }

    // breakBefore[i]: i. bölük yeni bir sıradan başlar (komutan + topçu her millette ayrı arka sırada).
    public static Vector2[] Layout(float[] widths, float maxRowWidth, bool[] breakBefore = null)
    {
        var result = new Vector2[widths.Length];
        int row = 0, rowStart = 0;
        float cursor = 0f;
        for (int i = 0; i <= widths.Length; i++)
        {
            bool full = i < widths.Length && cursor > 0f
                        && (cursor + widths[i] > maxRowWidth || (breakBefore != null && breakBefore[i]));
            if (i == widths.Length || full)
            {
                // Bu sırayı ortala
                float shift = -(cursor - BattalionGap) * 0.5f;
                for (int j = rowStart; j < i; j++) result[j].x += shift;
                if (i == widths.Length) break;
                row++;
                rowStart = i;
                cursor = 0f;
            }
            result[i] = new Vector2(cursor + widths[i] * 0.5f, row);
            cursor += widths[i] + BattalionGap;
        }
        return result;
    }
}
