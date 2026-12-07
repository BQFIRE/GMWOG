using System;
using System.Collections.Generic;

namespace GMWOG.Api.Models;

public partial class VwFavoriteProduct
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = null!;

    public decimal Price { get; set; }

    public string ImagePath { get; set; } = null!;

    public int Stock { get; set; }

    public bool IsAvailable { get; set; }

    public DateTime AddedAt { get; set; }
}
