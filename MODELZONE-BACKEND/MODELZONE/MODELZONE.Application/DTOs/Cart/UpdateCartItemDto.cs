
using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs.Cart
{
    public class UpdateCartItemDto
    {
        [Range(1, 100)]
        public int Quantity { get; set; }
    }
}
