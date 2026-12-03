using SQLite;

namespace laba1_Lavreniuk_FIT2_4.Models;

public class WagonInspection
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string WagonNumber { get; set; } = string.Empty;

    public DateTime InspectionDate { get; set; } = DateTime.Now;

    public string DefectDescription { get; set; } = string.Empty;

    public string? PhotoPath { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }
}