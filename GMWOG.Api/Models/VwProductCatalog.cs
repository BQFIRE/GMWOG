using System;
using System.Collections.Generic;

namespace GMWOG.Api.Models;

public partial class VwProductCatalog
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public decimal Price { get; set; }

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public string ImagePath { get; set; } = null!;

    public int Stock { get; set; }

    public int PackageQuantity { get; set; }

    public bool IsAvailable { get; set; }

    public decimal? AverageRating { get; set; }

    public int? ReviewCount { get; set; }

    public bool? CanPurchase { get; set; }
}
