using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orders.Shared.DTOs
{
    public class TemporalOrderDTO
    {
        public int Id { get; set; }
        public int ProductId { get; set; }

        [Range(0.01, float.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public float Quantity { get; set; } = 1;

        public string Remarks { get; set; } = string.Empty;
    }
}
