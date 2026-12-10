
namespace LandData.Models
{
    public class ChangeLog
    {
        public int Id { get; set; }

        public int RuleId { get; set; }

        public string RegionCode { get; set; } = "";
        public string RegionName { get; set; } = "";
        public string CategoryName { get; set; } = "";

        public string FieldName { get; set; } = "";

        public string? OldValue { get; set; }
        public string? NewValue { get; set; }

        public DateTime ChangedAt { get; set; }
    }
}

