namespace AshAndEmber.Core;

public sealed class Room
{
    public string Id { get; set; } = "";
    public int Col { get; set; }
    public int Row { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Dictionary<Direction, string> Exits { get; set; } = new();
    public RoomContent Content { get; set; } = new();
    public bool Visited { get; set; }
}

public sealed class RoomContent
{
    public RoomContentType Kind { get; set; } = RoomContentType.Empty;
    public List<EnemyInstance> Enemies { get; set; } = new();
    public List<Item> Loot { get; set; } = new();
    public int LootGold { get; set; }
    public string ShrineId { get; set; } = "";
    public List<Item> MerchantStock { get; set; } = new();
    public List<string> Lore { get; set; } = new();
    public bool Consumed { get; set; }
    /// <summary>Idol of the Pit: the specific cursed offering revealed before the
    /// player decides. Persisted so take-vs-smash stays the same item across
    /// re-looks and resumes (what you see is what you get).</summary>
    public Item? ShrineOffer { get; set; }
}

public sealed class FloorMap
{
    public int Floor { get; set; } = 1;
    /// <summary>Floor omen id (OmensData); empty on the boss floor.</summary>
    public string OmenId { get; set; } = "";
    public Dictionary<string, Room> Rooms { get; set; } = new();
    public string EntranceId { get; set; } = "";
    public string StairsId { get; set; } = ""; // empty on the boss floor

    public Room Room(string id) => Rooms[id];

    public Room? RoomAt(int col, int row) =>
        Rooms.Values.FirstOrDefault(r => r.Col == col && r.Row == row);

    /// <summary>BFS over the room graph. Returns the path of room ids, or null if unreachable.</summary>
    public List<string>? FindPath(string fromId, string toId)
    {
        if (!Rooms.ContainsKey(fromId) || !Rooms.ContainsKey(toId)) return null;
        var queue = new Queue<string>();
        var cameFrom = new Dictionary<string, string?> { [fromId] = null };
        queue.Enqueue(fromId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == toId)
            {
                var path = new List<string>();
                var node = current;
                while (node is not null)
                {
                    path.Add(node);
                    node = cameFrom[node];
                }
                path.Reverse();
                return path;
            }
            foreach (var nextId in Rooms[current].Exits.Values)
            {
                if (!cameFrom.ContainsKey(nextId))
                {
                    cameFrom[nextId] = current;
                    queue.Enqueue(nextId);
                }
            }
        }
        return null;
    }
}