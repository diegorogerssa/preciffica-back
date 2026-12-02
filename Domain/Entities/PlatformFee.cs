using Domain.Entities.Enums;

namespace Domain.Entities;

public class PlatformFee
{
    public int Id { get; set; }
    public FeeEnum Name { get; set; }
    public int PercentageRate { get; set; }
}