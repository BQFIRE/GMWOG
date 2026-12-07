using System;
using System.Collections.Generic;

namespace GMWOG.Api.Models;

public partial class VwOrderHistory
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Login { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public decimal TotalAmount { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = null!;

    public string DeliveryMethod { get; set; } = null!;

    public string? DeliveryAddress { get; set; }

    public int? PickupPointId { get; set; }

    public string? PickupPointName { get; set; }

    public string? PickupPointAddress { get; set; }
}
