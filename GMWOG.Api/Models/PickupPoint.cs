using System;
using System.Collections.Generic;

namespace GMWOG.Api.Models;

public partial class PickupPoint
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Address { get; set; } = null!;

    public string WorkingHours { get; set; } = null!;

    public bool IsAvailable { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
