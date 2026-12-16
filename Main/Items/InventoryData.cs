using System.Collections.Generic;
using System.Linq;

namespace SessionScape.Main.Items
{
    public class InventoryData
    {
        public const int Capacity = 28;
        public List<ItemStack?> Slots { get; set; } = new();

        public void Normalize()
        {
            Slots ??= new List<ItemStack?>();
            while (Slots.Count < Capacity) Slots.Add(null);
            if (Slots.Count > Capacity) Slots = Slots.Take(Capacity).ToList();
            for (int i = 0; i < Slots.Count; i++)
                if (Slots[i] != null && (Slots[i]!.ItemId <= 0 || Slots[i]!.Quantity <= 0)) Slots[i] = null;
        }

        public int Count(int itemId) => Slots.Where(s => s?.ItemId == itemId).Sum(s => s!.Quantity);
        public bool HasFreeSlot => Slots.Any(s => s == null);

        public bool Add(int itemId, int quantity, bool stackable, int maxStack = int.MaxValue)
        {
            if (itemId <= 0 || quantity <= 0 || maxStack <= 0) return false;
            Normalize();
            if (stackable)
            {
                foreach (var slot in Slots)
                {
                    if (slot?.ItemId != itemId || slot.Quantity >= maxStack) continue;
                    int moved = System.Math.Min(quantity, maxStack - slot.Quantity);
                    slot.Quantity += moved;
                    quantity -= moved;
                    if (quantity == 0) return true;
                }
            }
            while (quantity > 0)
            {
                int free = Slots.FindIndex(s => s == null);
                if (free < 0) return false;
                int moved = stackable ? System.Math.Min(quantity, maxStack) : 1;
                Slots[free] = new ItemStack { ItemId = itemId, Quantity = moved };
                quantity -= moved;
            }
            return true;
        }

        public bool Remove(int itemId, int quantity = 1)
        {
            if (quantity <= 0 || Count(itemId) < quantity) return false;
            for (int i = 0; i < Slots.Count && quantity > 0; i++)
            {
                var slot = Slots[i];
                if (slot?.ItemId != itemId) continue;
                int moved = System.Math.Min(quantity, slot.Quantity);
                slot.Quantity -= moved;
                quantity -= moved;
                if (slot.Quantity == 0) Slots[i] = null;
            }
            return true;
        }
    }
}