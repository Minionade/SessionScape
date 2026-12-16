using System.Collections.Generic;

namespace SessionScape.Main.Items
{
    public sealed class ItemDefinition
    {
        public int ItemId { get; init; }
        public string Name { get; init; } = "";
        public bool Stackable { get; init; }
        public int MaxStack { get; init; } = 1;
    }

    public static class ItemCatalog
    {
        private static readonly Dictionary<int, ItemDefinition> Definitions = new()
        {
            [1001] = Tool(1001, "Bronze pickaxe"), [1002] = Tool(1002, "Iron pickaxe"),
            [1003] = Tool(1003, "Steel pickaxe"), [1004] = Tool(1004, "Mithril pickaxe"),
            [1005] = Tool(1005, "Adamant pickaxe"), [1006] = Tool(1006, "Rune pickaxe"),
            [1101] = Tool(1101, "Bronze axe"), [1102] = Tool(1102, "Iron axe"),
            [1103] = Tool(1103, "Steel axe"), [1104] = Tool(1104, "Mithril axe"),
            [1105] = Tool(1105, "Adamant axe"), [1106] = Tool(1106, "Rune axe"),
            [1201] = Tool(1201, "Small fishing net"), [1202] = Tool(1202, "Fishing rod"),
            [1203] = Tool(1203, "Harpoon"),
            [2101] = Stack(2101, "Copper ore"), [2102] = Stack(2102, "Tin ore"),
            [2103] = Stack(2103, "Iron ore"), [2104] = Stack(2104, "Coal"),
            [2105] = Stack(2105, "Mithril ore"), [2106] = Stack(2106, "Adamantite ore"),
            [2107] = Stack(2107, "Runite ore"),
            [2201] = Stack(2201, "Logs"), [2202] = Stack(2202, "Oak logs"),
            [2203] = Stack(2203, "Willow logs"), [2204] = Stack(2204, "Maple logs"),
            [2205] = Stack(2205, "Yew logs"), [2206] = Stack(2206, "Magic logs"),
            [2301] = Stack(2301, "Raw shrimp"), [2302] = Stack(2302, "Raw anchovies"),
            [2303] = Stack(2303, "Raw trout"), [2304] = Stack(2304, "Raw salmon"),
            [2305] = Stack(2305, "Raw lobster"), [2306] = Stack(2306, "Raw swordfish"),
            [2307] = Stack(2307, "Raw shark")
        };

        private static ItemDefinition Tool(int id, string name) => new() { ItemId = id, Name = name, Stackable = false, MaxStack = 1 };
        private static ItemDefinition Stack(int id, string name) => new() { ItemId = id, Name = name, Stackable = true };
        public static bool TryGet(int id, out ItemDefinition definition) => Definitions.TryGetValue(id, out definition!);
        public static IReadOnlyDictionary<int, ItemDefinition> All => Definitions;
    }
}