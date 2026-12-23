namespace Cinema.Shared
{
    public class HallEditItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int HallTypeId { get; set; }
        public string HallTypeName { get; set; }
        public int Capacity { get; set; }
        public int RowsCount { get; set; }
        public int SeatsPerRow { get; set; }
        public int VipRows { get; set; }

        public string DisplayTitle =>
            $"{Name} ({HallTypeName}) — {Capacity} мест, {RowsCount}×{SeatsPerRow}, VIP: {VipRows}";
    }

    public class HallTypeItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public override string ToString() => Name;
    }
}