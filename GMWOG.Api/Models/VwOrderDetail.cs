using System;
using System.Collections.Generic;

namespace GMWOG.Api.Models;

public partial class VwOrderDetail
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = null!;

    public string ImagePath { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal? LineTotal { get; set; }
}
